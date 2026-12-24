using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

[Collection("VinaProcessEnvironment")]
public sealed class SeedAccountTests
{
    [Fact]
    public async Task Production_creates_accounts_only_from_the_environment()
    {
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        var old = Environment.GetEnvironmentVariable("MINICONTRACT_SEED_PASSWORD");
        try
        {
            Environment.SetEnvironmentVariable("MINICONTRACT_SEED_PASSWORD", null);
            await Seeder.SeedAsync(db, production: true);
            Assert.Equal(0, await db.SysUsers.CountAsync());

            Environment.SetEnvironmentVariable("MINICONTRACT_SEED_PASSWORD", "Thu-Nghiem@2026");
            await Seeder.SeedAsync(db, production: true);
            var users = await db.SysUsers.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
            Assert.NotEmpty(users);
            Assert.All(users, u => Assert.True(ContractActorAuth.VerifyPassword("Thu-Nghiem@2026", u.UserPasswordHash)));
        }
        finally { Environment.SetEnvironmentVariable("MINICONTRACT_SEED_PASSWORD", old); }
    }

    [Fact]
    public async Task Second_start_changes_no_account()
    {
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        foreach (var u in await db.SysUsers.ToListAsync()) { u.UserPasswordHash = "da-doi"; u.FlagSysAdmin = false; u.FlagActive = false; }
        await db.SaveChangesAsync();
        async Task<string> Dump() => System.Text.Json.JsonSerializer.Serialize(await db.SysUsers.AsNoTracking().OrderBy(u => u.Id).ToListAsync());
        var before = await Dump();
        await Seeder.SeedAsync(db);
        Assert.Equal(before, await Dump());
    }
}
