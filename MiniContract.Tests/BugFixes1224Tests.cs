using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

public class BugFixes1224Tests
{
    private static async Task<(AppDbContext db, SqliteConnection conn)> NewAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    [Fact]
    public async Task Ma_to_chuc_do_nguoi_gui_tu_khai_bi_bo_qua()
    {
        var (db, conn) = await NewAsync();
        using (conn)
        {
            var other = Guid.NewGuid();
            var row = await db.ContractSubscriptionSchedules.AsNoTracking().FirstAsync();
            row.Id = 0; row.SubscriptionCode = "SUB-ORG-TEST"; row.OrgId = other;
            db.ContractSubscriptionSchedules.Add(row);
            await db.SaveChangesAsync();
            Assert.Equal(TenantContext.DefaultOrgId, row.OrgId);

            row.OrgId = other;
            await db.SaveChangesAsync();
            Assert.Equal(TenantContext.DefaultOrgId, (await db.ContractSubscriptionSchedules.AsNoTracking().SingleAsync(x => x.SubscriptionCode == "SUB-ORG-TEST")).OrgId);
        }
    }

    [Fact]
    public async Task Bam_phat_hanh_hai_lan_khong_tao_hoa_don_cua_ky_sau()
    {
        var (db, conn) = await NewAsync();
        using (conn)
        {
            var svc = new SubscriptionBillingService(db);
            var s = await db.ContractSubscriptionSchedules.FirstAsync(x => x.SubscriptionCode == "SUB-2026-002");
            var now = s.NextRunDateUtc;
            Assert.True((await svc.GenerateRecurringRunAsync(s.Id, now)).Ok);
            var before = await db.SubscriptionInvoiceRuns.CountAsync();
            Assert.False((await svc.GenerateRecurringRunAsync(s.Id, now)).Ok);
            Assert.Equal(before, await db.SubscriptionInvoiceRuns.CountAsync());
        }
    }

    [Fact]
    public async Task Nhac_no_tu_dong_khong_gui_lai_cung_mot_moc()
    {
        var (db, conn) = await NewAsync();
        using (conn)
        {
            var svc = new DunningService(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<DunningService>.Instance);
            var auto = new RunDunningPreviewRequest(Commit: true, IncludeAllOverdue: false, SkipAlreadySent: true);
            await svc.RunPreviewAsync(auto, "OverdueReminderWorker");
            var first = await db.DunningExecutionLogs.CountAsync();
            Assert.Equal(0, (await svc.RunPreviewAsync(auto, "OverdueReminderWorker")).Data!.CommittedLogCount);
            Assert.Equal(first, await db.DunningExecutionLogs.CountAsync());
            Assert.True((await svc.RunPreviewAsync(auto with { SkipAlreadySent = false }, "tay")).Data!.CommittedLogCount > 0); // bấm tay vẫn gửi được
        }
    }

    [Fact]
    public void Moi_bang_deu_doi_duoc_sang_json()
    {
        // OrgId và OrgID trùng tên khi viết kiểu camelCase: trước đây các API danh mục trả lỗi 500.
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        foreach (var t in typeof(Contract).Assembly.GetTypes().Where(t => typeof(IOrgOwned).IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false }))
            Assert.NotEmpty(JsonSerializer.Serialize(Activator.CreateInstance(t), t, web));
    }
}
