using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MiniContract.Models;
using VinaCore.Core.Copilot;

namespace MiniContract.Services;

/// <summary>
/// Signed HttpOnly session actor cookie and role mapper for MiniContract ContractCopilot & RBAC.
/// </summary>
public static class ContractActorAuth
{
    public const string CookieName = "vc_mc_actor";

    private static readonly Lazy<byte[]> SecretKey = new(() =>
    {
        var raw = Environment.GetEnvironmentVariable("VINACORE_ACTOR_SECRET")
            ?? Environment.GetEnvironmentVariable("CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("DATABASE_URL")
            ?? "minicontract-vinacore-session-key-2026";
        return SHA256.HashData(Encoding.UTF8.GetBytes($"MiniContract|{raw}"));
    });

    private sealed record SignedSessionPayload(
        string UserId,
        string? Email,
        string? FullName,
        string[] Roles,
        long ExpiresAtUnix);

    public static string HashPassword(string raw)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("mc:" + raw));
        return Convert.ToHexString(bytes);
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

    public static void IssueCookie(HttpResponse response, string userId, string? email, string? fullName, IEnumerable<string> roles, bool rememberMe = true)
    {
        var payload = new SignedSessionPayload(
            UserId: userId,
            Email: email,
            FullName: fullName,
            Roles: roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            ExpiresAtUnix: DateTimeOffset.UtcNow.Add(rememberMe ? TimeSpan.FromDays(14) : TimeSpan.FromHours(8)).ToUnixTimeSeconds());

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

    private static bool TryVerifyToken(string? rawToken, out SignedSessionPayload? payload)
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
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.UserId)) return false;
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
