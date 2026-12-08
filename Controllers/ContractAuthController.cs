using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Services;

namespace MiniContract.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class ContractAuthController(AppDbContext db) : ControllerBase
{
    public sealed record LoginRequest(string? UserCode, string? Password, bool RememberMe = true);

    [HttpGet("me")]
    public IActionResult Me()
    {
        var actor = ContractActorAuth.ResolveActor(HttpContext);
        var isGuest = actor.Roles.Count == 1 && actor.Roles[0].Equals("Guest", StringComparison.OrdinalIgnoreCase);
        return Ok(new
        {
            authenticated = !isGuest,
            userCode = actor.UserId,
            fullName = actor.FullName,
            email = actor.Email,
            roles = actor.Roles
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var code = (req.UserCode ?? "").Trim();
        var pwd = (req.Password ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(pwd))
        {
            return BadRequest(new { ok = false, error = "Vui lòng nhập mã tài khoản và mật khẩu." });
        }

        var lower = code.ToLowerInvariant();
        var user = await db.SysUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserCode.ToLower() == lower || (u.EMail != null && u.EMail.ToLower() == lower));
        if (user is null || !user.FlagActive)
        {
            return Unauthorized(new { ok = false, error = $"Không tìm thấy tài khoản hoạt động '{code}'." });
        }

        var expectedHash = ContractActorAuth.HashPassword(pwd);
        if (!string.Equals(user.UserPasswordHash, expectedHash, StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized(new { ok = false, error = "Mật khẩu đăng nhập không chính xác." });
        }

        var roles = ContractActorAuth.ResolveRolesForUser(user);
        ContractActorAuth.IssueCookie(Response, user.UserCode, user.EMail, user.UserName, roles, req.RememberMe);

        return Ok(new
        {
            ok = true,
            user = new
            {
                user.Id,
                user.UserCode,
                user.UserName,
                user.EMail,
                user.DepartmentCode,
                user.DepartmentName,
                user.Position,
                user.UserType,
                roles
            },
            roles
        });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        ContractActorAuth.ClearCookie(Response);
        return Ok(new { ok = true, msg = "Đã đăng xuất phiên." });
    }
}
