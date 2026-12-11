using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Wave 6 (12 màn Contract_Contract/*) + 4 mục AUDIT_FIX_QUEUE_MiniContract_W5.md.
/// </summary>
public class Wave6Tests
{
    private static async Task<(
        AppDbContext db,
        ContractService cSvc,
        TempContractService tplSvc,
        CustomerService custSvc,
        ContractTypeService ctSvc,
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
            new TempContractService(db),
            new CustomerService(db),
            new ContractTypeService(db),
            conn);
    }

    [Fact]
    public async Task Wave5_AuditFix_TempContractGuards_And_AntiWipe()
    {
        var (db, cSvc, tplSvc, _, ctSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1. Chặn xóa mẫu đang được dùng trong Contracts
            var usedTpl = await db.TempContracts.FirstAsync(x => x.TContractCode == "MHD-MB-001");
            await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                TContractCode = usedTpl.TContractCode,
                TContracName = usedTpl.TContracName,
                ContractNo = "W6-INUSE-01",
                Title = "HĐ dùng mẫu MHD-MB-001",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties = [new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@vinacore.vn" }]
            });
            var delUsed = await tplSvc.DeleteAsync([usedTpl.Id]);
            Assert.False(delUsed.ok);
            Assert.Contains("Contract_TempContract_SaveX_TContractCodeIsUsed", delUsed.msg);

            // 2a. Chặn ContractType không tồn tại hoặc FlagActive == false
            var badCt = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                ContractType = "NOT_EXIST_999",
                TContracName = "Mẫu loại không tồn tại"
            });
            Assert.False(badCt.ok);
            Assert.Contains("Mst_ContractType_CheckDB", badCt.msg);

            var inactiveCtRes = await ctSvc.CreateAsync(new ContractTypeUpsertInput
            {
                Code = "INACT_W6",
                Name = "Loại tạm dừng",
                FlagActive = false
            });
            Assert.True(inactiveCtRes.ok, inactiveCtRes.msg);
            var badInactiveCt = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                ContractType = "INACT_W6",
                TContracName = "Mẫu dùng loại inactive"
            });
            Assert.False(badInactiveCt.ok);
            Assert.Contains("Mst_ContractType_CheckDB", badInactiveCt.msg);

            // 2b. Kiểm trùng TContracName trong cùng OrgCode
            var dupName = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                OrgCode = usedTpl.OrgCode,
                ContractType = "MB",
                TContracName = usedTpl.TContracName
            });
            Assert.False(dupName.ok);
            Assert.Contains("Contract_TempContract_SaveX_TContracNameExist", dupName.msg);

            // 2c. Validate AccessKey: độ dài 6..50 & không trùng
            var badAkLen = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                ContractType = "MB",
                TContracName = "Mẫu AccessKey ngắn",
                Users = [new() { PartyCode = "PARTY_A", UserNameSign = "A", UserEmail = "a@vinacore.vn", AccessKey = "123" }]
            });
            Assert.False(badAkLen.ok);
            Assert.Contains("InvalidAccessKeyLength", badAkLen.msg);

            var dupAk = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                ContractType = "MB",
                TContracName = "Mẫu trùng AccessKey",
                Users =
                [
                    new() { PartyCode = "PARTY_A", UserNameSign = "A", UserEmail = "a@vinacore.vn", AccessKey = "SAMEKEY1" },
                    new() { PartyCode = "PARTY_B1", UserNameSign = "B", UserEmail = "b@vinacore.vn", AccessKey = "SAMEKEY1" }
                ]
            });
            Assert.False(dupAk.ok);
            Assert.Contains("DuplicateAccessKey", dupAk.msg);

            // 2d. Chống wipe các cột child khi lưu qua MVC form (bỏ null các cột ẩn)
            var created = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                TContractCode = "MHD-ANTIWIPE-W6",
                ContractType = "MB",
                TContracName = "Mẫu AntiWipe Child",
                Parties = [new() { PartyCode = "PARTY_A", CustomerCode = "HTC-01", CustomerAddress = "Hà Nội", BankAccountNo = "19001122", CustomerName = "HTC" }],
                Users = [new() { PartyCode = "PARTY_A", UserCodeSign = "U01", UserNameSign = "Nguyễn A", UserEmail = "a@vinacore.vn", AccessKey = "SECRET123" }],
                Elements = [new() { ElementId = "EL-KEEP-01", ElementType = "DIGITAL", SignByCode = "PARTY_A", ElementWidth = 220, ElementHeight = 80, ElementDes = "Mô tả giữ nguyên" }],
                Files = [new() { ContractFileName = "Ref.pdf", RefDocType = "ANNEX_REF" }]
            });
            Assert.True(created.ok, created.msg);

            var mvcUpdate = await tplSvc.SaveAsync(created.data!.Id, new TempContractUpsertInput
            {
                ContractType = "MB",
                TContracName = "Mẫu AntiWipe Child",
                Parties = [new() { PartyCode = "PARTY_A", CustomerName = "HTC Updated" }],
                Users = [new() { PartyCode = "PARTY_A", UserNameSign = "Nguyễn A", UserEmail = "a@vinacore.vn" }],
                Elements = [new() { ElementType = "DIGITAL", SignByCode = "PARTY_A", ElementWidth = 0, ElementHeight = 0 }],
                Files = [new() { ContractFileName = "Ref.pdf" }]
            });
            Assert.True(mvcUpdate.ok, mvcUpdate.msg);
            var after = mvcUpdate.data!;
            Assert.Equal("HTC-01", after.Parties[0].CustomerCode);
            Assert.Equal("Hà Nội", after.Parties[0].CustomerAddress);
            Assert.Equal("19001122", after.Parties[0].BankAccountNo);
            Assert.Equal("U01", after.Users[0].UserCodeSign);
            Assert.Equal("SECRET123", after.Users[0].AccessKey);
            Assert.Equal("EL-KEEP-01", after.Elements[0].ElementId);
            Assert.Equal(220m, after.Elements[0].ElementWidth);
            Assert.Equal("Mô tả giữ nguyên", after.Elements[0].ElementDes);
            Assert.Equal("ANNEX_REF", after.Files[0].RefDocType);

            // 3. Polish UpdateInfoDetailAsync anti-wipe ContractCodeOS & FlagIsOS
            var osContract = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractCodeOS = "OS-KEEP-777",
                FlagIsOS = true,
                ContractNo = "W6-OS-ANTIWIPE",
                Title = "HĐ OS Test",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties = [new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a@vinacore.vn" }]
            });
            Assert.True(osContract.ok, osContract.msg);
            var updInfo = await cSvc.UpdateInfoDetailAsync(osContract.data!.Id, new ContractInfoUpdateInput
            {
                ContractNo = "W6-OS-ANTIWIPE",
                Title = "HĐ OS Test Updated",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                ContractCodeOS = null,
                FlagIsOS = null
            });
            Assert.True(updInfo.ok, updInfo.msg);
            var reloadedOs = await cSvc.GetAsync(osContract.data.Id);
            Assert.Equal("OS-KEEP-777", reloadedOs!.ContractCodeOS);
            Assert.True(reloadedOs.FlagIsOS);
        }
    }

    [Fact]
    public async Task Wave6_CustomerPopup_QuickSearch_And_PdfElements()
    {
        var (db, cSvc, _, custSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // PopupSearch & QuickSearch
            var pop = await custSvc.PopupSearchAsync(new CustomerPopupSearchFilter { Keyword = "Minh", Page = 0, PageSize = 10 });
            Assert.True(pop.TotalCount >= 1);
            var quick = await custSvc.QuickSearchAsync(null, "Minh", null, null);
            Assert.True(quick.Count >= 1);

            // ParamContractElements seed
            var paramsList = await cSvc.GetParamContractElementsAsync();
            Assert.Contains(paramsList, x => x.ParamContractCode == "INPUT");

            // SaveContractElementsAsync (replaceAll=false giữ phần tử cũ + thêm mới)
            var draft = await db.Contracts.FirstAsync(x => x.Status == ContractStatus.Draft);
            var saveEls = await cSvc.SaveContractElementsAsync(draft.Id,
            [
                new()
                {
                    ElementId = "W6-EL-TEXT-1",
                    ElementType = "TEXT",
                    ParamContractCode = "INPUT",
                    ElementCode = "TEN_DU_AN",
                    ElementName = "Tên dự án",
                    ElementTypeValue = "Triển khai ERP 2026",
                    PageIdx = 2,
                    ElementX = 120,
                    ElementY = 300,
                    PageWidth = 595,
                    PageHeight = 842,
                    FontSize1 = "12",
                    FontSize2 = "11"
                }
            ], replaceAll: false);
            Assert.True(saveEls.ok, saveEls.msg);
            Assert.Contains(saveEls.elements, e => e.ElementId == "W6-EL-TEXT-1" && e.ParamContractCode == "INPUT" && e.FontSize1 == "12");

            // Guard không cho sửa ô ký trên HĐ đã Completed
            var completed = await db.Contracts.FirstAsync(x => x.Status == ContractStatus.Completed);
            var badStatus = await cSvc.SaveContractElementsAsync(completed.Id, [new() { ElementType = "DIGITAL" }]);
            Assert.False(badStatus.ok);
            Assert.Contains("ErrVinaContract.Contract_Contract_CheckDB_CheckDB_ContractStatusNotMatched", badStatus.msg);
        }
    }

    [Fact]
    public async Task Wave6_ESign_SendHist_MultiAndRemote_And_SeqNo()
    {
        var (db, cSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Tạo 2 HĐ nháp để test ESign, SendHist, ESign_Multi, ESign_MultiRemote
            var type = await db.ContractTypes.FirstAsync();
            var c1 = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "W6-ESIGN-01",
                Title = "HĐ ESign 1",
                TypeId = type.Id,
                ChannelTypeContract = "EMAIL,SMS",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a1@vinacore.vn", Phone = "0901000111" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác 1", Email = "b1@corp.vn", Phone = "0902000222" }
                ],
                Elements = [new() { PartyCode = "PARTY_A", ElementType = "DIGITAL", PageIdx = 1 }]
            });
            var c2 = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractNo = "W6-ESIGN-02",
                Title = "HĐ ESign Remote 2",
                TypeId = type.Id,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties =
                [
                    new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, Name = "HTC", Email = "a2@vinacore.vn" },
                    new() { PartyCode = "PARTY_B1", Role = PartyRole.PartyB, Name = "Đối tác 2", Email = "b2@corp.vn" }
                ]
            });
            Assert.True(c1.ok && c2.ok);

            // Sai phiên bản file -> trả mã lỗi V10
            var wrongVer = await cSvc.ApprovedAndSignAsync(c1.data!.Id, new ESignRequestInput
            {
                ActionMode = "approve_send",
                ExpectedFileVersion = "9.9"
            });
            Assert.False(wrongVer.ok);
            Assert.Equal("ErrVinaContract.Contract_Contract_PartySignX_Invalid_ContractFileVersion", wrongVer.errorCode);

            // ESign thành công + lưu metadata trình duyệt/HĐH
            var esignOk = await cSvc.ApprovedAndSignAsync(c1.data.Id, new ESignRequestInput
            {
                ActionMode = "approve_send",
                SignType = "USBTOKEN",
                ElementType = "DIGITAL",
                SerialNumberCA = "CA-W6-8888",
                InfoToken = "CN=HTC W6",
                ElementOpSys = "Windows",
                ElementBrowser = "Edge/130",
                SignFrom = "Web QContract",
                ElementIP = "127.0.0.1"
            });
            Assert.True(esignOk.ok, esignOk.msg);
            Assert.Equal("CA-W6-8888", esignOk.data!.Signatures.Last().SerialNumberCA);
            Assert.Equal("Edge/130", esignOk.data.Elements.First().ElementBrowser);

            // SendHistPopup canSend=true hiển thị các kênh đã gửi & thiếu
            var histTuple = await cSvc.GetSendHistPopupAsync(c1.data.Id, "CONTRACT", canSend: true);
            Assert.NotNull(histTuple.contract);
            Assert.True(histTuple.items.Count >= 2);

            // ESign_MultiRemote cho c2
            var remoteBatch = await cSvc.ApprovedSignAndSendMessageBatchAsync(new ESignMultiInput
            {
                ContractIds = [c2.data!.Id],
                SupplierCode = "VNPT-SMARTCA",
                RemoteSignAgreementUUID = "agr-w6-001",
                AuthenCode = "EXPLICIT/PIN",
                SendAfterSign = true
            }, isRemote: true);
            Assert.True(remoteBatch.IsRemote);
            Assert.True(remoteBatch.SuccessContract == 1, $"Failed: {string.Join("; ", remoteBatch.Items.Select(x => $"{x.ContractId}:{x.Ok}:{x.Message}"))}");
            Assert.Equal(0, remoteBatch.FailedContract);

            // Seq_ContractNo_Gen + ValidateCreateMultiBatch + ChangeContractType
            var seqNos = await cSvc.GenerateContractNosAsync(new SeqContractNoGenInput
            {
                TypefixCode = "PREFIX",
                TypefixInput = "W6-SEQ-",
                SeqNumberLength = 4,
                NumberStart = 1,
                Count = 3
            });
            Assert.True(seqNos.Ok);
            Assert.Equal(["W6-SEQ-0001", "W6-SEQ-0002", "W6-SEQ-0003"], seqNos.ListContractNo);

            var badMulti = await cSvc.ValidateCreateMultiBatchAsync(new CreateMultiInput
            {
                ContractName = "Test",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Rows =
                [
                    new() { ContractNo = "W6-ESIGN-01", CustomerName = "A", TaxCode = "0101", Email = "dup@a.vn", AccessKey = "123" },
                    new() { CustomerName = "B", TaxCode = "0101", Email = "dup@a.vn" }
                ]
            });
            Assert.False(badMulti.Ok);
            Assert.True(badMulti.Errors.Count >= 3);

            var defaults = await cSvc.ChangeContractTypeDefaultsAsync(type.Id, null);
            Assert.NotNull(defaults);
            Assert.Contains("EMAIL", defaults!.LstContractChannelStr);
        }
    }
}
