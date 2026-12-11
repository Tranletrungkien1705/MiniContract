using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Wave 5 (10 màn hình) + Wave 4 Audit Fix Queue (ContractCodeOS, FlagIsOS, anti-wipe partial PUT).
/// </summary>
public class Wave5Tests
{
    private static async Task<(
        AppDbContext db,
        ContractService cSvc,
        TempContractService tplSvc,
        ProductService prdSvc,
        OrgBranchService orgSvc,
        CustomerService custSvc,
        UserService userSvc,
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
            new TempContractService(db),
            new ProductService(db),
            new OrgBranchService(db),
            new CustomerService(db),
            new UserService(db),
            conn);
    }

    [Fact]
    public async Task Wave4_AuditFix_ContractCodeOS_FlagIsOS_And_PartialUpdateAntiWipe()
    {
        var (db, cSvc, _, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var type = await db.ContractTypes.FirstAsync();
            var completed = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Completed && !c.FlagContractAnnex);

            var createRes = await cSvc.CreateFullAsync(new ContractUpsertFullInput
            {
                ContractCodeOS = "OS-2026-9001",
                FlagIsOS = true,
                TContractCode = "MHD-MB-001",
                TContracName = "Mẫu Mua Bán",
                ContractNo = "W5-OS-001",
                Title = "HĐ đồng bộ OS ban đầu",
                TypeId = type.Id,
                FlagContractAnnex = true,
                ContractRefNo = completed.ContractNo,
                EffDateStart = new DateTime(2026, 1, 1),
                EffDateEnd = new DateTime(2026, 12, 31),
                Note = "Ghi chú gốc không được mất",
                Value = 10_000_000m,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties = [new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, CustomerName = "HTC", Name = "A", Email = "a@vinacore.vn" }]
            });
            Assert.True(createRes.ok, createRes.msg);
            var id = createRes.data!.Id;
            Assert.Equal("OS-2026-9001", createRes.data.ContractCodeOS);
            Assert.True(createRes.data.FlagIsOS);

            // Partial PUT qua UpdateFullAsync: bỏ null các trường nullable -> KHÔNG bị wipe
            var updRes = await cSvc.UpdateFullAsync(id, new ContractUpsertFullInput
            {
                Title = "HĐ đồng bộ OS (đã sửa tiêu đề)",
                TypeId = type.Id,
                FlagContractAnnex = true,
                ContractRefNo = null,
                TContractCode = null,
                TContracName = null,
                EffDateStart = null,
                EffDateEnd = null,
                Note = null,
                ContractCodeOS = null,
                FlagIsOS = null,
                Value = 12_000_000m,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Parties = [new() { PartyCode = "PARTY_A", Role = PartyRole.PartyA, FlagOrgCreate = true, CustomerName = "HTC", Name = "A", Email = "a@vinacore.vn" }]
            });
            Assert.True(updRes.ok, updRes.msg);
            var afterUpd = await cSvc.GetAsync(id);
            Assert.NotNull(afterUpd);
            Assert.Equal("OS-2026-9001", afterUpd!.ContractCodeOS);
            Assert.True(afterUpd.FlagIsOS);
            Assert.Equal("MHD-MB-001", afterUpd.TContractCode);
            Assert.Equal("Mẫu Mua Bán", afterUpd.TContracName);
            Assert.Equal(completed.ContractNo, afterUpd.ContractRefNo);
            Assert.Equal(new DateTime(2026, 1, 1), afterUpd.EffDateStart);
            Assert.Equal(new DateTime(2026, 12, 31), afterUpd.EffDateEnd);
            Assert.Equal("Ghi chú gốc không được mất", afterUpd.Note);

            // PatchInfoDetailAsync cập nhật ContractCodeOS & FlagIsOS
            var patchRes = await cSvc.PatchInfoDetailAsync(id, new ContractInfoPatchInput
            {
                ContractCodeOS = "OS-2026-9999",
                FlagIsOS = false
            });
            Assert.True(patchRes.ok, patchRes.msg);
            var afterPatch = await cSvc.GetAsync(id);
            Assert.Equal("OS-2026-9999", afterPatch!.ContractCodeOS);
            Assert.False(afterPatch.FlagIsOS);
        }
    }

    [Fact]
    public async Task Wave5_1_TempContract_Crud_Guards_Copy_And_UseForContract()
    {
        var (db, cSvc, tplSvc, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: thiếu tên mẫu
            var badName = await tplSvc.SaveAsync(null, new TempContractUpsertInput { ContractType = "MB", TContracName = "" });
            Assert.False(badName.ok);

            // Case âm: trùng mã mẫu không phân biệt hoa/thường
            var dupCode = await tplSvc.SaveAsync(null, new TempContractUpsertInput { TContractCode = "mhd-mb-001", ContractType = "MB", TContracName = "Trùng mã" });
            Assert.False(dupCode.ok);

            // Case âm: ElementType không hợp lệ
            var badEl = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                ContractType = "MB",
                TContracName = "Mẫu lỗi element",
                Elements = [new() { ElementType = "INVALID_TYPE" }]
            });
            Assert.False(badEl.ok);

            // Case dương: tạo mẫu mới kèm Parties, Users, Elements, Files
            var created = await tplSvc.SaveAsync(null, new TempContractUpsertInput
            {
                TContractCode = "MHD-W5-01",
                ContractType = "MB",
                TContracName = "Mẫu Hợp đồng Wave 5",
                ContractName = "HĐ tạo từ mẫu Wave 5",
                TContractBody = "Nội dung mẫu Wave 5",
                FlagCheckOrderSign = true,
                FlagSysGenAccessKey = true,
                Parties =
                [
                    new() { PartyCode = "PARTY_A", CustomerName = "HTC", MST = "0100112233", CustomerEmail = "htc@corp.vn", RepresentName = "Nguyễn A" },
                    new() { PartyCode = "PARTY_B1", CustomerName = "Đối tác B", MST = "0300998877", CustomerEmail = "b@partner.vn", RepresentName = "Trần B" }
                ],
                Users =
                [
                    new() { PartyCode = "PARTY_A", Idx = 1, UserNameSign = "Nguyễn A", UserEmail = "htc@corp.vn" },
                    new() { PartyCode = "PARTY_B1", Idx = 2, UserNameSign = "Trần B", UserEmail = "b@partner.vn" }
                ],
                Elements = [new() { ElementType = "DIGITAL", SignByCode = "PARTY_A", ElementCode = "SIGN_A", ElementName = "Chữ ký A", PageIdx = 1, ElementX = 60, ElementY = 640 }],
                Files = [new() { ContractFileName = "PhuLucMau.pdf", FlagPublic = true }]
            });
            Assert.True(created.ok, created.msg);
            var id = created.data!.Id;

            // Search exact ContractType + EF.Functions.Like name
            var search = await tplSvc.SearchAsync(new TempContractSearchFilter { ContractName = "wave 5", ContractType = "MB" });
            Assert.Single(search.Items);

            // CopyAsync
            var copied = await tplSvc.CopyAsync(id, "test");
            Assert.True(copied.ok, copied.msg);
            Assert.NotEqual(created.data.TContractCode, copied.data!.TContractCode);

            // UseForContractAsync tạo HĐ nháp thật
            var useRes = await tplSvc.UseForContractAsync(id, "test");
            Assert.True(useRes.ok, useRes.msg);
            var realContract = await cSvc.GetAsync(useRes.contract!.Id);
            Assert.NotNull(realContract);
            Assert.Equal("MHD-W5-01", realContract!.TContractCode);
            Assert.Equal(2, realContract.Parties.Count);
            Assert.Single(realContract.Elements);
            Assert.Single(realContract.Files);

            // Case âm: dùng mẫu đã tạm dừng
            await tplSvc.SetActiveAsync([id], false);
            var useDisabled = await tplSvc.UseForContractAsync(id, "test");
            Assert.False(useDisabled.ok);
        }
    }

    [Fact]
    public async Task Wave5_2_CustomerUpdate_OrgCreateDetail_UserCrud_And_ProductBom()
    {
        var (db, _, _, prdSvc, orgSvc, custSvc, userSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            // 1) Mst_Customer/Update
            var cust = await db.Customers.FirstAsync();
            var custUpd = await custSvc.UpdateAsync(cust.Id, new CustomerUpsertInput
            {
                CustomerCode = cust.CustomerCode,
                CustomerName = "Khách hàng đã cập nhật Wave 5",
                GLN = "893555666777",
                FlagShipper = true,
                FlagBank = true,
                ListOfCustDynamicFieldValue = "{\"HAN_MUC\":\"500000000\"}"
            });
            Assert.True(custUpd.ok, custUpd.msg);
            Assert.Equal("893555666777", custUpd.data!.GLN);
            Assert.True(custUpd.data.FlagShipper);
            Assert.True(custUpd.data.FlagBank);

            // 2) Mst_Organization/Create & Detail
            var orgCreate = await orgSvc.CreateAsync(new OrgBranchUpsertInput
            {
                MST = "0400889900",
                NNTFullName = "Chi nhánh Đà Nẵng Wave 5",
                NNTAddress = "12 Nguyễn Văn Linh, Đà Nẵng",
                PresentBy = "Lê Văn C",
                ContactName = "Trần D",
                ContactEmail = "dn@vinacore.vn",
                BizFieldCode = "IT",
                BizSizeCode = "MEDIUM",
                SignType = "REMOTE"
            });
            Assert.True(orgCreate.ok, orgCreate.msg);
            var scRes = await orgSvc.SaveSignConfigAsync(orgCreate.data!.Id, new OrgSignConfigInput
            {
                SignType = "REMOTE",
                SupplierCode = "VNPT-SMARTCA",
                RemoteSignAgreementUUID = "agr-dn-001",
                FlagActive = true
            });
            Assert.True(scRes.ok, scRes.msg);
            var orgDetail = await orgSvc.GetAsync(orgCreate.data.Id);
            Assert.Single(orgDetail!.SignConfigs);

            // 3) Sys_User/Create, Update, Detail
            var userCreate = await userSvc.CreateAsync(new SysUserUpsertInput
            {
                UserCode = "wave5user@vinacore.vn",
                UserName = "Người dùng Wave 5",
                Password = "Password@123",
                EMail = "wave5user@vinacore.vn",
                MST = "0400889900",
                UserType = "Manager",
                ACId = "SSO-W5-01"
            });
            Assert.True(userCreate.ok, userCreate.msg);
            var oldHash = userCreate.data!.UserPasswordHash;

            // Update không truyền Password -> giữ nguyên hash cũ
            var userUpd = await userSvc.UpdateAsync(userCreate.data.Id, new SysUserUpsertInput
            {
                UserName = "Người dùng Wave 5 (Updated)",
                Position = "Phó phòng",
                FlagSysAdmin = true
            });
            Assert.True(userUpd.ok, userUpd.msg);
            Assert.Equal(oldHash, userUpd.data!.UserPasswordHash);
            Assert.Equal("Phó phòng", userUpd.data.Position);
            Assert.True(userUpd.data.FlagSysAdmin);

            // 4) Mst_Product/ProductIngredient (Prd_BOM)
            var combo = await db.Products.FirstAsync(p => p.ProductType == "COMBO");
            var token = await db.Products.FirstAsync(p => p.ProductCode == "PRD-2026-0001");
            var svcPrd = await db.Products.FirstAsync(p => p.ProductCode == "PRD-2026-0002");

            // Case âm: tự tham chiếu chính nó
            var selfBom = await prdSvc.SaveBomAsync(combo.Id, [new() { ComponentProductId = combo.Id, Qty = 1 }]);
            Assert.False(selfBom.ok);

            // Case âm: số lượng <= 0
            var zeroQty = await prdSvc.SaveBomAsync(combo.Id, [new() { ComponentProductId = token.Id, Qty = 0 }]);
            Assert.False(zeroQty.ok);

            // Case âm: trùng lặp thành phần
            var dupComp = await prdSvc.SaveBomAsync(combo.Id,
            [
                new() { ComponentProductId = token.Id, Qty = 1 },
                new() { ComponentProductId = token.Id, Qty = 2 }
            ]);
            Assert.False(dupComp.ok);

            // Case dương: lưu BOM 2 thành phần & tính đúng tổng tiền
            var okBom = await prdSvc.SaveBomAsync(combo.Id,
            [
                new() { ComponentProductId = token.Id, Qty = 2 },
                new() { ComponentProductId = svcPrd.Id, Qty = 1 }
            ]);
            Assert.True(okBom.ok, okBom.msg);
            Assert.Equal(2, okBom.data!.Items.Count);
            Assert.Equal(2 * token.UPBuy + 1 * svcPrd.UPBuy, okBom.data.TotalBuyAmount);
            Assert.Equal(2 * token.UPSell + 1 * svcPrd.UPSell, okBom.data.TotalSellAmount);
        }
    }
}
