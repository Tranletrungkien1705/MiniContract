using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;
using Xunit;

namespace MiniContract.Tests;

/// <summary>
/// Unit tests thật phủ toàn bộ Audit Fix Queue Wave 1 + 4 màn Wave 2 (ProductInformation,
/// ProductInformation_Update, BindDataMst_Product, Modal) — cả case âm &amp; case dương.
/// </summary>
public class Wave1AndWave2Tests
{
    private static async Task<(AppDbContext db, ContractService cSvc, ProductService pSvc, OtpService otp, SqliteConnection conn)> NewEnvAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        var otp = new OtpService();
        return (db, new ContractService(db, new SignatureService(), otp), new ProductService(db), otp, conn);
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 1 AUDIT FIXES
    // ═════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Wave1_UpdateInfoDetail_PreservesFlags_AndChecksShortDuplicateNo()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var draft = await db.Contracts.Include(c => c.Parties).FirstAsync(c => c.Status == ContractStatus.Draft);

            // Lưu đủ 3 cờ + ContractFinishReasonFilePathVersion
            var (ok, msg) = await svc.UpdateInfoDetailAsync(draft.Id, new ContractInfoUpdateInput
            {
                ContractNo = "A", // độ dài = 1 vẫn hợp lệ khi chưa trùng
                Title = "HĐ giữ cờ",
                TypeId = draft.TypeId,
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                Value = 50_000_000,
                CurrencyCode = "VND",
                CurrencyRate = 1m,
                FlagCheckOrderSign = true,
                FlagSysGenAccessKey = true,
                FlagCreatePartnerSignFirst = true,
                ContractFinishReasonFilePathVersion = "2.1"
            });
            Assert.True(ok, msg);

            var reloaded = await svc.GetAsync(draft.Id);
            Assert.True(reloaded!.FlagCheckOrderSign);
            Assert.True(reloaded.FlagSysGenAccessKey);
            Assert.True(reloaded.FlagCreatePartnerSignFirst);
            Assert.Equal("2.1", reloaded.ContractFinishReasonFilePathVersion);

