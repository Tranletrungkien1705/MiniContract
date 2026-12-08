using System.Text;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Enterprise Pro tests cho MiniContract:
/// - Multi-Party Sequential vs Parallel signing workflow (Draft -> LegalReview -> WaitingPartyA -> WaitingPartyB -> FullyExecuted)
/// - Contract Amendment & Termination
/// - Renewal / Expiry Alert Dashboard (EXPIRED, 0-30, 31-60, 61-90 days) & 1-click Renew
/// - Bulk Signing Audit & Clause Template Versioning
/// - Governance BI Excel & PDF + Single Contract PDF exports
/// </summary>
public class ContractEnterpriseTests
{
    private static async Task<(AppDbContext db, ContractService contractSvc, ContractEnterpriseService entSvc, ContractExportService exportSvc, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        var contractSvc = new ContractService(db, new SignatureService(), new OtpService());
        var entSvc = new ContractEnterpriseService(db, contractSvc);
        var exportSvc = new ContractExportService(db, contractSvc);
        return (db, contractSvc, entSvc, exportSvc, conn);
    }

    [Fact]
    public async Task SequentialWorkflow_EnforcesOrder_And_Transitions_To_FullyExecuted()
    {
        var (db, contractSvc, entSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var id = await contractSvc.CreateAsync(
                new Contract { Title = "HĐ Pro Sequential", Value = 500_000_000m, CurrencyCode = "VND" },
                [
                    new ContractParty { Name = "Bên A Corp", Role = PartyRole.PartyA, SignOrder = 1, Email = "a@corp.vn" },
                    new ContractParty { Name = "Bên B Partner", Role = PartyRole.PartyB, SignOrder = 2, Email = "b@partner.vn" }
                ]);

            var rReview = await entSvc.TransitionWorkflowStageAsync(id, new WorkflowTransitionReq { TargetStage = "LegalReview", SigningMode = "SEQUENTIAL", Note = "Trình pháp chế" }, "sales-01");
            Assert.True(rReview.ok, rReview.msg);
            Assert.Equal("LegalReview", rReview.data!.WorkflowStage);

            var rWaitA = await entSvc.TransitionWorkflowStageAsync(id, new WorkflowTransitionReq { TargetStage = "WaitingPartyA", SigningMode = "SEQUENTIAL", Note = "OK phát hành" }, "legal-01");
            Assert.True(rWaitA.ok, rWaitA.msg);
            Assert.Equal("WaitingPartyA", rWaitA.data!.WorkflowStage);

            var parties = rWaitA.data.Parties.OrderBy(p => p.SignOrder).ToList();
            // Party B (#2) cannot sign before Party A (#1) under SEQUENTIAL
            var blocked = await entSvc.SignPartyWithModeAsync(id, new ProSignPartyReq { PartyId = parties[1].Id, Method = SignMethod.DigitalCertificate }, "partner-b");
            Assert.False(blocked.ok);
            Assert.Contains("SEQUENTIAL", blocked.msg);

            // Party A (#1) signs first -> moves to WaitingPartyB
            var okA = await entSvc.SignPartyWithModeAsync(id, new ProSignPartyReq { PartyId = parties[0].Id, Method = SignMethod.DigitalCertificate }, "director-a");
            Assert.True(okA.ok, okA.msg);
            Assert.Equal("WaitingPartyB", okA.data!.WorkflowStage);

            // Party B (#2) signs next -> moves to FullyExecuted
            var okB = await entSvc.SignPartyWithModeAsync(id, new ProSignPartyReq { PartyId = parties[1].Id, Method = SignMethod.DigitalCertificate }, "partner-b");
            Assert.True(okB.ok, okB.msg);
            Assert.Equal("FullyExecuted", okB.data!.WorkflowStage);

            var audits = await entSvc.GetWorkflowAuditsAsync(id);
            Assert.True(audits.Count >= 4);
        }
    }

    [Fact]
    public async Task ParallelWorkflow_AllowsPartyB_BeforePartyA()
    {
        var (db, contractSvc, entSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var id = await contractSvc.CreateAsync(
                new Contract { Title = "HĐ Pro Parallel", Value = 120_000_000m, CurrencyCode = "VND" },
                [
                    new ContractParty { Name = "Bên A", Role = PartyRole.PartyA, SignOrder = 1 },
                    new ContractParty { Name = "Bên B", Role = PartyRole.PartyB, SignOrder = 2 }
                ]);

            await entSvc.TransitionWorkflowStageAsync(id, new WorkflowTransitionReq { TargetStage = "WaitingPartyA", SigningMode = "PARALLEL" }, "legal-01");
            var c = await db.Contracts.Include(x => x.Parties).FirstAsync(x => x.Id == id);
            var partyB = c.Parties.First(p => p.Role == PartyRole.PartyB);

            var okB = await entSvc.SignPartyWithModeAsync(id, new ProSignPartyReq { PartyId = partyB.Id, Method = SignMethod.DigitalCertificate }, "partner-b");
            Assert.True(okB.ok, okB.msg);
        }
    }

