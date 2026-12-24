using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MiniContract.Models;
using VinaCore.Core.Copilot;

namespace MiniContract.Services;

/// <summary>
/// Signed HttpOnly session actor cookie, PBKDF2 password hashing, and ASP.NET Core auth handler for MiniContract RBAC.
/// </summary>
public static class ContractActorAuth
{
    public const string CookieName = "vc_mc_actor";
    public const string SchemeName = "ContractActor";
    public const string CombinedSchemeName = "MiniContractAuth";

    private const int Pbkdf2Iterations = 100_000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;
    private const string Pbkdf2Prefix = "PBKDF2$";

    private static readonly Lazy<byte[]> SecretKey = new(LoadSecretKey);

    private static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { } v && !string.IsNullOrWhiteSpace(v) ? v : null;

    // Chuỗi kết nối không có mật khẩu (SQLite) thì ai cũng đoán được, không dùng làm khóa.
    private static string? WithPassword(string? conn) =>
        conn is not null && System.Text.RegularExpressions.Regex.IsMatch(conn, @"(password|pwd)\s*=\s*[^;\s]|://[^:/@]+:[^@]+@", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? conn : null;

    public static byte[] LoadSecretKey()
    {
        var raw = Env("VINACORE_ACTOR_SECRET")
            ?? WithPassword(Env("CONNECTION_STRING"))
            ?? WithPassword(Env("DATABASE_URL"));

        if (raw is not null)
            return SHA256.HashData(Encoding.UTF8.GetBytes($"MiniContract|{raw}"));

        // Không hardcode khóa ký phiên: nạp hoặc sinh ngẫu nhiên 256-bit lưu vào file khóa cục bộ.
        var keyPath = Environment.GetEnvironmentVariable("MINICONTRACT_SESSION_KEY_PATH")
            ?? Path.Combine(AppContext.BaseDirectory, ".minicontract-session.key");
        try
        {
            if (File.Exists(keyPath))
            {
                var existing = Convert.FromBase64String(File.ReadAllText(keyPath).Trim());
                if (existing.Length >= 32) return existing;
            }
            var generated = RandomNumberGenerator.GetBytes(32);
            File.WriteAllText(keyPath, Convert.ToBase64String(generated));
            return generated;
        }
        catch
        {
            return RandomNumberGenerator.GetBytes(32);
        }
    }

    public sealed record SignedSessionPayload(
        string UserId,
        string? Email,
        string? FullName,
        string[] Roles,
        long ExpiresAtUnix,
        Guid OrgId);

    public static string HashPassword(string raw)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(raw),
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256,
            HashBytes);
        return $"{Pbkdf2Prefix}{Pbkdf2Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string raw, string? storedHash)
    {
        if (string.IsNullOrEmpty(raw) || string.IsNullOrWhiteSpace(storedHash))
            return false;

        if (storedHash.StartsWith(Pbkdf2Prefix, StringComparison.Ordinal))
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations) || iterations < 10_000)
                return false;
            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                var actual = Rfc2898DeriveBytes.Pbkdf2(
                    Encoding.UTF8.GetBytes(raw),
                    salt,
                    iterations,
                    HashAlgorithmName.SHA256,
                    expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch
            {
                return false;
            }
        }

        // Tương thích ngược với mật khẩu băm SHA256 cũ ("mc:" + raw)
        var legacy = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("mc:" + raw)));
        var legacyBytes = Encoding.ASCII.GetBytes(legacy);
        var storedBytes = Encoding.ASCII.GetBytes(storedHash.Trim().ToUpperInvariant());
        return legacyBytes.Length == storedBytes.Length
            && CryptographicOperations.FixedTimeEquals(legacyBytes, storedBytes);
    }

    public static IServiceCollection AddMiniContractAuthentication(this IServiceCollection services, string ssoAuthority)
    {
        services.AddAuthentication(o =>
        {
            o.DefaultAuthenticateScheme = CombinedSchemeName;
            o.DefaultChallengeScheme = CombinedSchemeName;
            o.DefaultScheme = CombinedSchemeName;
        })
        .AddPolicyScheme(CombinedSchemeName, "JWT or ContractActor Cookie", o =>
        {
            o.ForwardDefaultSelector = ctx =>
            {
                var hasBearer = ctx.Request.Headers.Authorization.FirstOrDefault()?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true;
                var hasSsoCookie = ctx.Request.Cookies.ContainsKey("vc_access_token");
                if (hasBearer || hasSsoCookie)
                    return JwtBearerDefaults.AuthenticationScheme;
                return SchemeName;
            };
        })
        .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, o =>
        {
            o.Authority = ssoAuthority;
            o.RequireHttpsMetadata = ssoAuthority.StartsWith("https", StringComparison.OrdinalIgnoreCase);
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = ssoAuthority,
                ValidateAudience = false,
                ValidateLifetime = true,
                NameClaimType = "name",
                RoleClaimType = "role"
            };
            o.Events = new JwtBearerEvents
            {
                OnMessageReceived = ctx =>
                {
                    if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken))
                        ctx.Token = cookieToken;
                    return Task.CompletedTask;
                }
            };
        })
        .AddScheme<AuthenticationSchemeOptions, ContractActorAuthenticationHandler>(SchemeName, _ => { });

        return services;
    }

    public static string[] ResolveRolesForUser(SysUser user)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (user.FlagSysAdmin || string.Equals(user.UserType, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Admin");
            roles.Add("Pháp chế");
            roles.Add("Kinh doanh B2B");
        }

        var dept = user.DepartmentCode ?? string.Empty;
        var deptName = user.DepartmentName ?? string.Empty;
        var pos = user.Position ?? string.Empty;

        if (dept.Equals("PC", StringComparison.OrdinalIgnoreCase)
            || deptName.Contains("Pháp chế", StringComparison.OrdinalIgnoreCase)
            || pos.Contains("Pháp chế", StringComparison.OrdinalIgnoreCase)
            || string.Equals(user.UserType, "Manager", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Pháp chế");
        }

        if (dept.Equals("KD", StringComparison.OrdinalIgnoreCase)
            || deptName.Contains("Kinh doanh", StringComparison.OrdinalIgnoreCase)
            || pos.Contains("Kinh doanh", StringComparison.OrdinalIgnoreCase)
            || string.Equals(user.UserType, "User", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Kinh doanh B2B");
        }

        if (roles.Count == 0)
        {
            roles.Add("Kinh doanh B2B");
        }

        return roles.ToArray();
    }

    public static void IssueCookie(HttpResponse response, string userId, string? email, string? fullName, IEnumerable<string> roles, Guid orgId, bool rememberMe = true)
    {
        var payload = new SignedSessionPayload(
            UserId: userId,
            Email: email,
            FullName: fullName,
            Roles: roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            ExpiresAtUnix: DateTimeOffset.UtcNow.Add(rememberMe ? TimeSpan.FromDays(14) : TimeSpan.FromHours(8)).ToUnixTimeSeconds(),
            OrgId: orgId);

        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        var b64 = Base64UrlEncode(jsonBytes);
        var sig = ComputeSignature(b64);

        response.Cookies.Append(CookieName, $"{b64}.{sig}", new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
        });
    }

    public static void ClearCookie(HttpResponse response)
    {
        response.Cookies.Delete(CookieName, new CookieOptions { Path = "/" });
    }

    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            return VinaCopilotEndpoints.DefaultResolveActor(http, null);
        }

        if (http.Request.Cookies.TryGetValue(CookieName, out var rawToken) && TryVerifyToken(rawToken, out var parsed) && parsed is not null)
        {
            return new CopilotActorContext(
                UserId: parsed.UserId,
                Email: parsed.Email,
                FullName: parsed.FullName,
                Roles: parsed.Roles.Length > 0 ? parsed.Roles : ["Kinh doanh B2B"],
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        return new CopilotActorContext(
            UserId: "guest",
            Email: null,
            FullName: "Khách truy cập",
            Roles: ["Guest"],
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    internal static bool TryVerifyToken(string? rawToken, out SignedSessionPayload? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(rawToken)) return false;

        var parts = rawToken.Split('.', 2);
        if (parts.Length != 2) return false;

        var expectedSig = ComputeSignature(parts[0]);
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[1]), Encoding.ASCII.GetBytes(expectedSig)))
        {
            return false;
        }

        try
        {
            var json = Base64UrlDecode(parts[0]);
            var parsed = JsonSerializer.Deserialize<SignedSessionPayload>(json);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.UserId) || parsed.OrgId == Guid.Empty) return false; // phiên cũ chưa ghi tổ chức: đăng nhập lại
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > parsed.ExpiresAtUnix) return false;
            payload = parsed;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ComputeSignature(string data)
    {
        using var hmac = new HMACSHA256(SecretKey.Value);
        return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string s)
    {
        var padded = s.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod > 0) padded = padded.PadRight(padded.Length + (4 - mod), '=');
        return Convert.FromBase64String(padded);
    }
}

public sealed class ContractActorAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(ContractActorAuth.CookieName, out var rawToken)
            || !ContractActorAuth.TryVerifyToken(rawToken, out var parsed)
            || parsed is null)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new("sub", parsed.UserId),
            new(ClaimTypes.NameIdentifier, parsed.UserId),
            new("name", parsed.FullName ?? parsed.UserId),
            new(ClaimTypes.Name, parsed.FullName ?? parsed.UserId),
            new(TenantResolver.OrgClaim, parsed.OrgId.ToString())
        };
        if (!string.IsNullOrWhiteSpace(parsed.Email))
        {
            claims.Add(new Claim("email", parsed.Email));
            claims.Add(new Claim(ClaimTypes.Email, parsed.Email));
        }
        foreach (var role in parsed.Roles)
        {
            claims.Add(new Claim("role", role));
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name, "name", "role");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
