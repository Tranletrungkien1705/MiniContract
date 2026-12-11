using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests cho Wave 3 (Mst_Product/Index, Contract_Contract/Index, Mst_Organization/Index &amp; Update,
/// Mst_Customer/Index, Sys_User/Index) + vá partial PUT &amp; bẫy #28 SQLite migration.
/// </summary>
public class Wave3Tests
{
    private static async Task<(
        AppDbContext db,
        ContractService cSvc,
        ProductService pSvc,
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
        return (
            db,
            new ContractService(db, new SignatureService(), new OtpService()),
            new ProductService(db),
            new OrgBranchService(db),
            new CustomerService(db),
            new UserService(db),
            conn);
    }

    [Fact]
    public async Task Wave3_ContractSearch_Filters_PartialPatch_AndBulkActions()
    {
        var (db, cSvc, _, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Search LIKE theo SignBy & NeedToSign
            var needSign = await cSvc.SearchContractsAsync(new ContractSearchFilter
            {
                NeedToSign = true,
                SignBy = "Phương Nam"
            });
            Assert.Single(needSign);

            // Partial PatchInfoDetail KHÔNG wipe Value/Note/FlagCheckOrderSign
            var draft = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Draft);
            await cSvc.UpdateInfoDetailAsync(draft.Id, new ContractInfoUpdateInput
            {
                ContractNo = "W3-PATCH-01",
                Title = "HĐ gốc giữ giá trị",
                Value = 88_000_000m,
                Note = "Ghi chú không được mất",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                FlagCheckOrderSign = true
            });

            var (patchOk, patchMsg) = await cSvc.PatchInfoDetailAsync(draft.Id, new ContractInfoPatchInput
            {
                Title = "HĐ đã sửa mỗi tiêu đề"
            });
            Assert.True(patchOk, patchMsg);

            var reloaded = await cSvc.GetAsync(draft.Id);
            Assert.Equal("HĐ đã sửa mỗi tiêu đề", reloaded!.Title);
            Assert.Equal(88_000_000m, reloaded.Value);
            Assert.Equal("Ghi chú không được mất", reloaded.Note);
            Assert.True(reloaded.FlagCheckOrderSign);

            // Bulk delete: không xóa được HĐ Completed, chỉ xóa Draft
            var completed = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Completed);
            var (delBad, _, _) = await cSvc.DeleteMultiDraftsAsync([completed.Id]);
            Assert.False(delBad);

            var (delOk, _, delCnt) = await cSvc.DeleteMultiDraftsAsync([draft.Id, completed.Id]);
            Assert.True(delOk);
            Assert.Equal(1, delCnt);
        }
    }

    [Fact]
    public async Task Wave3_Product_PartialPatch_And_ExactAttributeFilter()
    {
        var (db, _, pSvc, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Tạo 2 thuộc tính có dấu "_" để kiểm tra không dính wildcard LIKE
            await pSvc.CreateAttributeAsync("ATT_A");
            await pSvc.CreateAttributeAsync("ATTXA");
            var grp = await db.ProductGroups.FirstAsync(g => g.ProductGrpCode == "GRP-TB");

            var cr = await pSvc.CreateAsync(new ProductUpsertInput
            {
                ProductType = "PRODUCT",
                ProductCodeUser = "SP-W3-PATCH",
                ProductName = "Sản phẩm Patch Wave 3",
                ProductGrpCode = grp.ProductGrpCode,
                UPBuy = 100_000m,
                UPSell = 150_000m,
                ProductStd = "ISO-9001",
                CustomField1 = "GIU-NGUYEN",
                Remark = "Remark gốc",
                Attributes = [new ProductAttributeInput { AttributeCode = "ATTXA", AttributeValue = "ValX" }]
            });
            Assert.True(cr.Ok, cr.Message);

            // Filter theo ATT_A KHÔNG được match ATTXA
            var wrongAttr = await pSvc.SearchAsync(new ProductSearchFilter
            {
                AttributeFilters = new() { ["ATT_A"] = "ValX" }
            });
            Assert.Empty(wrongAttr.Items);

            // Partial patch chỉ đổi UPSell → UPBuy, ProductStd, CustomField1, Remark giữ nguyên
            var patch = await pSvc.PatchAsync(cr.ProductId!.Value, new ProductPatchInput
            {
                UPSell = 220_000m
            });
            Assert.True(patch.Ok, patch.Message);
            var detail = await pSvc.GetDetailAsync(cr.ProductId.Value);
            Assert.Equal(220_000m, detail!.Product.UPSell);
            Assert.Equal(100_000m, detail.Product.UPBuy);
            Assert.Equal("ISO-9001", detail.Product.ProductStd);
            Assert.Equal("GIU-NGUYEN", detail.Product.CustomField1);
            Assert.Equal("Remark gốc", detail.Product.Remark);
        }
    }

    [Fact]
    public async Task Wave3_OrgBranch_And_SignConfig_GuardsAndRoundTrip()
    {
        var (_, _, _, orgSvc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: MST sai định dạng
            var badMst = await orgSvc.CreateAsync(new OrgBranchUpsertInput
            {
                OrgCode = "CN-ERR",
                MST = "ABC-123",
                NNTFullName = "Chi nhánh lỗi",
                NNTAddress = "Hà Nội",
                PresentBy = "A",
                ContactName = "B",
                ContactEmail = "b@corp.vn"
            });
            Assert.False(badMst.ok);

            // Case âm: trùng MST seed ("0100112233")
            var dupMst = await orgSvc.CreateAsync(new OrgBranchUpsertInput
            {
                OrgCode = "CN-DUP",
                MST = "0100112233",
                NNTFullName = "Trùng MST",
                NNTAddress = "Hà Nội",
                PresentBy = "A",
                ContactName = "B",
                ContactEmail = "b@corp.vn"
            });
            Assert.False(dupMst.ok);

            // Case dương: tạo mới chi nhánh + partial update giữ nguyên địa chỉ & ContactName
            var created = await orgSvc.CreateAsync(new OrgBranchUpsertInput
            {
                OrgCode = "CN-DN-01",
                MST = "0400556677",
                NNTFullName = "Chi nhánh Đà Nẵng",
                NNTAddress = "12 Nguyễn Văn Linh, Đà Nẵng",
                PresentBy = "Lê Minh",
                ContactName = "Trần An",
                ContactEmail = "danang@corp.vn",
                SignType = "REMOTE"
            });
            Assert.True(created.ok, created.msg);
            var id = created.data!.Id;

            var upd = await orgSvc.UpdateAsync(id, new OrgBranchUpsertInput { NNTShortName = "HTC DN" });
            Assert.True(upd.ok, upd.msg);
            Assert.Equal("12 Nguyễn Văn Linh, Đà Nẵng", upd.data!.NNTAddress);
            Assert.Equal("HTC DN", upd.data.NNTShortName);

            // Guard CKS: CAEffDTimeUTCStart > CAEffDTimeUTCEnd
            var badDate = await orgSvc.SaveSignConfigAsync(id, new OrgSignConfigInput
            {
                SignType = "USBTOKEN",
                CANumber = "SN-01",
                CAEffDTimeUTCStart = new DateTime(2027, 1, 1),
                CAEffDTimeUTCEnd = new DateTime(2026, 1, 1)
            });
            Assert.False(badDate.ok);

            // Guard CKS: SERVER thiếu FilePath/Password
            var badServer = await orgSvc.SaveSignConfigAsync(id, new OrgSignConfigInput { SignType = "SERVER" });
            Assert.False(badServer.ok);

            // Guard CKS: REMOTE thiếu Supplier/UUID
            var badRemote = await orgSvc.SaveSignConfigAsync(id, new OrgSignConfigInput { SignType = "REMOTE" });
            Assert.False(badRemote.ok);

            // Case dương: EGetCert + lưu CKS REMOTE + xóa
            var cert = orgSvc.InspectCert("0400556677", "USBTOKEN", null);
            Assert.True(cert.Ok);
            Assert.NotNull(cert.CANumber);

            var okCfg = await orgSvc.SaveSignConfigAsync(id, new OrgSignConfigInput
            {
                SignType = "REMOTE",
                SupplierCode = "VNPT-SMARTCA",
                RemoteSignAgreementUUID = "uuid-dn-01",
                AuthenCode = "EXPLICIT/PIN"
            });
            Assert.True(okCfg.ok, okCfg.msg);
            Assert.True((await orgSvc.DeleteSignConfigAsync(id, okCfg.data!.Id)).ok);
        }
    }

    [Fact]
    public async Task Wave3_Customer_CrudSearchImport_And_PartialUpdate()
    {
        var (_, _, _, _, custSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: trùng CustomerCode seed & email sai
            Assert.False((await custSvc.CreateAsync(new CustomerUpsertInput
            {
                CustomerCode = "kh-minhanh",
                CustomerName = "Trùng mã"
            })).ok);

            Assert.False((await custSvc.CreateAsync(new CustomerUpsertInput
            {
                CustomerCode = "KH-BAD-EMAIL",
                CustomerName = "Email sai",
                ContactEmail = "not-an-email"
            })).ok);

            // Case dương: tạo mới + partial update + search LIKE
            var cr = await custSvc.CreateAsync(new CustomerUpsertInput
            {
                CustomerCode = "KH-W3-01",
                CustomerName = "Công ty TNHH Kiểm thử Wave 3",
                CustomerType = "DN",
                CustomerGrpCode = "KH-DN",
                CustomerSourceCode = "WEB",
                CustomerMobilePhone = "0988776655",
                ContactEmail = "w3@cust.vn",
                MST = "0108889999",
                RepresentName = "Nguyễn Văn K",
                BankAccountNo = "123456789",
                FlagDealer = true
            });
            Assert.True(cr.ok, cr.msg);

            var upd = await custSvc.UpdateAsync(cr.data!.Id, new CustomerUpsertInput { CustomerName = "Công ty Wave 3 Đã Sửa" });
            Assert.True(upd.ok, upd.msg);
            Assert.Equal("123456789", upd.data!.BankAccountNo);
            Assert.True(upd.data.FlagDealer);

            var found = await custSvc.SearchAsync(new CustomerSearchFilter { Keyword = "wave 3", FlagDealer = true });
            Assert.Contains(found.Items, x => x.Id == cr.data.Id);

            // Import bulk
            var imp = await custSvc.ImportRowsAsync([
                new CustomerUpsertInput { CustomerCode = "KH-IMP-01", CustomerName = "KH Import 1" },
                new CustomerUpsertInput { CustomerCode = "KH-IMP-01", CustomerName = "KH Import Trùng" }
            ]);
            Assert.True(imp.ok);
            Assert.Equal(1, imp.added);
            Assert.Equal(1, imp.skipped);
        }
    }

    [Fact]
    public async Task Wave3_SysUser_CrudSearchChangePassword_And_PartialUpdate()
    {
        var (_, _, _, _, _, userSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: mật khẩu ngắn < 6 & trùng UserCode seed
            Assert.False((await userSvc.CreateAsync(new SysUserUpsertInput
            {
                UserCode = "u_short",
                UserName = "Ngắn MK",
                Password = "123"
            })).ok);

            Assert.False((await userSvc.CreateAsync(new SysUserUpsertInput
            {
                UserCode = "ADMIN@vinacore.vn",
                UserName = "Trùng admin",
                Password = "Password@123"
            })).ok);

            // Case dương: tạo user + partial update giữ nguyên PasswordHash + đổi mật khẩu
            var cr = await userSvc.CreateAsync(new SysUserUpsertInput
            {
                UserCode = "w3user@vinacore.vn",
                UserName = "Nguyễn Wave Ba",
                Password = "Init@123",
                EMail = "w3user@vinacore.vn",
                PhoneNo = "0912345678",
                UserType = "Manager",
                FlagViewOrgCreate = true,
                FlagViewOtherOrgCreate = false
            });
            Assert.True(cr.ok, cr.msg);
            var origHash = cr.data!.UserPasswordHash;

            var upd = await userSvc.UpdateAsync(cr.data.Id, new SysUserUpsertInput { Position = "Trưởng nhóm" });
            Assert.True(upd.ok, upd.msg);
            Assert.Equal(origHash, upd.data!.UserPasswordHash);
            Assert.False(upd.data.FlagViewOtherOrgCreate);

            // Case âm đổi MK không khớp
            Assert.False((await userSvc.ChangePasswordAsync(cr.data.Id, "NewPass@1", "Other@1")).ok);

            // Case dương đổi MK
            Assert.True((await userSvc.ChangePasswordAsync(cr.data.Id, "NewPass@1", "NewPass@1")).ok);
            var afterPwd = await userSvc.GetAsync(cr.data.Id);
            Assert.NotEqual(origHash, afterPwd!.UserPasswordHash);

            var found = await userSvc.SearchAsync(new UserSearchFilter { Keyword = "wave ba", UserType = "Manager" });
            Assert.Single(found.Items);
        }
    }

    [Fact]
    public async Task Wave3_MigrateSqlite_UpgradesLegacyDb_AndIsIdempotent()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        using (conn)
        {
            // Giả lập DB cũ chỉ có bảng Orgs + Contracts tối thiểu (bẫy #28: EnsureCreated sẽ bỏ qua!)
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

            Assert.True(await db.OrgBranches.AnyAsync());
            Assert.True(await db.OrgSignConfigs.AnyAsync());
            Assert.True(await db.Customers.AnyAsync());
            Assert.True(await db.SysUsers.AnyAsync());

            // Chạy lại lần 2 phải idempotent
            var bCnt = await db.OrgBranches.CountAsync();
            var cCnt = await db.Customers.CountAsync();
            var uCnt = await db.SysUsers.CountAsync();
            await Seeder.SeedAsync(db);
            Assert.Equal(bCnt, await db.OrgBranches.CountAsync());
            Assert.Equal(cCnt, await db.Customers.CountAsync());
            Assert.Equal(uCnt, await db.SysUsers.CountAsync());
        }
    }

    [Fact]
    public async Task Wave3_AuditFix_MoreThanOneActiveSignConfig_And_MissingDtoFields()
    {
        var (db, cSvc, _, orgSvc, _, userSvc, conn) = await NewEnvAsync();
        using (conn)
        {
            var branch = await orgSvc.CreateAsync(new OrgBranchUpsertInput
            {
                OrgCode = "CN-AUDIT",
                MST = "0109988771",
                NNTFullName = "Chi nhánh Audit",
                NNTAddress = "Hà Nội",
                PresentBy = "Trần A",
                ContactName = "Trần A",
                ContactEmail = "audit@vinacore.vn",
                BizFieldCode = "IT_SW",
                BizSizeCode = "MEDIUM"
            });
            Assert.True(branch.ok, branch.msg);
            Assert.Equal("IT_SW", branch.data!.BizFieldCode);
            Assert.Equal("MEDIUM", branch.data.BizSizeCode);

            // Cấu hình REMOTE #1 active → OK
            var r1 = await orgSvc.SaveSignConfigAsync(branch.data.Id, new OrgSignConfigInput
            {
                SignType = "REMOTE",
                SupplierCode = "VNPT-SMARTCA",
                RemoteSignAgreementUUID = "UUID-001",
                CTSPath = "/certs/remote1.cer",
                FlagActive = true
            });
            Assert.True(r1.ok, r1.msg);
            Assert.Equal("/certs/remote1.cer", r1.data!.CTSPath);

            // Case âm: Cấu hình REMOTE #2 cũng FlagActive=true trên cùng chi nhánh → bị chặn Mst_OrgSignConfig_CheckDB_MoreThanOneActive
            var r2Bad = await orgSvc.SaveSignConfigAsync(branch.data.Id, new OrgSignConfigInput
            {
                SignType = "REMOTE",
                SupplierCode = "VIETTEL-MYCA",
                RemoteSignAgreementUUID = "UUID-002",
                FlagActive = true
            });
            Assert.False(r2Bad.ok);
            Assert.Contains("MoreThanOneActive", r2Bad.msg);

            // Case dương: REMOTE #2 với FlagActive=false → OK, SERVER #1 với FlagActive=true → OK
            var r2Inactive = await orgSvc.SaveSignConfigAsync(branch.data.Id, new OrgSignConfigInput
            {
                SignType = "REMOTE",
                SupplierCode = "VIETTEL-MYCA",
                RemoteSignAgreementUUID = "UUID-002",
                FlagActive = false
            });
            Assert.True(r2Inactive.ok, r2Inactive.msg);

            var srv1 = await orgSvc.SaveSignConfigAsync(branch.data.Id, new OrgSignConfigInput
            {
                SignType = "SERVER",
                ServerSignFilePath = "/certs/srv1.pfx",
                ServerSignPassword = "secret",
                FlagActive = true
            });
            Assert.True(srv1.ok, srv1.msg);

            // Case âm: SERVER #2 FlagActive=true → bị chặn
            var srv2Bad = await orgSvc.SaveSignConfigAsync(branch.data.Id, new OrgSignConfigInput
            {
                SignType = "SERVER",
                ServerSignFilePath = "/certs/srv2.pfx",
                ServerSignPassword = "secret",
                FlagActive = true
            });
            Assert.False(srv2Bad.ok);
            Assert.Contains("MoreThanOneActive", srv2Bad.msg);

            // ACId + Avatar trên SysUser
            var u = await userSvc.CreateAsync(new SysUserUpsertInput
            {
                UserCode = "sso@vinacore.vn",
                UserName = "SSO User",
                Password = "Password@1",
                ACId = "SSO-9988",
                Avatar = "https://cdn/av.png"
            });
            Assert.True(u.ok, u.msg);
            Assert.Equal("SSO-9988", u.data!.ACId);
            Assert.Equal("https://cdn/av.png", u.data.Avatar);

            // SearchContractsPagedAsync phân trang đúng
            var page0 = await cSvc.SearchContractsPagedAsync(new ContractSearchFilter { Page = 0, PageSize = 2 });
            Assert.Equal(2, page0.Items.Count);
            Assert.True(page0.TotalCount >= 4);
        }
    }
}