    [Fact]
    public async Task AmendAndTerminate_CreatesAnnex_And_MarksFinished()
    {
        var (db, contractSvc, entSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var id = await contractSvc.CreateAsync(
                new Contract { Title = "HĐ Dịch vụ Cloud", Value = 300_000_000m, CurrencyCode = "VND", EffDateEnd = DateTime.Today.AddDays(40) },
                [
                    new ContractParty { Name = "Bên A", Role = PartyRole.PartyA, SignOrder = 1 },
                    new ContractParty { Name = "Bên B", Role = PartyRole.PartyB, SignOrder = 2 }
                ]);

            var amend = await entSvc.AmendContractAsync(id, new AmendContractReq
            {
                NewValue = 350_000_000m,
                Reason = "Bổ sung băng thông"
            }, "legal-02");
            Assert.True(amend.ok, amend.msg);
            Assert.NotNull(amend.amendment);
            Assert.Equal(id, amend.amendment!.AmendedFromContractId);
            Assert.Equal(1, amend.amendment.AmendmentNo);
            Assert.Equal(350_000_000m, amend.amendment.Value);

            var parent = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == id);
            Assert.Equal("Amended", parent.WorkflowStage);

            var term = await entSvc.TerminateOrExpireContractAsync(amend.amendment.Id, new TerminateContractReq
            {
                TargetStage = "Terminated",
                Reason = "Hủy phụ lục theo biên bản"
            }, "admin");
            Assert.True(term.ok, term.msg);
            var closed = await db.Contracts.AsNoTracking().FirstAsync(c => c.Id == amend.amendment.Id);
            Assert.Equal("Terminated", closed.WorkflowStage);
            Assert.Equal(EffStatus.Finished, closed.EffStatus);
        }
    }

    [Fact]
    public async Task RenewalExpiryDashboard_Buckets_And_RenewsContract()
    {
        var (db, contractSvc, entSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var idSoon = await contractSvc.CreateAsync(
                new Contract { Title = "HĐ Sắp hết hạn 15d", Value = 99_000_000m, EffDateEnd = DateTime.Today.AddDays(15) },
                [new ContractParty { Name = "Đối tác Sớm", Role = PartyRole.PartyB }]);

            var dash = await entSvc.GetRenewalExpiryDashboardAsync(90);
            Assert.True(dash.Within30DaysCount >= 1);
            Assert.True(dash.Within60DaysCount >= 1);
            Assert.True(dash.Within90DaysCount >= 1);
            Assert.True(dash.ExpiredCount >= 1);
            Assert.Contains(dash.Alerts, a => a.ContractId == idSoon && a.Bucket == "0_30_DAYS");

            var renewed = await entSvc.RenewContractAsync(idSoon, new RenewContractReq
            {
                NewEffDateStart = DateTime.Today,
                NewEffDateEnd = DateTime.Today.AddYears(1),
                NewValue = 110_000_000m,
                Note = "Gia hạn hợp đồng 12 tháng"
            }, "ops-01");
            Assert.True(renewed.ok, renewed.msg);
            Assert.NotNull(renewed.renewed);
            Assert.Equal(110_000_000m, renewed.renewed!.Value);
            Assert.StartsWith("[Gia hạn]", renewed.renewed.Title);
        }
    }

    [Fact]
    public async Task BulkSignWithAudit_And_ClauseVersioning_WorkEndToEnd()
    {
        var (db, contractSvc, entSvc, exportSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var id1 = await contractSvc.CreateAsync(
                new Contract { Title = "HĐ Bulk Audit 1", Value = 50_000_000m },
                [
                    new ContractParty { Name = "HTC", Role = PartyRole.PartyA, FlagOrgCreate = true },
                    new ContractParty { Name = "Vendor", Role = PartyRole.PartyB }
                ]);
            await contractSvc.SendAsync(id1);

            var (res, audit) = await entSvc.ExecuteBulkSignWithAuditAsync(new ESignMultiInput
            {
                ContractIds = [id1],
                SignType = "USBTOKEN",
                SerialNumberCA = "SERIAL-PRO-2026"
            }, isRemote: false, actor: "sign-batch-admin");

            Assert.Equal(1, res.TotalContract);
            Assert.Equal("SERIAL-PRO-2026", audit.CertSerial);

            var audits = await entSvc.ListBulkSignAuditsAsync("SERIAL-PRO-2026");
            Assert.Single(audits);

            // Clause Template Versioning
            var v2 = await entSvc.CreateClauseVersionAsync(new ClauseVersionCreateReq
            {
                ClauseCode = "CL-TEST-99",
                Title = "Điều khoản SLA v1",
                Category = "SLA",
                Body = "Uptime >= 99.5%"
            }, "legal-01");
            Assert.True(v2.ok);
            Assert.Equal("v1.0", v2.data!.VersionTag);

            var v2Next = await entSvc.CreateClauseVersionAsync(new ClauseVersionCreateReq
            {
                ClauseCode = "CL-TEST-99",
                Title = "Điều khoản SLA v2",
                Category = "SLA",
                Body = "Uptime >= 99.95%"
            }, "legal-02");
            Assert.True(v2Next.ok);
            Assert.Equal("v2.0", v2Next.data!.VersionTag);

            var currentOnly = await entSvc.ListClauseTemplatesAsync("SLA", "CL-TEST-99", currentOnly: true);
            Assert.Single(currentOnly);
            Assert.Equal(2, currentOnly[0].VersionNo);

            // Governance BI Excel & PDF + Single Contract PDF
            var xlsx = await exportSvc.ExportGovernanceBiExcelAsync();
            Assert.Equal((byte)'P', xlsx[0]);
            Assert.Equal((byte)'K', xlsx[1]);
            using (var ms = new MemoryStream(xlsx))
            using (var wb = new XLWorkbook(ms))
            {
                Assert.True(wb.Worksheets.Contains("TongQuan_GiaHan"));
                Assert.True(wb.Worksheets.Contains("CanhBao_HetHan_30_60_90"));
                Assert.True(wb.Worksheets.Contains("KyLo_Va_DieuKhoan"));
            }

            var pdf = await exportSvc.ExportGovernanceBiPdfAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));

            var singlePdf = await exportSvc.ExportSingleContractPdfAsync(id1);
            Assert.NotNull(singlePdf);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(singlePdf!, 0, 5));
        }
    }
}