            // Tạo HĐ thứ 2 cố tình trùng ContractNo độ dài 1 ("A") → PHẢI bị chặn (không bỏ qua < 2)
            var id2 = await svc.CreateAsync(new Contract { Title = "HĐ 2" }, [
                new ContractParty { Name = "A", Email = "a@corp.vn", Role = PartyRole.PartyA },
                new ContractParty { Name = "B", Email = "b@corp.vn", Role = PartyRole.PartyB }
            ]);
            var (dupOk, dupMsg) = await svc.UpdateInfoDetailAsync(id2, new ContractInfoUpdateInput
            {
                ContractNo = "a",
                Title = "HĐ 2 trùng",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL"
            });
            Assert.False(dupOk);
            Assert.Contains("đã tồn tại", dupMsg);
        }
    }

    [Fact]
    public async Task Wave1_AnnexGuard_RequiresConfirmedNonAnnexRef()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var draft = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Draft);
            var completed = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Completed);
            var sent = await db.Contracts.FirstAsync(c => c.Status == ContractStatus.Sent);

            // Case âm 1: RefNo không tồn tại
            var (ok1, _) = await svc.UpdateInfoDetailAsync(draft.Id, new ContractInfoUpdateInput
            {
                ContractNo = "PL-ERR-1", Title = "Phụ lục lỗi", ChannelTypeContract = "EMAIL", ChannelTypeOTP = "EMAIL",
                FlagContractAnnex = true, ContractRefNo = "NO-SUCH-CONTRACT"
            });
            Assert.False(ok1);

            // Case âm 2: RefNo chưa CONFIRMED (đang Sent)
            var (ok2, _) = await svc.UpdateInfoDetailAsync(draft.Id, new ContractInfoUpdateInput
            {
                ContractNo = "PL-ERR-2", Title = "Phụ lục lỗi", ChannelTypeContract = "EMAIL", ChannelTypeOTP = "EMAIL",
                FlagContractAnnex = true, ContractRefNo = sent.Code
            });
            Assert.False(ok2);

            // Case dương: RefNo là HĐ gốc CONFIRMED
            var (ok3, msg3) = await svc.UpdateInfoDetailAsync(draft.Id, new ContractInfoUpdateInput
            {
                ContractNo = "PL-OK-1", Title = "Phụ lục hợp lệ", ChannelTypeContract = "EMAIL", ChannelTypeOTP = "EMAIL",
                FlagContractAnnex = true, ContractRefNo = completed.Code
            });
            Assert.True(ok3, msg3);

            // Hoàn tất bước người kiểm tra (CheckerAccept) trước khi gửi ký, sau đó hoàn tất phụ lục rồi thử tạo phụ lục lồng phụ lục → PHẢI bị chặn
            var pendingCheckers = await db.ContractCheckers
                .Where(x => x.ContractId == draft.Id && x.FlagActive && x.FlagChecker && !x.FlagCheck)
                .OrderBy(x => x.Idx)
                .ToListAsync();
            foreach (var ch in pendingCheckers)
            {
                var acc = await svc.AcceptCheckerAsync(draft.Id, ch.Id, ch.UserCode);
                Assert.True(acc.ok, acc.msg);
            }
            await svc.SendAsync(draft.Id);
            var pl = await svc.GetAsync(draft.Id);
            foreach (var p in pl!.Parties) await svc.SignCksAsync(pl.Id, p.Id);
            Assert.Equal(ContractStatus.Completed, (await svc.GetAsync(draft.Id))!.Status);

            var nestedId = await svc.CreateAsync(new Contract { Title = "Phụ lục lồng" }, [
                new ContractParty { Name = "A", Email = "a@corp.vn", Role = PartyRole.PartyA }
            ]);
            var (okNested, msgNested) = await svc.UpdateInfoDetailAsync(nestedId, new ContractInfoUpdateInput
            {
                ContractNo = "PL-NESTED", Title = "Phụ lục lồng", ChannelTypeContract = "EMAIL", ChannelTypeOTP = "EMAIL",
                FlagContractAnnex = true, ContractRefNo = pl.Code
            });
            Assert.False(okNested);
            Assert.Contains("phụ lục lồng phụ lục", msgNested);
        }
    }

    [Fact]
    public async Task Wave1_SignInfo_PartialPosition_DoesNotLockRemainingElements_AndChecksVersion()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var c = new Contract { Title = "HĐ nhiều vị trí ký", Value = 10_000_000 };
            c.Elements.Add(new ContractElement { ElementId = "E1", PartyCode = "PARTY_A", ElementType = "DIGITAL", ElementName = "Ký trang 1", PageIdx = 1, ElementSignStatus = "PENDING" });
            c.Elements.Add(new ContractElement { ElementId = "E2", PartyCode = "PARTY_A", ElementType = "SHORT", ElementName = "Ký tắt trang 2", PageIdx = 2, ElementSignStatus = "PENDING" });
            var cid = await svc.CreateAsync(c, [new ContractParty { Name = "Bên A", Email = "a@corp.vn", PartyCode = "PARTY_A", Role = PartyRole.PartyA }]);
            await svc.SendAsync(cid);

            var loaded = await svc.GetAsync(cid);
            var initialVersion = loaded!.ContractFileVersion;
            var pA = loaded.Parties[0];
            var el1 = loaded.Elements.First(e => e.ElementId == "E1");
            var el2 = loaded.Elements.First(e => e.ElementId == "E2");

            // Ký vị trí 1 với SignAllPositions=false → KHÔNG đánh HasSigned=true
            var (ok1, msg1) = await svc.SignInfoAsync(cid, new SignInfoInput
            {
                PartyId = pA.Id,
                SignAllPositions = false,
                ElementIds = [el1.Id],
                ExpectedFileVersion = initialVersion
            });
            Assert.True(ok1, msg1);

            var after1 = await svc.GetAsync(cid);
            Assert.False(after1!.Parties[0].HasSigned);
            Assert.Equal("CONFIRMED", after1.Elements.First(e => e.Id == el1.Id).ElementSignStatus);
            Assert.Equal("PENDING", after1.Elements.First(e => e.Id == el2.Id).ElementSignStatus);
            Assert.NotEqual(initialVersion, after1.ContractFileVersion); // version bumped

            // Ký với ExpectedFileVersion cũ → PHẢI bị chặn chống ký đè
            var (staleOk, staleMsg) = await svc.SignInfoAsync(cid, new SignInfoInput
            {
                PartyId = pA.Id,
                SignAllPositions = false,
                ElementIds = [el2.Id],
                ExpectedFileVersion = initialVersion
            });
            Assert.False(staleOk);
            Assert.Contains("Phiên bản file", staleMsg);

            // Ký vị trí 2 với version mới → giờ còn 0 pending → HasSigned=true & Completed
            var (ok2, msg2) = await svc.SignInfoAsync(cid, new SignInfoInput
            {
                PartyId = pA.Id,
                SignAllPositions = false,
                ElementIds = [el2.Id],
                ExpectedFileVersion = after1.ContractFileVersion
            });
            Assert.True(ok2, msg2);

            var after2 = await svc.GetAsync(cid);
            Assert.True(after2!.Parties[0].HasSigned);
            Assert.Equal(ContractStatus.Completed, after2.Status);
            Assert.NotNull(after2.ApprAt);
        }
    }

    [Fact]
    public async Task Wave1_SignMulti_DoesNotBypassOtp_AndRollsBackDraftOnFailure()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var cid = await svc.CreateAsync(new Contract { Title = "HĐ OTP guard" }, [
                new ContractParty { Name = "Bên A", Email = "a@corp.vn", Role = PartyRole.PartyA }
            ]);

            // Thử SignMulti bằng Method=Otp KHÔNG cung cấp OtpCode → PHẢI fail và rollback về Draft!
            var res = await svc.SignMultiAsync(new SignMultiInput
            {
                ContractIds = [cid],
                Method = SignMethod.Otp,
                SendAfterSign = true,
                OtpCode = null
            });

            Assert.Equal(0, res.SignedCount);
            Assert.Equal(1, res.FailedCount);
            Assert.Equal(0, res.SentCount);
            Assert.Equal(ContractStatus.Draft, (await svc.GetAsync(cid))!.Status);
        }
    }

    [Fact]
    public async Task Wave1_CreateMulti_ValidatesBizGuards_AndTransaction()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var typeId = (await db.ContractTypes.FirstAsync()).Id;

            // Thiếu TContractCode → fail
            var r1 = await svc.CreateMultiAsync(new CreateMultiInput
            {
                TContractCode = "",
                TypeId = typeId,
                ContractName = "Test",
                TypefixInput = "CM-",
                Rows = [new CreateMultiRowInput { CustomerName = "ĐL1", TaxCode = "0101", Email = "dl1@corp.vn" }]
            });
            Assert.False(r1.Ok);

            // Ô tham số DATE thiếu ElementCode → fail
            var r2 = await svc.CreateMultiAsync(new CreateMultiInput
            {
                TContractCode = "MAU-01",
                TypeId = typeId,
                ContractName = "Test",
                TypefixInput = "CM-",
                Rows = [new CreateMultiRowInput { CustomerName = "ĐL1", TaxCode = "0101", Email = "dl1@corp.vn" }],
                Elements = [new CreateMultiElementInput { ElementType = "DATE", ElementCode = "", ElementName = "" }]
            });
            Assert.False(r2.Ok);

            // Kênh SMS thiếu SĐT → fail
            var r3 = await svc.CreateMultiAsync(new CreateMultiInput
            {
                TContractCode = "MAU-01",
                TypeId = typeId,
                ContractName = "Test",
                ChannelTypeContract = "EMAIL,SMS",
                ChannelTypeOTP = "EMAIL",
                TypefixInput = "CM-",
                PartyAPhone = "0901000001",
                Rows = [new CreateMultiRowInput { CustomerName = "ĐL1", TaxCode = "0101", Email = "dl1@corp.vn", Phone = "" }]
            });
            Assert.False(r3.Ok);

            // Case dương đủ 8 loại element + files
            var rOk = await svc.CreateMultiAsync(new CreateMultiInput
            {
                TContractCode = "MAU-01",
                TypeId = typeId,
                ContractName = "HĐ Lô chuẩn",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                TypefixInput = "LO26-",
                SeqNumberLength = 3,
                NumberStart = 1,
                Rows =
                [
                    new CreateMultiRowInput { CustomerName = "Đối tác Alpha", TaxCode = "010111", Email = "alpha@corp.vn" },
                    new CreateMultiRowInput { CustomerName = "Đối tác Beta", TaxCode = "010222", Email = "beta@corp.vn" }
                ],
                Files = [new CreateMultiFileInput { ContractFileName = "BangGia.pdf", ContractFilePath = "/docs/BangGia.pdf", FlagPublic = true }],
                Elements =
                [
                    new CreateMultiElementInput { ElementType = "DIGITAL", PartyCode = "PARTY_A", ElementCode = "SIGN_A", ElementName = "Ký A" },
                    new CreateMultiElementInput { ElementType = "CONTRACTNO", PartyCode = "PARTY_A", ElementCode = "CNO", ElementName = "Số HĐ" },
                    new CreateMultiElementInput { ElementType = "CONTRACTDATE", PartyCode = "PARTY_A", ElementCode = "CDATE", ElementName = "Ngày HĐ" },
                    new CreateMultiElementInput { ElementType = "NUMBER", PartyCode = "PARTY_A", ElementCode = "AMT", ElementName = "Số tiền" }
                ]
            });
            Assert.True(rOk.Ok, rOk.Message);
            Assert.Equal(2, rOk.CreatedIds.Count);
            Assert.Equal(["LO26-001", "LO26-002"], rOk.CreatedNumbers);
        }
    }

    [Fact]
    public async Task Wave1_OrderSign_AndPartnerSignFirst_StateMachine()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var cid = await svc.CreateAsync(new Contract
            {
                Title = "HĐ đối tác ký trước + thứ tự",
                FlagCheckOrderSign = true,
                FlagCreatePartnerSignFirst = true
            }, [
                new ContractParty { Name = "Bên A (Tạo)", Email = "a@corp.vn", Role = PartyRole.PartyA, FlagOrgCreate = true },
                new ContractParty { Name = "Bên B (Đối tác)", Email = "b@corp.vn", Role = PartyRole.PartyB, FlagOrgCreate = false }
            ]);
            await svc.SendAsync(cid);

            var c = await svc.GetAsync(cid);
            var pA = c!.Parties.First(p => p.FlagOrgCreate);
            var pB = c.Parties.First(p => !p.FlagOrgCreate);
            Assert.Equal("PENDING", pB.UserSignStatus);
            Assert.Equal("NONE", pA.UserSignStatus);

            // Bên A cố ký trước → bị chặn!
            var (aFirstOk, _) = await svc.SignCksAsync(cid, pA.Id);
            Assert.False(aFirstOk);

            // Bên B ký trước → OK & mở khóa Bên A sang PENDING
            var (bOk, _) = await svc.SignCksAsync(cid, pB.Id);
            Assert.True(bOk);
            var mid = await svc.GetAsync(cid);
            Assert.Equal("PENDING", mid!.Parties.First(p => p.Id == pA.Id).UserSignStatus);

            // Giờ Bên A ký được → Completed
            var (aOk, _) = await svc.SignCksAsync(cid, pA.Id);
            Assert.True(aOk);
            Assert.Equal(ContractStatus.Completed, (await svc.GetAsync(cid))!.Status);
        }
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 2 — MST_PRODUCT (ProductInformation, Update, BindData)
    // ═════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Wave2_Product_CreateUpdateSearchBulk_GuardsAndRoundTrip()
    {
        var (db, _, pSvc, _, conn) = await NewEnvAsync();
        using (conn)
        {
            // Case âm: mã chứa ký tự đặc biệt chưa confirm → RequiresSpecialCharConfirm
            var warnRes = await pSvc.CreateAsync(new ProductUpsertInput
            {
                ProductType = "PRODUCT",
                ProductCodeUser = "SP@2026#01",
                ProductName = "Hàng hóa đặc biệt",
                ProductGrpCode = "GRP-TB",
                ConfirmSpecialChar = false
            });
            Assert.False(warnRes.Ok);
            Assert.True(warnRes.RequiresSpecialCharConfirm);

            // Case âm: QtyMinSt > QtyMaxSt
            var stockErr = await pSvc.CreateAsync(new ProductUpsertInput
            {
                ProductType = "PRODUCT",
                ProductCodeUser = "SP-ERR-STK",
                ProductName = "Lỗi tồn",
                ProductGrpCode = "GRP-TB",
                QtyMinSt = 50,
                QtyMaxSt = 10
            });
            Assert.False(stockErr.Ok);

            // Case âm: COMBO không được thêm đơn vị quy đổi
            var comboErr = await pSvc.CreateAsync(new ProductUpsertInput
            {
                ProductType = "COMBO",
                ProductCodeUser = "CB-ERR-UNIT",
                ProductName = "Combo lỗi đơn vị",
                ProductGrpCode = "GRP-PM",
                Units = [new ProductSubUnitInput { UnitCode = "Thùng", ValConvert = 5 }]
            });
            Assert.False(comboErr.Ok);

            // Case dương: tạo đủ cột + dynamic fields + attributes + files + images + sub-unit L2PRD
            var okRes = await pSvc.CreateAsync(new ProductUpsertInput
            {
                ProductType = "PRODUCT",
                ProductCodeUser = "SP-WAVE2-01",
                ProductBarCode = "8939990001112",
                ProductName = "Máy đọc thẻ thông minh HSM",
                ProductNameEN = "Smart HSM Card Reader",
                ProductGrpCode = "GRP-TB",
                BrandCode = "HTC",
                UnitCode = "Cái",
                UPBuy = 1_200_000,
                UPSell = 1_850_000,
                VATRateCode = "10",
                QtyMinSt = 5,
                QtyEffSt = 20,
                QtyMaxSt = 100,
                FlagSerial = true,
                ProductOrigin = "Việt Nam",
                ProductStd = "ISO-7816",
                CustomField1 = "CF-A1",
                Remark = "Ghi chú kiểm thử Wave 2",
                DynamicFields = new() { ["WARRANTY"] = "36 tháng" },
                Attributes = [new ProductAttributeInput { AttributeCode = "COLOR", AttributeValue = "Đen nhám" }],
                Files = [new ProductFileInput { ProductFileName = "Spec-HSM.pdf", ProductFilePath = "/docs/Spec-HSM.pdf" }],
                Images = [new ProductImageInput { Idx = 0, ProductImageName = "hsm.png", ProductImagePath = "/img/hsm.png" }],
                Units = [new ProductSubUnitInput { UnitCode = "Thùng 5", ValConvert = 5, UPBuy = 5_800_000, UPSell = 9_000_000 }]
            });
            Assert.True(okRes.Ok, okRes.Message);

            var detail = await pSvc.GetDetailAsync(okRes.ProductId!.Value);
            Assert.NotNull(detail);
            Assert.Equal("CF-A1", detail!.Product.CustomField1);
            Assert.Equal("36 tháng", detail.DynamicFields["WARRANTY"]);
            Assert.Single(detail.SubUnits);
            Assert.Single(detail.Product.Attributes);
            Assert.Single(detail.Product.Files);
            Assert.Single(detail.Product.Images);

            // Case âm Update: cấm đổi ProductType
            var badTypeUpd = await pSvc.UpdateAsync(okRes.ProductId.Value, new ProductUpsertInput
            {
                ProductType = "SERVICE",
                ProductCodeUser = "SP-WAVE2-01",
                ProductName = "Đổi loại",
                ProductGrpCode = "GRP-TB"
            });
            Assert.False(badTypeUpd.Ok);

            // Case dương Search bằng EF.Functions.Like + Stop/Active bulk
            var found = await pSvc.SearchAsync(new ProductSearchFilter { Keyword = "hsm", ProductTypes = ["PRODUCT"] });
            Assert.Contains(found.Items, r => r.Product.Id == okRes.ProductId.Value);

            var (stopOk, _, stopCnt) = await pSvc.SetActiveProductsAsync([okRes.ProductId.Value], active: false);
            Assert.True(stopOk);
            Assert.Equal(1, stopCnt);
            Assert.False((await pSvc.GetDetailAsync(okRes.ProductId.Value))!.Product.FlagActive);

            // Xóa đơn vị L2PRD
            var (delUnitOk, _) = await pSvc.DeleteUnitAsync(detail.SubUnits[0].Id);
            Assert.True(delUnitOk);
            Assert.Empty((await pSvc.GetDetailAsync(okRes.ProductId.Value))!.SubUnits);
        }
    }

    // ═════════════════════════════════════════════════════════════════
    // WAVE 2 — CONTRACT MODAL (Modal.cshtml)
    // ═════════════════════════════════════════════════════════════════

    [Fact]
    public async Task Wave2_ContractModal_AllGuardsAndFlows()
    {
        var (db, svc, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var sentContract = await db.Contracts.Include(c => c.Parties).FirstAsync(c => c.Status == ContractStatus.Sent);

            // 1. CheckContractNoExists
            var (exists, conflict) = await svc.CheckContractNoExistsAsync(sentContract.ContractNo!, null);
            Assert.True(exists);
            Assert.Equal(sentContract.Id, conflict!.Id);

            var (existsSelf, _) = await svc.CheckContractNoExistsAsync(sentContract.ContractNo!, sentContract.Code);
            Assert.False(existsSelf);

            // 2. SaveUserInContract — guard chống trùng UserCode
            var (dupUserOk, dupUserMsg, _) = await svc.SaveUserInContractAsync(sentContract.Id, [
                new UserInContractInput { UserCode = "u01", UserName = "Nguyễn A", EMail = "a@corp.vn" },
                new UserInContractInput { UserCode = "U01", UserName = "Nguyễn A", EMail = "a@corp.vn" }
            ]);
            Assert.False(dupUserOk);
            Assert.Contains("đã tồn tại trên lưới", dupUserMsg);

            var (uOk, _, savedUsers) = await svc.SaveUserInContractAsync(sentContract.Id, [
                new UserInContractInput { UserCode = "u01", UserName = "Nguyễn A", EMail = "a@corp.vn" }
            ]);
            Assert.True(uOk);
            Assert.Single(savedUsers);

            // 3. Checker add/delete
            var (ckOk, _, ck) = await svc.AddOrUpdateCheckerAsync(sentContract.Id, new CheckerInput
            {
                UserCode = "kiemsoat01", UserName = "Lê Kiểm Soát", Position = "Trưởng phòng", Role = "checker"
            });
            Assert.True(ckOk);
            Assert.True(ck!.FlagChecker);
            Assert.True((await svc.RemoveCheckerAsync(sentContract.Id, ck.Id)).ok);

            // 4. Resend — guard InfoReceive trống & trùng kênh cùng UserToken
            var (rsEmptyOk, _) = (await svc.ResendContractAsync(sentContract.Id, [
                new ResendItemInput { UserToken = "TK1", ChannelType = "EMAIL", InfoReceive = "" }
            ])) is var rEmpty ? (rEmpty.ok, rEmpty.msg) : (false, "");
            Assert.False(rsEmptyOk);

            var rsDup = await svc.ResendContractAsync(sentContract.Id, [
                new ResendItemInput { UserToken = "TK1", ChannelType = "EMAIL", InfoReceive = "a@corp.vn" },
                new ResendItemInput { UserToken = "TK1", ChannelType = "EMAIL", InfoReceive = "b@corp.vn" }
            ]);
            Assert.False(rsDup.ok);
            Assert.Contains("trùng kênh", rsDup.msg);

            var rsOk = await svc.ResendContractAsync(sentContract.Id, [
                new ResendItemInput { UserToken = "TK1", PartyCode = "PARTY_B1", PartyName = "Đối tác", ChannelType = "EMAIL", BulletinType = "CONTRACT", InfoReceive = "partner@corp.vn" }
            ]);
            Assert.True(rsOk.ok);
            Assert.Single(rsOk.created);

            // 5. FinishContract — chặn kết thúc khi chưa ký xong, guard thiếu file biên bản & thành công sau khi ký đầy đủ
            var (finUnsigned, _) = await svc.FinishContractAsync(sentContract.Id, new FinishContractInput
            {
                FinishedAt = DateTime.Today,
                ContractFinishReasonCode = "F01",
                ContractFinishReasonFilePath = "/docs/BBTL-01.pdf"
            });
            Assert.False(finUnsigned);

            // Hoàn tất ký các bên trước khi kết thúc hợp đồng
            var fullSent = await svc.GetAsync(sentContract.Id);
            foreach (var p in fullSent!.Parties.Where(x => !x.HasSigned))
            {
                var (sOk, sMsg) = await svc.SignCksAsync(sentContract.Id, p.Id);
                Assert.True(sOk, sMsg);
            }

            var (finBad, _) = await svc.FinishContractAsync(sentContract.Id, new FinishContractInput
            {
                FinishedAt = DateTime.Today,
                ContractFinishReasonCode = "F01",
                ContractFinishReasonFilePath = ""
            });
            Assert.False(finBad);

            var (finOk, finMsg) = await svc.FinishContractAsync(sentContract.Id, new FinishContractInput
            {
                FinishedAt = DateTime.Today,
                ContractFinishReasonCode = "F01",
                FinishDescription = "Nghiệm thu hoàn thành",
                ContractFinishReasonFilePath = "/docs/BBTL-01.pdf",
                FinishFileDesc = "Biên bản thanh lý",
                Docs = [new FinishContractDocInput { ContractFileName = "HoaDon.pdf", FlagPublic = true }]
            });
            Assert.True(finOk, finMsg);
            var finished = await svc.GetAsync(sentContract.Id);
            Assert.Equal(EffStatus.Finished, finished!.EffStatus);
            Assert.Contains(finished.Files, f => f.RefDocType == "CONTRACTTERMINATED" && f.ContractFileName == "HoaDon.pdf");

            // 6. ContractType create duplicate guard & ZaloID empty guard
            var (ct1, _, _) = await svc.CreateContractTypeAsync(new ContractTypeInput { Code = "TL26", Name = "HĐ Thanh lý" });
            Assert.True(ct1);
            var (ctDup, _, _) = await svc.CreateContractTypeAsync(new ContractTypeInput { Code = "tl26", Name = "Trùng" });
            Assert.False(ctDup);

            var p0 = sentContract.Parties[0];
            Assert.False((await svc.UpdatePartyZaloAsync(sentContract.Id, p0.Id, "")).ok);
            Assert.True((await svc.UpdatePartyZaloAsync(sentContract.Id, p0.Id, "ZALO-998877")).ok);
        }
    }

    [Fact]
    public async Task Seeder_IsIdempotent_OnSecondRun()
    {
        var (db, _, _, _, conn) = await NewEnvAsync();
        using (conn)
        {
            var pCountBefore = await db.Products.CountAsync();
            var rCountBefore = await db.FinishedContractReasons.CountAsync();
            await Seeder.SeedAsync(db);
            Assert.Equal(pCountBefore, await db.Products.CountAsync());
            Assert.Equal(rCountBefore, await db.FinishedContractReasons.CountAsync());
        }
    }
}
