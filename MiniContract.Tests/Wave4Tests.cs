using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Wave 4 — phủ đủ 6 màn hình mới:
/// 1. Contract_Contract/Create.cshtml
/// 2. Contract_Contract/Update.cshtml
/// 3. Contract_Contract/Detail.cshtml
/// 4. Contract_Contract/Sign.cshtml
/// 5. Mst_ContractType/Index.cshtml
/// 6. Mst_Customer/Create.cshtml
/// </summary>
public class Wave4Tests
{
    private static async Task<(
        AppDbContext db,
        ContractService cSvc,
        ContractTypeService ctSvc,
        CustomerService custSvc,
        OtpService otpSvc,
        SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        var otp = new OtpService();
        return (
            db,
            new ContractService(db, new SignatureService(), otp),
            new ContractTypeService(db),
            new CustomerService(db),
            otp,
            conn);
    }

    [Fact]
    public async Task Wave4_1_ContractCreate_Guards_And_FullRoundTrip()
    {
        var (db, cSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var type = await db.ContractTypes.FirstAsync();

            // Case âm: thiếu tên hợp đồng
            var badTitle = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                Title = "",
                Parties = [new() { Name = "A" }]
            });
            Assert.False(badTitle.ok);

            // Case âm: kênh SMS nhưng thiếu SĐT đối tác
            var badSms = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                Title = "HĐ thiếu SĐT",
                ChannelTypeContract = "SMS",
                ChannelTypeOTP = "EMAIL",
                Parties = [new() { Name = "Bên A", Email = "a@corp.vn", Role = PartyRole.PartyA }]
            });
            Assert.False(badSms.ok);

            // Case âm: phụ lục trỏ vào HĐ chưa hoàn tất (Draft)
            var draft = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Draft);
            var badAnnex = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                Title = "Phụ lục lỗi",
                FlagContractAnnex = true,
                ContractRefNo = draft.ContractNo,
                Parties = [new() { Name = "Bên A", Email = "a@corp.vn", Role = PartyRole.PartyA }]
            });
            Assert.False(badAnnex.ok);

            // Case dương: Tạo đầy đủ 2 bên + File + Elements + save_send
            var completed = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Completed && !c.FlagContractAnnex);
            var okRes = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ActionMode = "save_send",
                TContractCode = "MAU-W4-01",
                TContracName = "Mẫu Wave 4",
                ContractNo = "W4-CR-0001",
                Title = "Hợp đồng tạo mới Wave 4",
                TypeId = type.Id,
                FlagContractAnnex = true,
                ContractRefNo = completed.ContractNo,
                Value = 50_000_000m,
                CurrencyCode = "USD",
                CurrencyRate = 25_000m,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                FlagCheckOrderSign = true,
                FlagSysGenAccessKey = true,
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, CustomerName = "HTC", Name = "Nguyễn A", Email = "a@vinacore.vn", TaxCode = "0100112233" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, CustomerName = "Đối tác B", Name = "Trần B", Email = "b@partner.vn", TaxCode = "0300998877" }
                ],
                Files = [new() { ContractFileName = "PhuLucKemTheo.pdf", ContractFileDesc = "Bảng giá", FlagPublic = true }],
                Elements =
                [
                    new() { ElementType = "DIGITAL", PartyCode = "PARTY_A", ElementName = "Chữ ký A", PageIdx = 1, ElementX = 60, ElementY = 640 },
                    new() { ElementType = "TEXT", PartyCode = "PARTY_A", ElementCode = "SO_NGAY", ElementName = "Số ngày thanh toán", ElementTypeValue = "30 ngày" }
                ]
            });
            Assert.True(okRes.ok, okRes.msg);
            Assert.NotNull(okRes.data);
            Assert.Equal(ContractStatus.Sent, okRes.data!.Status);
            Assert.Equal(2, okRes.data.Parties.Count);
            Assert.All(okRes.data.Parties, p => Assert.False(string.IsNullOrWhiteSpace(p.AccessKey)));
            Assert.Single(okRes.data.Files);
            Assert.Equal(2, okRes.data.Elements.Count);
            Assert.Equal(1_250_000_000_000m, okRes.data.ValExchange);
        }
    }

    [Fact]
    public async Task Wave4_2_ContractUpdate_OnlyDraft_And_ReplacesChildrenSafely()
    {
        var (db, cSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var sent = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Sent);
            var badSent = await cSvc.UpdateFullAsync(sent.Id, new ContractUpsertFullInput
            {
                Title = "Không được sửa HĐ đã gửi",
                Parties = [new() { Name = "A", Email = "a@x.vn" }]
            });
            Assert.False(badSent.ok);

            var draft = await db.Contracts.Include(c => c.Parties).FirstAsync(c => c.Status == ContractStatus.Draft);
            var upd = await cSvc.UpdateFullAsync(draft.Id, new ContractUpsertFullInput
            {
                ActionMode = "save",
                ContractNo = "W4-UPD-001",
                Title = "HĐ Nháp đã chỉnh sửa toàn phần",
                TypeId = draft.TypeId,
                Value = 99_000_000m,
                ValPaymented = 19_000_000m,
                Note = "Đã cập nhật ghi chú Wave 4",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, CustomerName = "HTC", Name = "A1", Email = "a1@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, CustomerName = "Partner Mới", Name = "B1", Email = "b1@p.vn" }
                ],
                Files = [new() { ContractFileName = "TaiLieuMoi.pdf", FlagPublic = false }],
                Elements = [new() { ElementType = "DIGITAL", PartyCode = "PARTY_B1", ElementName = "Ký B1", PageIdx = 2 }]
            });
            Assert.True(upd.ok, upd.msg);
            Assert.Equal("W4-UPD-001", upd.data!.ContractNo);
            Assert.Equal(80_000_000m, upd.data.ValRemain);
            Assert.Single(upd.data.Files);
            Assert.False(upd.data.Files[0].FlagPublic);
            Assert.Single(upd.data.Elements);
            Assert.Equal(2, upd.data.Elements[0].PageIdx);
        }
    }

    [Fact]
    public async Task Wave4_3_ContractDetail_RemarkGuard_And_CopyContract()
    {
        var (db, cSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var completed = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Completed);
            var detail = await cSvc.GetAsync(completed.Id);
            Assert.NotNull(detail);
            Assert.True(detail!.Parties.Count >= 2);
            Assert.All(detail.Parties, p => Assert.True(p.HasSigned));

            // Case âm: HĐ đã hoàn tất không cho sửa ghi chú
            var badRemark = await cSvc.UpdateRemarkAsync(completed.Id, "Thử sửa HĐ đã ký xong");
            Assert.False(badRemark.ok);

            // Copy & tạo sang bản nháp mới → cho phép sửa ghi chú (cắt tối đa 400 ký tự)
            var copy = await cSvc.CopyContractAsync(completed.Id);
            Assert.True(copy.ok, copy.msg);
            Assert.NotNull(copy.newId);
            var copied = await cSvc.GetAsync(copy.newId!.Value);
            Assert.Equal(ContractStatus.Draft, copied!.Status);
            Assert.Contains("(Bản sao)", copied.Title);

            var okRemark = await cSvc.UpdateRemarkAsync(copied.Id, "Ghi chú chi tiết hợp đồng sao chép");
            Assert.True(okRemark.ok, okRemark.msg);
            Assert.Equal("Ghi chú chi tiết hợp đồng sao chép", (await cSvc.GetAsync(copied.Id))!.Note);
        }
    }

    [Fact]
    public async Task Wave4_4_ContractSign_OrderGuard_Otp_And_VersionGuard()
    {
        var (db, cSvc, _, _, otpSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var created = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ActionMode = "save_send",
                ContractNo = "W4-SIGN-001",
                Title = "HĐ kiểm thử quy trình ký Wave 4",
                FlagCheckOrderSign = true,
                FlagCreatePartnerSignFirst = true,
                FlagCheckOTP = true,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, CustomerName = "HTC", Name = "Người tạo A", Email = "a@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, FlagOrgCreate = false, CustomerName = "Đối tác B", Name = "Đối tác B", Email = "b@p.vn" }
                ],
                Elements =
                [
                    new() { ElementType = "DIGITAL", PartyCode = "PARTY_B1", ElementName = "Ô ký B1", PageIdx = 1 },
                    new() { ElementType = "DIGITAL", PartyCode = "PARTY_A", ElementName = "Ô ký A", PageIdx = 1 }
                ]
            });
            Assert.True(created.ok, created.msg);
            var c = created.data!;
            var partyA = c.Parties.First(p => p.FlagOrgCreate);
            var partyB = c.Parties.First(p => !p.FlagOrgCreate);

            // Kiểm tra trạng thái trang Sign khi chọn nhầm PartyA (phải trả Waiting vì FlagCreatePartnerSignFirst)
            var stateA = await cSvc.GetSigningViewStateAsync(c.Id, partyA.Id);
            Assert.NotNull(stateA);
            Assert.Equal("Waiting", stateA!.SigningStatus);

            // PartyB là bên đầu tiên được ký (Pending)
            var stateB = await cSvc.GetSigningViewStateAsync(c.Id, partyB.Id);
            Assert.Equal("Pending", stateB!.SigningStatus);
            Assert.Single(stateB.PosListSigning);

            // Case âm: sai phiên bản file
            var otpB = otpSvc.Generate(partyB.Id);
            var badVer = await cSvc.SignInfoAsync(c.Id, new SignInfoInput
            {
                PartyId = partyB.Id,
                Method = SignMethod.DigitalCertificate,
                OtpCode = otpB,
                ExpectedFileVersion = "9.9"
            });
            Assert.False(badVer.ok);

            // Case âm: sai OTP khi FlagCheckOTP=true
            var badOtp = await cSvc.SignInfoAsync(c.Id, new SignInfoInput
            {
                PartyId = partyB.Id,
                Method = SignMethod.DigitalCertificate,
                OtpCode = "000000",
                ExpectedFileVersion = c.ContractFileVersion
            });
            Assert.False(badOtp.ok);

            // Case dương: PartyB ký thành công → mở khóa PartyA → PartyA ký thành công → Completed
            var signB = await cSvc.SignInfoAsync(c.Id, new SignInfoInput
            {
                PartyId = partyB.Id,
                Method = SignMethod.DigitalCertificate,
                OtpCode = otpB,
                SerialNumberCA = "SN-W4-B",
                ExpectedFileVersion = c.ContractFileVersion
            });
            Assert.True(signB.ok, signB.msg);

            var stateA2 = await cSvc.GetSigningViewStateAsync(c.Id, partyA.Id);
            Assert.Equal("Pending", stateA2!.SigningStatus);

            var otpA = otpSvc.Generate(partyA.Id);
            var signA = await cSvc.SignInfoAsync(c.Id, new SignInfoInput
            {
                PartyId = partyA.Id,
                Method = SignMethod.Otp,
                OtpCode = otpA,
                ExpectedFileVersion = stateA2.Contract.ContractFileVersion
            });
            Assert.True(signA.ok, signA.msg);

            var finalState = await cSvc.GetSigningViewStateAsync(c.Id, partyA.Id);
            Assert.Equal("Finished", finalState!.SigningStatus);
            Assert.Equal(2, finalState.ConfirmedElements.Count);
        }
    }

    [Fact]
    public async Task Wave4_5_MstContractType_Guards_PartialPatch_And_DeleteInUse()
    {
        var (db, _, ctSvc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: mã trống / tiền tố chứa ký tự đặc biệt cấm / độ dài > 9
            Assert.False((await ctSvc.CreateAsync(new ContractTypeUpsertInput { Code = "", Name = "Test" })).ok);
            Assert.False((await ctSvc.CreateAsync(new ContractTypeUpsertInput
            {
                Code = "BAD1",
                Name = "Loại lỗi ký tự",
                FlagGenContractNo = true,
                TypefixCode = "PREFIX",
                TypefixInput = "HD@2026#",
                SeqNumberLength = 4
            })).ok);
            Assert.False((await ctSvc.CreateAsync(new ContractTypeUpsertInput
            {
                Code = "BAD2",
                Name = "Loại lỗi độ dài",
                FlagGenContractNo = true,
                TypefixCode = "PREFIX",
                TypefixInput = "HD-",
                SeqNumberLength = 10
            })).ok);

            // Case dương: Tạo mới đầy đủ cấu hình sinh số + kênh gửi + mẫu
            var cr = await ctSvc.CreateAsync(new ContractTypeUpsertInput
            {
                Code = "NTW4",
                Name = "Hợp đồng Nguyên tắc W4",
                Description = "Mô tả gốc",
                BodyTemplate = "Nội dung mẫu gốc",
                FlagGenContractNo = true,
                TypefixCode = "PREFIX",
                TypefixInput = "NTW4-2026-",
                SeqNumberLength = 4,
                FlagEmailContract = true,
                FlagSMSContract = true,
                FormCodeEmailContract = "MAIL_NTW4",
                FormCodeEmailOTP = "OTP_NTW4"
            });
            Assert.True(cr.ok, cr.msg);

            // Gợi ý số hợp đồng tự sinh
            var suggested = await ctSvc.SuggestContractNoAsync(cr.data!.Id);
            Assert.Equal("NTW4-2026-0001", suggested);

            // Partial Patch chỉ đổi Name → BodyTemplate & FormCodeEmailContract & FlagSMSContract giữ nguyên
            var patch = await ctSvc.PatchAsync(cr.data.Id, new ContractTypeUpsertInput { Name = "HĐ Nguyên tắc W4 (Sửa)" });
            Assert.True(patch.ok, patch.msg);
            Assert.Equal("Nội dung mẫu gốc", patch.data!.BodyTemplate);
            Assert.Equal("MAIL_NTW4", patch.data.FormCodeEmailContract);
            Assert.True(patch.data.FlagSMSContract);

            // Case âm: Xóa loại HĐ đang được sử dụng trong bảng Contracts → bị chặn
            var inUseType = await db.ContractTypes.FirstAsync(t => db.Contracts.Any(c => c.TypeId == t.Id));
            var delInUse = await ctSvc.DeleteAsync(inUseType.Id);
            Assert.False(delInUse.ok);
            Assert.Contains("ErrVinaContract.Mst_ContractType_Delete_ContractTypeUsed", delInUse.msg);

            // Case dương: Xóa loại HĐ chưa dùng → thành công
            var delOk = await ctSvc.DeleteAsync(cr.data.Id);
            Assert.True(delOk.ok, delOk.msg);

            // Search lọc chính xác
            var search = await ctSvc.SearchAsync(new ContractTypeSearchFilter { FlagGenContractNo = true });
            Assert.True(search.Items.Count >= 1);
            Assert.All(search.Items, x => Assert.True(x.Type.FlagGenContractNo));
        }
    }

    [Fact]
    public async Task Wave4_6_CustomerCreate_AllCanonicalColumns_And_SqliteMigration()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        using (conn)
        {
            // Giả lập DB cũ trước Wave 4 thiếu cột Wave 4 trên ContractTypes & Customers (bẫy #28)
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    CREATE TABLE "Orgs" ("Id" TEXT PRIMARY KEY, "Name" TEXT NOT NULL, "ApiKey" TEXT NOT NULL, "CreatedAt" TEXT NOT NULL);
                    CREATE TABLE "ContractTypes" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrgId" TEXT NOT NULL, "Name" TEXT NOT NULL, "Code" TEXT, "BodyTemplate" TEXT);
                    CREATE TABLE "Contracts" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrgId" TEXT NOT NULL, "Code" TEXT NOT NULL, "Title" TEXT NOT NULL, "TypeId" INTEGER, "Body" TEXT NOT NULL, "Value" TEXT NOT NULL, "Status" INTEGER NOT NULL, "CreatedBy" TEXT NOT NULL, "Note" TEXT, "CreatedAt" TEXT NOT NULL, "SentAt" TEXT, "CompletedAt" TEXT);
                    CREATE TABLE "Parties" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrgId" TEXT NOT NULL, "ContractId" INTEGER NOT NULL, "Name" TEXT NOT NULL, "TaxCode" TEXT, "Email" TEXT, "Phone" TEXT, "Role" INTEGER NOT NULL, "SignOrder" INTEGER NOT NULL, "HasSigned" INTEGER NOT NULL, "SignedAt" TEXT);
                    CREATE TABLE "Signatures" ("Id" INTEGER PRIMARY KEY AUTOINCREMENT, "OrgId" TEXT NOT NULL, "ContractId" INTEGER NOT NULL, "PartyId" INTEGER NOT NULL, "Method" INTEGER NOT NULL, "SignerName" TEXT NOT NULL, "CertSubject" TEXT, "SignatureValue" TEXT, "SignedAt" TEXT NOT NULL);
                    """;
                await cmd.ExecuteNonQueryAsync();
            }

            var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
            await Seeder.SeedAsync(db);

            var custSvc = new CustomerService(db);
            var cr = await custSvc.CreateAsync(new CustomerUpsertInput
            {
                CustomerCode = "KH-W4-FULL",
                CustomerName = "Công ty CP Wave 4",
                CustomerNameEN = "Wave 4 JSC",
                CustomerType = "DN",
                CustomerGrpCode = "KH-DN",
                CustomerSourceCode = "WEB",
                CustomerSourceNameActual = "Hội chợ CNTT 2026",
                CustomerGender = "MALE",
                CustomerPhoneNo = "02438889999",
                CustomerMobilePhone = "0908887776",
                CustomerAddress = "Số 1 Duy Tân, Cầu Giấy, Hà Nội",
                CustomerEmail = "w4@corp.vn",
                CustomerAvatarName = "logo.png",
                CustomerAvatarPath = "/uploads/logo.png",
                GovIDType = "CCCD",
                GovIDCardNo = "001099001122",
                GovIDCardDate = new DateTime(2022, 5, 10),
                GovIDCardPlace = "Cục CSQLHC về TTXH",
                ListOfCustDynamicFieldValue = "{\"HAN_MUC\":\"500000000\"}",
                GLN = "893000000001",
                MST = "0108889991",
                BankCode = "VCB",
                BankName = "Vietcombank",
                BankAccountNo = "001100223344",
                RepresentName = "Lê Văn Bốn",
                RepresentPosition = "Tổng Giám đốc",
                InvoiceCustomerName = "Kế toán Wave 4",
                InvoiceOrgName = "Công ty CP Wave 4",
                InvoiceEmailSend = "hoadon@w4.vn",
                FlagDealer = true,
                FlagSupplier = true,
                FlagShipper = true,
                FlagEndUser = true,
                FlagBank = false,
                FlagInsurrance = true,
                FlagActive = true
            });
            Assert.True(cr.ok, cr.msg);
            var reloaded = await custSvc.GetAsync(cr.data!.Id);
            Assert.NotNull(reloaded);
            Assert.Equal("Hội chợ CNTT 2026", reloaded!.CustomerSourceNameActual);
            Assert.Equal("Cục CSQLHC về TTXH", reloaded.GovIDCardPlace);
            Assert.Equal("{\"HAN_MUC\":\"500000000\"}", reloaded.ListOfCustDynamicFieldValue);
            Assert.Equal("893000000001", reloaded.GLN);
            Assert.True(reloaded.FlagShipper);
            Assert.True(reloaded.FlagInsurrance);

            // Partial update không wipe các cột mới Wave 4
            var upd = await custSvc.UpdateAsync(reloaded.Id, new CustomerUpsertInput { Remark = "Cập nhật nhẹ" });
            Assert.True(upd.ok, upd.msg);
            Assert.Equal("Hội chợ CNTT 2026", upd.data!.CustomerSourceNameActual);
            Assert.Equal("893000000001", upd.data.GLN);
            Assert.True(upd.data.FlagInsurrance);
        }
    }
}
