using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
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
/// Bộ kiểm thử hồi quy P0 &amp; P1 sau kiểm toán bảo mật MiniContract:
/// P0-1 [Authorize] &amp; TenantContext, P0-2 OTP không lộ &amp; persistent + khóa 5 lần sai,
/// P0-3 Cổng ký công khai, P0-4 Ký số &amp; kiểm chứng public key bền vững qua restart,
/// P0-5 CheckerAccept, P0-6 Khóa sửa sau ký &amp; FinishContract, P0-8 PBKDF2 &amp; Seeder không ghi đè mật khẩu,
/// P1-6 Trừ hạn mức Quota, P1-7 Hủy hàng loạt cập nhật trạng thái bên chưa ký.
/// </summary>
public class SecurityAndAuditFixesTests
{
    private static async Task<(AppDbContext db, IContractService svc, TurboBWave3Service w3, OtpService otp, SignatureService sig, SqliteConnection conn, string otpPath)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        await Seeder.SeedAsync(db);
        var otpPath = Path.Combine(Path.GetTempPath(), $"mc_otp_{Guid.NewGuid():N}.json");
        var otp = new OtpService(otpPath);
        var sig = new SignatureService();
        return (db, new ContractService(db, sig, otp), new TurboBWave3Service(db, sig), otp, sig, conn, otpPath);
    }

    [Fact]
    public void P0_1_TenantContext_DefaultsToEmpty_NeverFallsBackToDefaultOrg()
    {
        var tenant = new TenantContext();
        Assert.Equal(Guid.Empty, tenant.OrgId);
    }

    [Fact]
    public void P0_2_OtpService_PersistsAcrossRestart_And_LocksAfterFiveFailedAttempts()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mc_otp_persist_{Guid.NewGuid():N}.json");
        try
        {
            var otp1 = new OtpService(path);
            var code = otp1.Generate(9901);

            // Mô phỏng khởi động lại máy chủ bằng thực thể mới đọc cùng tệp lưu trữ
            var otp2 = new OtpService(path);
            for (int i = 0; i < 4; i++)
                Assert.False(otp2.Verify(9901, "000000"));

            // Lần sai thứ 5 khóa luôn OTP
            Assert.False(otp2.Verify(9901, "000000"));
            // Kể cả nhập đúng sau khi đã bị khóa vẫn phải trả false
            Assert.False(otp2.Verify(9901, code));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void P0_4_SignatureService_PersistsKeyAcrossRestart_And_VerifiesWithPublicKey()
    {
        var s1 = new SignatureService();
        var (sigVal, subject) = s1.SignContract(42, "HĐ Bảo mật", "Nội dung gốc", "Nguyễn Văn A");
        Assert.False(string.IsNullOrWhiteSpace(sigVal));
        Assert.False(string.IsNullOrWhiteSpace(subject));

        // Tạo instance mới (mô phỏng restart): vẫn kiểm chứng đúng chữ ký cũ
        var s2 = new SignatureService();
        Assert.True(s2.Verify(42, "HĐ Bảo mật", "Nội dung gốc", "Nguyễn Văn A", sigVal));
        // Sửa nội dung hoặc chữ ký -> thất bại
        Assert.False(s2.Verify(42, "HĐ Đã sửa", "Nội dung gốc", "Nguyễn Văn A", sigVal));
        Assert.False(s2.Verify(42, "HĐ Bảo mật", "Nội dung gốc", "Nguyễn Văn B", sigVal));
    }

    [Fact]
    public async Task P0_3_P0_5_P0_6_P1_6_P1_7_ContractWorkflow_SecurityGuards()
    {
        var (db, svc, w3, _, _, conn, otpPath) = await NewEnvAsync();
        using (conn)
        {
            try
            {
                // P1-6: Kiểm tra trừ QuotaUsed / QuotaRemain khi tạo hợp đồng
                var prov = await db.NetworkTenantProvisions.Where(x => x.FlagActive && x.QuotaIssued > 0).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
                decimal usedBefore = prov?.QuotaUsed ?? 0m;

                var id = await svc.CreateAsync(new Contract
                {
                    Title = "HĐ Kiểm toán P0/P1",
                    Body = "Nội dung cam kết",
                    FlagCheckOrderSign = true
                }, [
                    new ContractParty { Name = "Bên A", Email = "a@corp.vn", Role = PartyRole.PartyA, AccessKey = "SECRET123" },
                    new ContractParty { Name = "Bên B", Email = "b@corp.vn", Role = PartyRole.PartyB, AccessKey = "SECRET456" }
                ]);

                if (prov != null)
                {
                    await db.Entry(prov).ReloadAsync();
                    Assert.Equal(usedBefore + 1, prov.QuotaUsed);
                }

                var c = await svc.GetAsync(id);
                Assert.NotNull(c);
                // P0-3: UserToken phải dài ngẫu nhiên (không dạng TK-{id}-{pid})
                Assert.DoesNotContain($"TK-{c!.Id}-", c.Parties[0].UserToken!);
                Assert.True(c.Parties[0].UserToken!.Length >= 20);

                // P0-3: Chặn ký trên cổng khách hàng khi HĐ còn ở Nháp
                var draftSign = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput
                {
                    UserToken = c.Parties[0].UserToken!,
                    ContractCode = c.Code,
                    AccessKey = "SECRET123"
                });
                Assert.False(draftSign.ok);
                Assert.Contains("Nháp", draftSign.msg);

                // P0-5: Thêm người kiểm tra -> chặn SendAsync cho tới khi AcceptCheckerAsync
                var addChk = await svc.AddOrUpdateCheckerAsync(id, new CheckerInput
                {
                    UserCode = "phapche@vinacore.vn",
                    UserName = "Trần Minh Pháp",
                    Role = "checker"
                });
                Assert.True(addChk.ok);
                await Assert.ThrowsAsync<InvalidOperationException>(() => svc.SendAsync(id));

                var accChk = await svc.AcceptCheckerAsync(id, addChk.checker!.Id, "phapche@vinacore.vn", "Đã rà soát pháp lý");
                Assert.True(accChk.ok);
                Assert.True(accChk.checker!.FlagCheck);

                await svc.SendAsync(id);

                // P0-6: Chặn sửa thông tin bên ký & tham số khi HĐ đã gửi ký
                var patchAfterSend = await svc.PatchContractPartyAsync(id, c.Parties[0].Id, new ContractPartyPatchInput { Name = "Sửa lậu" });
                Assert.False(patchAfterSend.ok);

                var attrAfterSend = await svc.UpdateAttributeElementAsync(id, new ContractAttrEditInput
                {
                    AttributeContractCode = "ATTR1",
                    AttributeName = "Sửa lậu",
                    TestData = "123"
                });
                Assert.False(attrAfterSend.ok);

                // P0-3: Chặn Bên 2 ký trước Bên 1 khi FlagCheckOrderSign = true
                var outOfOrder = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput
                {
                    UserToken = c.Parties[1].UserToken!,
                    ContractCode = c.Code,
                    AccessKey = "SECRET456"
                });
                Assert.False(outOfOrder.ok);

                // P0-3: Chặn ký sai AccessKey
                var badAk = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput
                {
                    UserToken = c.Parties[0].UserToken!,
                    ContractCode = c.Code,
                    AccessKey = "WRONGKEY"
                });
                Assert.False(badAk.ok);

                // P0-3: Thông báo lỗi tiếng Việt khi token rỗng
                var badTok = await w3.SubmitCustomerSignAsync(new CustomerSignSubmitInput { UserToken = "", ContractCode = c.Code });
                Assert.False(badTok.ok);
                Assert.DoesNotContain("invalid token", badTok.msg, StringComparison.OrdinalIgnoreCase);

                // P1-7: Hủy hàng loạt phải cập nhật trạng thái bên chưa ký thành CANCELED
                var cancelRes = await svc.CancelMultiAsync([id]);
                Assert.True(cancelRes.ok);
                var cancelled = await svc.GetAsync(id);
                Assert.All(cancelled!.Parties, p => Assert.Equal("CANCELED", p.ContractPartyStatus));
            }
            finally
            {
                if (File.Exists(otpPath)) File.Delete(otpPath);
            }
        }
    }

    [Fact]
    public async Task P0_8_PasswordPbkdf2_And_SeederDoesNotOverwriteAdminPassword()
    {
        var (db, _, _, _, _, conn, otpPath) = await NewEnvAsync();
        using (conn)
        {
            try
            {
                var h1 = ContractActorAuth.HashPassword("Strong@123");
                var h2 = ContractActorAuth.HashPassword("Strong@123");
                Assert.StartsWith("PBKDF2$", h1);
                Assert.NotEqual(h1, h2); // salt riêng mỗi lần băm
                Assert.True(ContractActorAuth.VerifyPassword("Strong@123", h1));
                Assert.False(ContractActorAuth.VerifyPassword("Wrong@123", h1));

                // Đổi mật khẩu global admin rồi chạy lại Seeder -> KHÔNG bị ghi đè!
                var admin = await db.SysUsers.FirstAsync(u => u.UserCode == "kientlt59@gmail.com");
                var customHash = ContractActorAuth.HashPassword("CustomAdmin@999");
                admin.UserPasswordHash = customHash;
                await db.SaveChangesAsync();

                await Seeder.SeedAsync(db);
                var reloaded = await db.SysUsers.AsNoTracking().FirstAsync(u => u.UserCode == "kientlt59@gmail.com");
                Assert.Equal(customHash, reloaded.UserPasswordHash);
            }
            finally
            {
                if (File.Exists(otpPath)) File.Delete(otpPath);
            }
        }
    }

    [Fact]
    public async Task P0_1_P0_2_HttpAuth_And_NoOtpLeakage()
    {
        var (db, svc, w3, otp, sig, conn, otpPath) = await NewEnvAsync();
        using (conn)
        {
            try
            {
                var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
                builder.WebHost.UseUrls("http://127.0.0.1:0");
                builder.Services.AddSingleton<ITenantContext>(new TenantContext { OrgId = TenantContext.DefaultOrgId });
                builder.Services.AddSingleton(db);
                builder.Services.AddSingleton<ISignatureService>(sig);
                builder.Services.AddSingleton(otp);
                builder.Services.AddScoped<IContractService>(_ => svc);
                builder.Services.AddScoped<ITurboBWave3Service>(_ => w3);
                builder.Services.AddScoped<IContractTypeService, ContractTypeService>();
                builder.Services.AddScoped<IProductService, ProductService>();
                builder.Services.AddScoped<IOrgBranchService, OrgBranchService>();
                builder.Services.AddScoped<ICustomerService, CustomerService>();
                builder.Services.AddScoped<IUserService, UserService>();
                builder.Services.AddScoped<ITempContractService, TempContractService>();
                builder.Services.AddFleetObs();
                builder.Services.AddMiniContractAuthentication("https://minisso-pw2f.onrender.com");
                builder.Services.AddAuthorization();
                builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);

                await using var app = builder.Build();
                app.UseAuthentication();
                app.UseAuthorization();
                app.MapControllers();
                await app.StartAsync();

                var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
                using var client = new HttpClient(handler) { BaseAddress = new Uri(app.Urls.First()) };

                // Chưa đăng nhập -> 401
                var unauth = await client.GetAsync("/api/v1/contracts");
                Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

                // Đăng nhập sai tài khoản & sai mật khẩu phải trả cùng thông báo chung (không lộ user tồn tại)
                var badUser = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "khongtontai@vinacore.vn", password = "abc" });
                var badPass = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "sai" });
                Assert.Equal(HttpStatusCode.Unauthorized, badUser.StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, badPass.StatusCode);
                Assert.Equal(await badUser.Content.ReadAsStringAsync(), await badPass.Content.ReadAsStringAsync());

                // Đăng nhập hợp lệ -> 200
                var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { userCode = "admin@vinacore.vn", password = "Admin@123" });
                login.EnsureSuccessStatusCode();

                // P0-2: POST /otp không được trả trường "code" chứa OTP thật
                var contract = await db.Contracts.Include(c => c.Parties).FirstAsync();
                var otpResp = await client.PostAsync($"/api/v1/contracts/{contract.Id}/parties/{contract.Parties[0].Id}/otp", null);
                otpResp.EnsureSuccessStatusCode();
                var otpBody = await otpResp.Content.ReadAsStringAsync();
                Assert.DoesNotContain("\"code\"", otpBody, StringComparison.OrdinalIgnoreCase);

                // P0-2: GET esign/verify-otp không được trả trường "otpCode"
                var listOtpResp = await client.GetAsync($"/api/v1/esign/verify-otp?contractCode={contract.Code}");
                listOtpResp.EnsureSuccessStatusCode();
                var listOtpBody = await listOtpResp.Content.ReadAsStringAsync();
                Assert.DoesNotContain("\"otpCode\"", listOtpBody, StringComparison.OrdinalIgnoreCase);

                await app.StopAsync();
            }
            finally
            {
                if (File.Exists(otpPath)) File.Delete(otpPath);
            }
        }
    }
}
