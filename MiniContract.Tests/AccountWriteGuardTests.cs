using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

public sealed class AccountWriteGuardTests
{
    private static async Task<int> StatusAsync(string method, string path, string? role, Action<HttpContext>? setup = null)
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        ctx.Request.Method = method;
        ctx.Request.Path = path;
        if (role is not null) ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("role", role)], "test"));
        setup?.Invoke(ctx);
        await AccountWriteGuard.InvokeAsync(ctx, _ => Task.CompletedTask);
        return ctx.Response.StatusCode;
    }

    [Theory]
    [InlineData("POST", "/api/v1/master/sys-users")]
    [InlineData("PATCH", "/API/V1/Master/Sys-Users/3")]
    [InlineData("POST", "/api/v1/users")]
    [InlineData("POST", "/api/v1/users/3/change-password")]
    [InlineData("POST", "/api/v1/sys-users/change-password")]
    [InlineData("PUT", "/api/v1/sys-groups/ADMIN/users")]
    public async Task Only_admins_write_accounts(string method, string path)
    {
        Assert.Equal(403, await StatusAsync(method, path, "User"));
        Assert.Equal(200, await StatusAsync(method, path, "Admin"));
        Assert.Equal(200, await StatusAsync(method, path, "SuperAdmin"));
    }

    [Theory]
    [InlineData("GET", "/api/v1/master/sys-users")]
    [InlineData("POST", "/api/v1/sys-users/change-password-check-old")]
    [InlineData("POST", "/api/v1/sys-users/stop-service/submit")]
    [InlineData("PUT", "/api/v1/contracts/3/users")]
    [InlineData("POST", "/api/v1/auth/login")]
    public async Task Other_calls_stay_open(string method, string path) => Assert.Equal(200, await StatusAsync(method, path, "User"));
}
