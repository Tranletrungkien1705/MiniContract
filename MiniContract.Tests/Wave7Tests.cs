using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniContract.Controllers;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Wave 7 (12 màn Contract_Contract/* + ESign/*) &amp; 5 mục AUDIT_FIX_QUEUE_MiniContract_W6.md.
/// </summary>
public class Wave7Tests
{
    private static async Task<(
        AppDbContext db,
        ContractService cSvc,
        CustomerService custSvc,
        ContractTypeService ctSvc,
        TempContractService tplSvc,
        SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (
            db,
            new ContractService(db, new SignatureService(), new OtpService()),
            new CustomerService(db),
            new ContractTypeService(db),
            new TempContractService(db),
            conn);
    }

    [Fact]
    public async Task Wave6_AuditFix_AntiWipe_SendHistIndex_And_V10ErrorCode()
    {
        var (db, cSvc, custSvc, ctSvc, tplSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Contract_Contract_Info anti-wipe: ValPaymented, FlagCreatePartnerSignFirst, Parties/Files/Elements hidden fields
            var type = await db.ContractTypes.FirstAsync();
            var created = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "W7-ANTIWIPE-01",
                Title = "HĐ AntiWipe W6 Fix",
                TypeId = type.Id,
                Value = 100_000_000m,
                ValPaymented = 25_000_000m,
                FlagCreatePartnerSignFirst = true,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new()
                    {
                        PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true,
                        Name = "HTC", CustomerName = "Công ty HTC", TaxCode = "0100112233", Email = "a@vinacore.vn",
                        CustomerAddress = "Hà Nội", BankAccountNo = "19008899", RepresentPosition = "Giám đốc"
                    },
                    new()
                    {
                        PartyCode = "PARTY_B1", Role = PartyRole.PartyB,
                        Name = "Đối tác B", CustomerName = "TNHH Đối tác B", TaxCode = "0300556677", Email = "b@corp.vn",
                        CustomerAddress = "TP.HCM", BankAccountNo = "22001122", AccessKey = "KEEPKEY9"
                    }
                ],
                Files = [new() { ContractFileName = "PhuLuc.pdf", RefDocType = "ANNEX_KEEP", ContractFilePath = "/docs/pl.pdf" }],
                Elements = [new() { ElementId = "W7-EL-KEEP", PartyCode = "PARTY_B1", UserCodeSysSign = "U-B1", ElementType = "DIGITAL", ElementDes = "Chữ ký Bên B", PageWidth = 600, PageHeight = 850, FontSize1 = "13", FontSize2 = "11" }]
            });
            Assert.True(created.ok, created.msg);

            var mvcFormUpdate = await cSvc.UpdateFullAsync(created.data!.Id, new ContractUpsertFullInput
            {
                ContractNo = "W7-ANTIWIPE-01",
                Title = "HĐ AntiWipe W6 Fix Updated",
                TypeId = type.Id,
                Value = 100_000_000m,
                ValPaymented = null, // giả lập field bị bỏ qua
                FlagCreatePartnerSignFirst = null,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, Name = "HTC", Email = "a@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác B", Email = "b@corp.vn" }
                ],
                Files = [new() { ContractFileName = "PhuLuc.pdf" }],
                Elements = [new() { ElementId = "W7-EL-KEEP", ElementType = "DIGITAL", PartyCode = null, ElementWidth = 0, ElementHeight = 0 }]
            });
            Assert.True(mvcFormUpdate.ok, mvcFormUpdate.msg);
            var after = mvcFormUpdate.data!;
            Assert.Equal(25_000_000m, after.ValPaymented);
            Assert.True(after.FlagCreatePartnerSignFirst);
            Assert.Equal("TP.HCM", after.Parties[1].CustomerAddress);
            Assert.Equal("KEEPKEY9", after.Parties[1].AccessKey);
            Assert.Equal("ANNEX_KEEP", after.Files[0].RefDocType);
            Assert.Equal("PARTY_B1", after.Elements[0].PartyCode);
            Assert.Equal("U-B1", after.Elements[0].UserCodeSysSign);
            Assert.Equal("Chữ ký Bên B", after.Elements[0].ElementDes);
            Assert.Equal("13", after.Elements[0].FontSize1);

            // 2. Scripts_Pdf anti-wipe với replaceAll=true
            var savePdf = await cSvc.SaveContractElementsAsync(after.Id,
            [
                new() { ElementId = "W7-EL-KEEP", ElementType = "CONTRACTNO", ElementCode = "SO_HD", ElementName = "Số HĐ" }
            ], replaceAll: true);
            Assert.True(savePdf.ok, savePdf.msg);
            Assert.Equal("PARTY_B1", savePdf.elements[0].PartyCode);
            Assert.Equal("U-B1", savePdf.elements[0].UserCodeSysSign);
            Assert.Equal("Chữ ký Bên B", savePdf.elements[0].ElementDes);
            Assert.Equal("13", savePdf.elements[0].FontSize1);

            // 3. ApiV1Controller.ChangeContractType trả đúng mã lỗi V10 thật ErrVinaContract.Mst_ContractType_CheckDB_OrganNotFound
            var apiCtrl = new ApiV1Controller(
                cSvc, ctSvc, new ProductService(db), new OrgBranchService(db), custSvc,
                new UserService(db), tplSvc, new NoopCache(), new TenantContext { OrgId = TenantContext.DefaultOrgId });
            var nf = Assert.IsType<NotFoundObjectResult>(await apiCtrl.ChangeContractType(999999, null));
            Assert.Contains("ErrVinaContract.Mst_ContractType_CheckDB_OrganNotFound", nf.Value!.ToString());

            // 4. Scripts_CreateContract batch payload với tContractCode + contractNoGenMode="NHAPEXCEL"
            var batchOk = await cSvc.CreateMultiAsync(new CreateMultiInput
            {
                TContractCode = "MHD-MB-001",
                TypeId = type.Id,
                ContractNoGenMode = "NHAPEXCEL",
                ContractName = "HĐ Scripts_CreateContract",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Rows =
                [
                    new() { ContractNo = "SC-W7-01", CustomerName = "Alpha", TaxCode = "0107770001", Email = "alpha@w7.vn" },
                    new() { ContractNo = "SC-W7-02", CustomerName = "Beta", TaxCode = "0107770002", Email = "beta@w7.vn" }
                ]
            });
            Assert.True(batchOk.Ok, batchOk.Message);
            Assert.Equal(2, batchOk.CreatedIds.Count);

            // 5. SendHist & Resend via API v1 JSON endpoint (replacing legacy MVC form post)
            var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
            var testBuilder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = repoRoot,
                ApplicationName = typeof(ApiV1Controller).Assembly.GetName().Name
            });
            testBuilder.WebHost.UseUrls("http://127.0.0.1:0");
            testBuilder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
            testBuilder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));
            testBuilder.Services.AddSingleton<ISignatureService, SignatureService>();
            testBuilder.Services.AddSingleton<OtpService>();
            testBuilder.Services.AddScoped<IContractService, ContractService>();
            testBuilder.Services.AddScoped<ICustomerService, CustomerService>();
            testBuilder.Services.AddScoped<IContractTypeService, ContractTypeService>();
            testBuilder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
            testBuilder.Services.AddScoped<IUserService, UserService>();
            testBuilder.Services.AddScoped<IProductService, ProductService>();
            testBuilder.Services.AddScoped<ITempContractService, TempContractService>();
            testBuilder.Services.AddScoped<ITurboBService, TurboBService>();
            testBuilder.Services.AddScoped<ITurboBWave2Service, TurboBWave2Service>();
            testBuilder.Services.AddScoped<ITurboBWave3Service, TurboBWave3Service>();
            testBuilder.Services.AddScoped<ITurboBWave4Service, TurboBWave4Service>();
            testBuilder.Services.AddScoped<ITurboBWave5Service, TurboBWave5Service>();
            testBuilder.Services.AddScoped<IEnterpriseClosureService, EnterpriseClosureService>();
            testBuilder.Services.AddScoped<IContractExportService, ContractExportService>();
            testBuilder.Services.AddScoped<IContractEnterpriseService, ContractEnterpriseService>();
            testBuilder.Services.AddFleetObs();
            testBuilder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
            testBuilder.Services.AddAuthorization();
            testBuilder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);
            await using var testApp = testBuilder.Build();
            testApp.UseAuthentication();
            testApp.UseAuthorization();
            testApp.MapControllers();
            await testApp.StartAsync();

            var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new System.Net.CookieContainer() };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(testApp.Urls.First()) };
            var loginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
            loginRes.EnsureSuccessStatusCode();
            var sendTarget = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "W7-SENDHIST-IDX",
                Title = "HĐ Test Resend API",
                TypeId = type.Id,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác Index", Email = "idx0@w7.vn" }
                ]
            });
            Assert.True(sendTarget.ok);
            var targetId = sendTarget.data!.Id;
            var targetToken = sendTarget.data.Parties.First(p => !p.FlagOrgCreate).UserToken!;

            var getHist = await client.GetAsync($"/api/v1/contracts/{targetId}/send-hist");
            getHist.EnsureSuccessStatusCode();

            var postResp = await client.PostAsJsonAsync($"/api/v1/contracts/{targetId}/resend", new[]
            {
                new ResendItemInput
                {
                    PartyCode = "PARTY_B1",
                    PartyName = "Đối tác Index",
                    UserName = "Đối tác Index",
                    UserToken = targetToken,
                    ChannelType = "EMAIL",
                    BulletinType = "CONTRACT",
                    InfoReceive = "row2@w7.vn"
                }
            });
            postResp.EnsureSuccessStatusCode();
            var savedHists = await cSvc.GetSendHistAsync(targetId);
            Assert.Contains(savedHists, h => h.InfoReceive == "row2@w7.vn" && h.UserToken == targetToken);
            await testApp.StopAsync();
        }
    }

    [Fact]
    public async Task Wave7_PartyPatch_RefNo_DynamicCols_And_BatchProcessIsolation()
    {
        var (db, cSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Partial PUT anti-wipe trên ContractParty
            var draft = await db.Contracts.Include(c => c.Parties).FirstAsync(c => c.Status == ContractStatus.Draft);
            var pB = draft.Parties.First(p => !p.FlagOrgCreate);
            pB.AccessKey = "PARTYKEY1";
            pB.BankAccountNo = "99887766";
            pB.CustomerAddress = "Đà Nẵng";
            await db.SaveChangesAsync();

            var patchOk = await cSvc.PatchContractPartyAsync(draft.Id, pB.Id, new ContractPartyPatchInput
            {
                SignPosition = "Trưởng phòng mua hàng",
                AccessKey = null,
                BankAccountNo = null,
                CustomerAddress = null
            });
            Assert.True(patchOk.ok, patchOk.msg);
            Assert.Equal("Trưởng phòng mua hàng", patchOk.data!.SignPosition);
            Assert.Equal("PARTYKEY1", patchOk.data.AccessKey);
            Assert.Equal("99887766", patchOk.data.BankAccountNo);
            Assert.Equal("Đà Nẵng", patchOk.data.CustomerAddress);

            // Case âm: AccessKey quá ngắn -> reject
            var badAk = await cSvc.PatchContractPartyAsync(draft.Id, pB.Id, new ContractPartyPatchInput { AccessKey = "12" });
            Assert.False(badAk.ok);
            Assert.Contains("AccessKeyInvalidLength", badAk.msg);

            // 2. BuildDynamicPartyColumnsAsync
            var (tpl, cols) = await cSvc.BuildDynamicPartyColumnsAsync(null);
            Assert.NotNull(tpl);
            Assert.Contains(cols, c => c.Code == "ContractNo" && c.Required);
            Assert.Contains(cols, c => c.Code == "MST" && c.Required);
            Assert.Contains(cols, c => c.Code == "UserEmail" && c.Required);

            // 3. BindDataContractRefNo: chỉ trả HĐ đã ký CONFIRMED + đang thực hiện (EffStatus.Processing)
            var refPage = await cSvc.SearchContractRefNoPagedAsync(null, null, null, onlyProcessing: true, page: 0, pageSize: 10);
            Assert.True(refPage.TotalCount >= 1);
            Assert.All(refPage.Items, c =>
            {
                Assert.Equal(ContractStatus.Completed, c.Status);
                Assert.Equal(EffStatus.Processing, c.EffStatus);
                Assert.False(c.FlagContractAnnex);
            });

            // 4. ProcessMultiBatchAsync: cô lập lỗi từng dòng (dòng 1 hợp lệ OK, dòng 2 AccessKey ngắn NG)
            var type = await db.ContractTypes.FirstAsync();
            var (batchGuid, act, batchRows) = await cSvc.ProcessMultiBatchAsync(new CreateMultiInput
            {
                TContractCode = "MHD-MB-001",
                TypeId = type.Id,
                ContractName = "HĐ Lô Batch W7",
                ContractNoGenMode = "NHAPEXCEL",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Rows =
                [
                    new() { ContractNo = "W7-BATCH-OK", CustomerName = "Khách OK", TaxCode = "0101112223", Email = "ok@w7.vn", AccessKey = "VALIDKEY1" },
                    new() { ContractNo = "W7-BATCH-NG", CustomerName = "Khách Lỗi", TaxCode = "0101112224", Email = "ng@w7.vn", AccessKey = "12" }
                ]
            }, "SAVEANDSEND");
            Assert.Equal("SAVEANDSEND", act);
            Assert.Equal(2, batchRows.Count);
            Assert.Single(batchRows, x => x.Message == "OK" && x.ContractNo == "W7-BATCH-OK");
            var ngRow = Assert.Single(batchRows, x => x.Message == "NG" && x.ContractNo == "W7-BATCH-NG");
            Assert.Contains("ErrVinaContract.Contract_Contract_SaveX_Input_ContractContractUser_AccessKeyInvalidLength", ngRow.Detail);

            var persisted = await cSvc.GetBatchResultsAsync(batchGuid);
            Assert.Equal(2, persisted.Count);
            var csvBytes = await cSvc.ExportBatchResultsCsvAsync(batchGuid);
            Assert.Contains("W7-BATCH-OK", System.Text.Encoding.UTF8.GetString(csvBytes));
        }
    }

    [Fact]
    public async Task Wave7_SendMulti_ESignServer_ESignRemote_And_PartyRemoteSigning()
    {
        var (db, cSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var type = await db.ContractTypes.FirstAsync();
            var c1 = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "W7-SRV-01",
                Title = "HĐ Ký Server CA",
                TypeId = type.Id,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác Server", Email = "b@srv.vn", AccessKey = "SECRET77" }
                ]
            });
            var c2 = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "W7-REM-02",
                Title = "HĐ Ký Remote + PartySign OTP",
                TypeId = type.Id,
                FlagCheckOTP = true,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác Remote", Email = "b@rem.vn", AccessKey = "REMKEY88" }
                ]
            });
            Assert.True(c1.ok && c2.ok);

            // 1. Modal_SendMulti: gửi NOTRECIEVEDONLY
            var sendSummary1 = await cSvc.SendMultiContractsAsync([c1.data!.Id, c2.data!.Id], "NOTRECIEVEDONLY");
            Assert.True(sendSummary1.Success);
            Assert.Equal(2, sendSummary1.TotalSentUsers);

            // Gửi lại lần 2 với NOTRECIEVEDONLY -> 0 người nhận mới vì đã FlagSendUser=true
            var sendSummary2 = await cSvc.SendMultiContractsAsync([c1.data.Id], "NOTRECIEVEDONLY");
            Assert.Equal(0, sendSummary2.TotalSentUsers);

            // Gửi ALL -> gửi lại tất cả đối tác
            var sendSummaryAll = await cSvc.SendMultiContractsAsync([c1.data.Id], "ALL");
            Assert.Equal(1, sendSummaryAll.TotalSentUsers);

            // 2. ESignServer: case âm sai phiên bản file -> trả đúng mã lỗi V10 và không đổi trạng thái
            var badVer = await cSvc.ApprovedAndSignServerOrRemoteAsync(c1.data.Id, new ESignRequestInput
            {
                ActionMode = "approve_send",
                ExpectedFileVersion = "9.9"
            }, isRemote: false);
            Assert.False(badVer.ok);
            Assert.Equal("ErrVinaContract.Contract_Contract_PartySignX_Invalid_ContractFileVersion", badVer.errorCode);

            // Case dương ESignServer
            var srvOk = await cSvc.ApprovedAndSignServerOrRemoteAsync(c1.data.Id, new ESignRequestInput
            {
                ActionMode = "approve_send",
                SerialNumberCA = "SRV-W7-999"
            }, isRemote: false);
            Assert.True(srvOk.ok, srvOk.msg);
            Assert.Equal("SERVER", srvOk.data!.Signatures.Last().SignType);
            Assert.Equal("SRV-W7-999", srvOk.data.Signatures.Last().SerialNumberCA);

            // 3. ESignRemote cho bên A của c2 (FlagCheckOTP=true => cấp OTP cho bên A)
            var c2Loaded = await cSvc.GetAsync(c2.data.Id);
            var c2PartyA = c2Loaded!.Parties.First(p => p.FlagOrgCreate);
            var c2PartyB = c2Loaded.Parties.First(p => !p.FlagOrgCreate);
            var otpA = cSvc.OtpGenerate(c2PartyA.Id);
            var remOk = await cSvc.ApprovedAndSignServerOrRemoteAsync(c2.data.Id, new ESignRequestInput
            {
                ActionMode = "approve_send",
                PartyId = c2PartyA.Id,
                Method = SignMethod.Otp,
                OtpCode = otpA,
                SupplierCode = "VNPT-SMARTCA",
                RemoteSignAgreementUUID = "agr-w7-002",
                AuthenCode = "EXPLICIT/PIN"
            }, isRemote: true);
            Assert.True(remOk.ok, remOk.msg);
            var remSig = remOk.data!.Signatures.Last();
            Assert.Equal("REMOTE", remSig.SignType);
            Assert.Equal("VNPT-SMARTCA", remSig.SupplierCode);
            Assert.Equal("agr-w7-002", remSig.RemoteSignAgreementUUID);

            // 4. ESign/RemoteSigning + PartySign: case âm sai UserToken, thiếu OTP, sai OTP
            var badToken = await cSvc.PartyRemoteSignAsync(new PartyRemoteSignInput
            {
                ContractId = c2.data.Id,
                UserToken = "WRONG-TOKEN"
            });
            Assert.False(badToken.Ok);
            Assert.Equal("ErrVinaContract.Contract_Contract_PartySignX_Invalid_UserToken", badToken.ErrorCode);

            var nullOtp = await cSvc.PartyRemoteSignAsync(new PartyRemoteSignInput
            {
                ContractId = c2.data.Id,
                UserToken = c2PartyB.UserToken!,
                AccessKey = "REMKEY88",
                OtpCode = ""
            });
            Assert.False(nullOtp.Ok);
            Assert.Equal("ErrVinaContract.Contract_Contract_PartySignX_OtpCodeNull", nullOtp.ErrorCode);

            var badOtp = await cSvc.PartyRemoteSignAsync(new PartyRemoteSignInput
            {
                ContractId = c2.data.Id,
                UserToken = c2PartyB.UserToken!,
                AccessKey = "REMKEY88",
                OtpCode = "000000"
            });
            Assert.False(badOtp.Ok);
            Assert.Equal("ErrVinaContract.Contract_Contract_PartySignX_Invalid_OtpCode", badOtp.ErrorCode);

            // Case dương PartyRemoteSign -> hoàn tất hợp đồng & trả FileUrl cho ESign/Success
            var otpB = cSvc.OtpGenerate(c2PartyB.Id);
            var partyOk = await cSvc.PartyRemoteSignAsync(new PartyRemoteSignInput
            {
                ContractId = c2.data.Id,
                UserToken = c2PartyB.UserToken!,
                AccessKey = "REMKEY88",
                OtpCode = otpB,
                SupplierCode = "VNPT-SMARTCA",
                RemoteSignAgreementUUID = "agr-party-b-777",
                AuthenCode = "EXPLICIT/PIN"
            });
            Assert.True(partyOk.Ok, partyOk.Message);
            Assert.False(string.IsNullOrWhiteSpace(partyOk.FileUrl));
            var completedC2 = await cSvc.GetAsync(c2.data.Id);
            Assert.Equal(ContractStatus.Completed, completedC2!.Status);
            Assert.Equal("agr-party-b-777", completedC2.Signatures.Last().RemoteSignAgreementUUID);
        }
    }

    private sealed class NoopCache : ICache
    {
        public bool Enabled => false;
        public Task<T?> GetAsync<T>(string key) => Task.FromResult<T?>(default);
        public Task SetAsync<T>(string key, T value, TimeSpan ttl) => Task.CompletedTask;
        public Task RemoveByPrefixAsync(string prefix) => Task.CompletedTask;
    }
}
