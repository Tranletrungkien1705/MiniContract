using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;

namespace MiniContract.Services;

/// <summary>Xác định tổ chức của yêu cầu: khóa API thật của tổ chức, hoặc tổ chức ghi trong phiên đã ký. Không rõ thì không thấy dữ liệu của ai.</summary>
public static class TenantResolver
{
    public const string OrgClaim = "org_id";

    /// <summary>Tên đơn vị vận hành trong MiniSSO, ứng với tổ chức có sẵn của MiniContract.</summary>
    public const string HomeTenant = "VinaCore";

    public static async Task<Guid> ResolveAsync(AppDbContext db, ClaimsPrincipal user, string? apiKey, bool isDevelopment, CancellationToken ct = default)
    {
        // Khóa mẫu nằm trong mã nguồn công khai: ngoài Development không nhận, kể cả khi còn trong DB.
        if (!string.IsNullOrWhiteSpace(apiKey) && (isDevelopment || apiKey != TenantContext.DefaultApiKey))
        {
            var byKey = await db.Orgs.AsNoTracking().Where(o => o.ApiKey == apiKey).Select(o => o.Id).FirstOrDefaultAsync(ct);
            if (byKey != Guid.Empty) return byKey;
        }
        if (user.Identity?.IsAuthenticated != true) return Guid.Empty;

        var tenant = (user.FindFirst(OrgClaim)?.Value ?? user.FindFirst("tenant")?.Value ?? "").Trim();
        if (tenant.Length == 0) return Guid.Empty;
        if (tenant.Equals(HomeTenant, StringComparison.OrdinalIgnoreCase)) return TenantContext.DefaultOrgId;
        if (Guid.TryParse(tenant, out var id))
            return await db.Orgs.AnyAsync(o => o.Id == id, ct) ? id : Guid.Empty;

        // Trùng tên thì không đoán.
        var lower = tenant.ToLowerInvariant();
        var named = await db.Orgs.AsNoTracking().Where(o => o.Name.ToLower() == lower).Select(o => o.Id).Take(2).ToListAsync(ct);
        return named.Count == 1 ? named[0] : Guid.Empty;
    }

    /// <summary>Đường ghi dữ liệu của tổ chức. Đồng thuận là dữ liệu của chính người dùng nên không cần tổ chức.</summary>
    public static bool NeedsOrg(PathString path) =>
        (path.StartsWithSegments("/api/v1") || path.StartsWithSegments("/api/contracts"))
        && !path.StartsWithSegments("/api/v1/auth") && !path.StartsWithSegments("/api/v1/esign") && !path.StartsWithSegments("/api/v1/consent");

    public static IApplicationBuilder UseMiniContractTenant(this WebApplication app) => app.Use(async (ctx, next) =>
    {
        var path = ctx.Request.Path;
        if (path.StartsWithSegments("/api") || path.StartsWithSegments("/Contract"))
        {
            var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
            await using var lookup = app.Services.CreateAsyncScope();
            var orgId = await ResolveAsync(lookup.ServiceProvider.GetRequiredService<AppDbContext>(), ctx.User, key, app.Environment.IsDevelopment(), ctx.RequestAborted);
            ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = orgId;

            if (orgId == Guid.Empty && ctx.User.Identity?.IsAuthenticated == true
                && !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method)
                && NeedsOrg(path))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.Response.WriteAsJsonAsync(new { error = "Tài khoản chưa được gán vào tổ chức nào nên chưa thể ghi dữ liệu. Vui lòng liên hệ quản trị viên." });
                return;
            }
        }
        await next();
    });
}
