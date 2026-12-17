using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

// ═══════════════════════════════════════════════════════════════════════
// DTOs & ViewModels cho 9 màn Turbo-B Wave 5 (FINAL)
// ═══════════════════════════════════════════════════════════════════════

public class ProductLoadDataItemVm
{
    public Product Product { get; set; } = new();
    public ProductVariantExtension Extension { get; set; } = new();
    public List<ProductAttributeValue> Attributes { get; set; } = [];
    public List<ProductLoadDataItemVm> Level2Units { get; set; } = [];
}

public class ProductLoadDataVm
{
    public string? SelectedRootCode { get; set; }
    public string Idx { get; set; } = "0";
    public List<Product> RootProducts { get; set; } = [];
    public List<ProductLoadDataItemVm> BaseItems { get; set; } = [];
}

public class ProductLoadDataUpsertInput
{
    public string? ProductCode { get; set; }
    public string? ProductCodeUser { get; set; }
    public string? ProductCodeRoot { get; set; }
    public string? ProductCodeBase { get; set; }
    public string? ProductLevelSys { get; set; }
    public string? ProductName { get; set; }
    public string? ProductType { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? BrandCode { get; set; }
    public string? UnitCode { get; set; }
    public decimal? ValConvert { get; set; }
    public decimal? UPBuy { get; set; }
    public decimal? UPSell { get; set; }
    public decimal? QtyEffSt { get; set; }
    public bool? FlagBuy { get; set; }
    public bool? FlagSell { get; set; }
    public bool? FlagActive { get; set; }
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? ClientDelType { get; set; }
    public string? Actor { get; set; }
}

public class ContractPartyCombinedVm
{
    public ContractParty Party { get; set; } = new();
    public ContractPartyExtendedInfo Extended { get; set; } = new();
    public string ContractCode { get; set; } = "";
    public string? ContractTitle { get; set; }
}

public class ContractPartyPageVm
{
    public string? ContractCode { get; set; }
    public string? PartyCode { get; set; }
    public string? Status { get; set; }
    public string? Keyword { get; set; }
    public List<Contract> Contracts { get; set; } = [];
    public List<ContractPartyCombinedVm> Items { get; set; } = [];
    public List<ContractPartyUser> Users { get; set; } = [];
}

public class ContractPartyW5Input
{
    public int? Id { get; set; }
    public string? ContractCode { get; set; }
    public string? PartyCode { get; set; }
    public string? PartyName { get; set; }
    public string? Role { get; set; }
    public int? SignOrder { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerCode { get; set; }
    public string? CustomerName { get; set; }
    public string? MST { get; set; }
    public string? CustomerAddress { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhoneNo { get; set; }
    public string? CustomerMobilePhone { get; set; }
    public string? CustomerWebsite { get; set; }
    public string? ZaloUserID { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? BankAccountNo { get; set; }
    public string? RepresentName { get; set; }
    public string? RepresentPosition { get; set; }
    public decimal? ValContract { get; set; }
    public decimal? ValPaymented { get; set; }
    public decimal? ValExchange { get; set; }
    public string? Description { get; set; }
    public string? Remark { get; set; }
    public string? ContractPartyStatus { get; set; }
    public string? OrgID { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgIDParty { get; set; }
    public string? NetworkIDParty { get; set; }
    public string? UserCodeSign { get; set; }
    public string? UserNameSign { get; set; }
    public string? SignBy { get; set; }
    public string? SignPosition { get; set; }
    public string? EmailSend { get; set; }
    public string? ContractType { get; set; }
    public string? ContractTypeName { get; set; }
    public string? ContractFinishReasonCode { get; set; }
    public string? ContractFinishReasonName { get; set; }
    public string? FinishDescription { get; set; }
    public string? ContractFileName { get; set; }
    public string? ContractFileVersion { get; set; }
    public string? ContractFileRef { get; set; }
    public string? ContractFileRefName { get; set; }
    public string? CTSPath { get; set; }
    public string? InfoToken { get; set; }
    public DateTime? SignDateUTC { get; set; }
    public string? ContractFinishReasonFilePath { get; set; }
    public string? FinishFileDesc { get; set; }
    public DateTime? FinishedDate { get; set; }
    public DateTime? FinishedDTimeUTC { get; set; }
    public string? FinishedBy { get; set; }
    public DateTime? CancelDTimeUTC { get; set; }
    public string? CancelBy { get; set; }
    public DateTime? SendEmailDTimeUTC { get; set; }
    public string? SendEmailBy { get; set; }
    public string? ContractFileSpec { get; set; }
    public string? ContractFinishReasonFilePathVersion { get; set; }
    public string? UserToken { get; set; }
    public bool? FlagOrgCreate { get; set; }
    public bool? FlagCreatePartnerSignFirst { get; set; }
    public bool? FlagCheckPageSign { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class ModalCustomerPageVm
{
    public string? ContractCode { get; set; }
    public int CtLevel { get; set; } = 2;
    public string PartyCode { get; set; } = "PARTY_B";
    public string? CustomerCode { get; set; }
    public string? CustomerType { get; set; }
    public string? CustomerGrpCode { get; set; }
    public int Page { get; set; }
    public int RecordCount { get; set; } = 10;
    public int TotalCount { get; set; }
    public List<Contract> Contracts { get; set; } = [];
    public List<CustomerTypeMaster> CustomerTypes { get; set; } = [];
    public List<CustomerGroup> CustomerGroups { get; set; } = [];
    public List<(Customer Customer, CustomerExtendedInfo? Ext)> Customers { get; set; } = [];
    public List<ContractPartyCombinedVm> CurrentParties { get; set; } = [];
    public List<ContractPartyUser> CurrentPartyUsers { get; set; } = [];
}

public class ModalAssignCustomerInput
{
    public string ContractCode { get; set; } = "";
    public int CtLevel { get; set; } = 2;
    public string? PartyCode { get; set; }
    public List<string> CustomerCodeSysList { get; set; } = [];
    public string? Actor { get; set; }
}

public class PdfMultiPageVm
{
    public string ContractCode { get; set; } = "";
    public string BatchGuid { get; set; } = "";
    public int CurrentPdfDataIdx { get; set; }
    public string FileUrl { get; set; } = "";
    public string ContractStatus { get; set; } = "PENDING";
    public Contract? Contract { get; set; }
    public ContractTBodyRecord? TBody { get; set; }
    public List<Contract> Contracts { get; set; } = [];
    public List<ParamContractElement> ParamElements { get; set; } = [];
    public List<ContractElementPdfConfig> PdfElements { get; set; } = [];
    public List<ContractPartyUser> SigUsers { get; set; } = [];
    public List<ContractPdfMultiRow> BatchRows { get; set; } = [];
    public string PdfSettingsJson { get; set; } = "{}";
    public string SysUserSigListJson { get; set; } = "[]";
}

public class PdfMultiRowInput
{
    public int? Id { get; set; }
    public string BatchGuid { get; set; } = "";
    public string ContractCode { get; set; } = "";
    public int? RowIdx { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? PartyCode { get; set; }
    public string? UserNameSign { get; set; }
    public string? UserEmail { get; set; }
    public string? ParamsJson { get; set; }
    public bool? FlagActive { get; set; }
    public string? ContractFileName { get; set; }
    public string? ContractFilePath { get; set; }
    public string? ContractFileSpec { get; set; }
    public bool? FlagIsFilePath { get; set; }
    public bool? FlagContractAvailable { get; set; }
    public string? TContractBody { get; set; }
    public string? Actor { get; set; }
}

public class PdfElementConfigInput
{
    public string ContractCode { get; set; } = "";
    public string ElementID { get; set; } = "";
    public string? PartyCode { get; set; }
    public string? UserCodeSysSign { get; set; }
    public string? ElementType { get; set; }
    public string? ParamContractCode { get; set; }
    public decimal? PageWidth { get; set; }
    public decimal? PageHeight { get; set; }
    public int? FontSize1 { get; set; }
    public int? FontSize2 { get; set; }
    public string? SignFrom { get; set; }
    public string? ElementImageSpec { get; set; }
    public string? ElementImageName { get; set; }
    public bool? FlagIsFilePath { get; set; }
    public string? ElementOpSys { get; set; }
    public string? ElementBrowser { get; set; }
    public string? ElementIP { get; set; }
    public string? InfoToken { get; set; }
    public string? ElementJson { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class ContractTemplatePageVm
{
    public string? ContractCode { get; set; }
    public string? ElementType { get; set; }
    public List<UserSignatureTemplate> SignatureTemplates { get; set; } = [];
    public List<ParamContractElement> ParamElements { get; set; } = [];
    public List<ContractElementPdfConfig> ElementConfigs { get; set; } = [];
}

public class SignatureTemplateInput
{
    public string? TemplateCode { get; set; }
    public string? UserCode { get; set; }
    public string? FullName { get; set; }
    public string? Position { get; set; }
    public string? WorkUnit { get; set; }
    public string? Email { get; set; }
    public string? ElementType { get; set; }
    public string? SignatureImageBase64 { get; set; }
    public string? SignByText { get; set; }
    public string? ElementName { get; set; }
    public bool? FlagDefault { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class ParamContractElementInput
{
    public string? ParamContractCode { get; set; }
    public string? ParamContractName { get; set; }
    public string? ParamContractType { get; set; }
    public string? ParamContractDes { get; set; }
    public bool? FlagActive { get; set; }
    public string? Actor { get; set; }
}

public class IdealerSurveyPageVm
{
    public IdealerSurveyConfig Config { get; set; } = new();
    public string SurveyId { get; set; } = "";
    public string ComputedRedirectUrl { get; set; } = "";
    public string? ContractCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public List<IdealerSurveyConfig> AllConfigs { get; set; } = [];
    public List<IdealerSurveyDispatchLog> DispatchLogs { get; set; } = [];
}

public class IdealerConfigPatchInput
{
    public string? DealerName { get; set; }
    public string? SurveyDomainUrl { get; set; }
    public bool? FlagAutoRedirect { get; set; }
    public bool? FlagActive { get; set; }
    public string? Description { get; set; }
    public string? Actor { get; set; }
}

public class IdealerDispatchInput
{
    public string DealerCode { get; set; } = "";
    public string? SurveyId { get; set; }
    public string? ContractCode { get; set; }
    public string? CustomerCodeSys { get; set; }
    public string? CustomerName { get; set; }
    public string? PhoneNo { get; set; }
    public string? Email { get; set; }
    public string? SurveyStatus { get; set; }
    public string? Note { get; set; }
    public string? Actor { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════
// Interface & Service Implementation
// ═══════════════════════════════════════════════════════════════════════

public interface ITurboBWave5Service
{
    // 1. Mst_Product/LoadData
    Task<ProductLoadDataVm> GetProductLoadDataAsync(string? prcode, string? prbscode, string? prlv, string? prroot, string? idx);
    Task<(bool ok, string msg, ProductLoadDataItemVm? data)> UpsertProductVariantAsync(ProductLoadDataUpsertInput input, bool partial);
    Task<(bool ok, string msg, Product? data)> GetProductUnitByExactCodeAsync(string productCode);

    // 2. Contract_Contract/LoadContract_ContractParty
    Task<ContractPartyPageVm> GetContractPartyPageAsync(string? contractCode, string? partyCode, string? status, string? keyword);
    Task<(bool ok, string msg, ContractPartyCombinedVm? data)> SaveContractPartyAsync(ContractPartyW5Input input, bool partial, bool allowUpsert = false);
    Task<(bool ok, string msg)> DeleteContractPartyAsync(int partyId);

    // 3. Contract_Contract/Modal_Mst_Customer
    Task<ModalCustomerPageVm> GetModalCustomerPageAsync(string? contractCode, int ctLevel, string? partyCode, string? customerCode, string? customerType, string? customerGrpCode, int page, int recordCount);
    Task<(bool ok, string msg, List<ContractPartyCombinedVm> assigned)> AssignCustomersToPartyAsync(ModalAssignCustomerInput input);

    // 4. Contract_Contract/Scripts_Pdf_Multi
    Task<PdfMultiPageVm> GetPdfMultiPageAsync(string? contractCode, string? batchGuid, int currentPdfDataIdx);
    Task<(bool ok, string msg, ContractPdfMultiRow? data)> UpsertPdfMultiRowAsync(PdfMultiRowInput input, bool partial);
    Task<(bool ok, string msg, ContractElementPdfConfig? data)> SavePdfElementConfigAsync(PdfElementConfigInput input, bool partial);

    // 5. Contract_Contract/Template
    Task<ContractTemplatePageVm> GetTemplatePageAsync(string? contractCode, string? elementType);
    Task<(bool ok, string msg, UserSignatureTemplate? data)> SaveSignatureTemplateAsync(SignatureTemplateInput input, bool partial);
    Task<(bool ok, string msg)> DeleteSignatureTemplateAsync(string templateCode);
    Task<(bool ok, string msg, ParamContractElement? data)> SaveParamContractElementAsync(ParamContractElementInput input, bool partial);

    // 6-9. Idealer Surveys
    Task<IdealerSurveyPageVm> GetIdealerSurveyPageAsync(string dealerCode, string? surveyId, string? contractCode, string? customerCodeSys);
    Task<(bool ok, string msg, IdealerSurveyConfig? data)> UpdateIdealerConfigAsync(string dealerCode, IdealerConfigPatchInput input);
    Task<(bool ok, string msg, IdealerSurveyDispatchLog? data)> RecordIdealerDispatchAsync(IdealerDispatchInput input);
}

public class TurboBWave5Service(AppDbContext db) : ITurboBWave5Service
{
    private static readonly HashSet<string> ValidElementTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "DIGITAL", "ELECTRONIC", "SHORT", "TEXT", "DATE", "NUMBER", "CONTRACTNO", "CONTRACTDATE"
    };

    // ── 1. Mst_Product/LoadData ─────────────────────────────────────────
    public async Task<ProductLoadDataVm> GetProductLoadDataAsync(string? prcode, string? prbscode, string? prlv, string? prroot, string? idx)
    {
        var roots = await db.Products
            .AsNoTracking()
            .Where(x => x.ProductLevelSys == "ROOTPRD")
            .OrderBy(x => x.Id)
            .ToListAsync();

        var selectedRoot = !string.IsNullOrWhiteSpace(prroot) ? prroot.Trim()
            : !string.IsNullOrWhiteSpace(prcode) ? prcode.Trim()
            : roots.FirstOrDefault()?.ProductCode;

        var vm = new ProductLoadDataVm
        {
            SelectedRootCode = selectedRoot,
            Idx = string.IsNullOrWhiteSpace(idx) ? "0" : idx.Trim(),
            RootProducts = roots
        };

        if (string.IsNullOrWhiteSpace(selectedRoot))
            return vm;

        // Exact == cho ProductCodeRoot / ProductCodeBase / ProductCode
        var allRelated = await db.Products
            .AsNoTracking()
            .Where(x => x.ProductCodeRoot == selectedRoot || x.ProductCode == selectedRoot || (!string.IsNullOrEmpty(prbscode) && x.ProductCodeBase == prbscode.Trim()))
            .OrderBy(x => x.Id)
            .ToListAsync();

        var codes = allRelated.Select(x => x.ProductCode).ToList();
        var exts = await db.ProductVariantExtensions
            .AsNoTracking()
            .Where(x => codes.Contains(x.ProductCode))
            .ToDictionaryAsync(x => x.ProductCode, StringComparer.Ordinal);
        var attrs = await db.ProductAttributeValues
            .AsNoTracking()
            .Where(x => codes.Contains(x.ProductCode))
            .ToListAsync();

        var baseRows = allRelated
            .Where(x => x.ProductLevelSys == "BASEPRD" || (x.ProductLevelSys == "ROOTPRD" && allRelated.All(y => y.ProductLevelSys != "BASEPRD")))
            .ToList();
        var l2Rows = allRelated.Where(x => x.ProductLevelSys == "L2PRD").ToList();

        foreach (var b in baseRows)
        {
            var ext = exts.TryGetValue(b.ProductCode, out var foundExt)
                ? foundExt
                : new ProductVariantExtension
                {
                    ProductId = b.Id,
                    ProductCode = b.ProductCode,
                    OrgID = "ORG01",
                    ClientDelType = b.ProductCode == b.ProductCodeRoot ? "RootBasePrd" : "BasePrd"
                };

            var childUnits = l2Rows
                .Where(l => !string.IsNullOrEmpty(l.ProductCodeBase) && l.ProductCodeBase == b.ProductCodeBase)
                .Select(l => new ProductLoadDataItemVm
                {
                    Product = l,
                    Extension = exts.TryGetValue(l.ProductCode, out var le) ? le : new ProductVariantExtension { ProductId = l.Id, ProductCode = l.ProductCode, OrgID = "ORG01", ClientDelType = "BasePrd" },
                    Attributes = attrs.Where(a => a.ProductCode == l.ProductCode).ToList()
                })
                .ToList();

            vm.BaseItems.Add(new ProductLoadDataItemVm
            {
                Product = b,
                Extension = ext,
                Attributes = attrs.Where(a => a.ProductCode == b.ProductCode).ToList(),
                Level2Units = childUnits
            });
        }

        return vm;
    }

    public async Task<(bool ok, string msg, ProductLoadDataItemVm? data)> UpsertProductVariantAsync(ProductLoadDataUpsertInput input, bool partial)
    {
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;
        var code = input.ProductCode?.Trim() ?? "";

        var existing = string.IsNullOrEmpty(code)
            ? null
            : await db.Products.FirstOrDefaultAsync(x => x.ProductCode == code);

        if (existing == null && partial && !string.IsNullOrEmpty(code))
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Không tìm thấy biến thể hàng hóa '{code}'.", null);

        if (existing == null)
        {
            if (string.IsNullOrWhiteSpace(input.ProductName))
                return (false, $"{ErrCode.Mst_Product_Create_InvalidProductName}: Tên biến thể hàng hóa không được trống.", null);

            var rootCode = input.ProductCodeRoot?.Trim();
            Product? root = null;
            if (!string.IsNullOrEmpty(rootCode))
            {
                root = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == rootCode);
                if (root == null)
                    return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Không tìm thấy hàng hóa gốc '{rootCode}'.", null);
            }

            if (string.IsNullOrEmpty(code))
                code = $"PRD-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
            else if (await db.Products.AnyAsync(x => x.ProductCode == code))
                return (false, $"{ErrCode.Mst_Product_CheckDB_ProductExist}: Mã hàng hóa '{code}' đã tồn tại.", null);

            var level = string.IsNullOrWhiteSpace(input.ProductLevelSys) ? "L2PRD" : input.ProductLevelSys.Trim().ToUpperInvariant();
            if (level != "BASEPRD" && level != "L2PRD")
                level = "L2PRD";

            IDbContextTransaction? localTx = null;
            if (db.Database.CurrentTransaction == null)
                localTx = await db.Database.BeginTransactionAsync();
            try
            {
                var prod = new Product
                {
                    NetworkID = input.NetworkID ?? root?.NetworkID ?? "NET01",
                    ProductCode = code,
                    ProductLevelSys = level,
                    ProductCodeUser = string.IsNullOrWhiteSpace(input.ProductCodeUser) ? code : input.ProductCodeUser.Trim(),
                    BrandCode = input.BrandCode ?? root?.BrandCode,
                    BrandName = root?.BrandName,
                    ProductType = input.ProductType ?? root?.ProductType ?? "PRODUCT",
                    ProductTypeName = root?.ProductTypeName,
                    ProductGrpCode = input.ProductGrpCode ?? root?.ProductGrpCode ?? "DEFAULT",
                    ProductGrpName = root?.ProductGrpName,
                    ProductName = input.ProductName.Trim(),
                    ProductCodeBase = string.IsNullOrWhiteSpace(input.ProductCodeBase) ? (root?.ProductCodeBase ?? root?.ProductCode ?? code) : input.ProductCodeBase.Trim(),
                    ProductCodeRoot = root?.ProductCode ?? code,
                    ProductDelType = level == "BASEPRD" ? "RootBasePrd" : "BasePrd",
                    UnitCode = string.IsNullOrWhiteSpace(input.UnitCode) ? "Cái" : input.UnitCode.Trim(),
                    ValConvert = input.ValConvert ?? 1m,
                    UPBuy = input.UPBuy ?? 0m,
                    UPSell = input.UPSell ?? 0m,
                    QtyEffSt = input.QtyEffSt ?? 0m,
                    FlagBuy = input.FlagBuy ?? true,
                    FlagSell = input.FlagSell ?? true,
                    FlagActive = input.FlagActive ?? true,
                    CreateBy = actor,
                    CreatedAt = now
                };
                db.Products.Add(prod);
                await db.SaveChangesAsync();

                var ext = new ProductVariantExtension
                {
                    ProductId = prod.Id,
                    ProductCode = prod.ProductCode,
                    OrgID = string.IsNullOrWhiteSpace(input.OrgID) ? "ORG01" : input.OrgID.Trim(),
                    ClientDelType = string.IsNullOrWhiteSpace(input.ClientDelType) ? prod.ProductDelType : input.ClientDelType.Trim(),
                    DTimeUsed = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.ProductVariantExtensions.Add(ext);
                await db.SaveChangesAsync();

                if (localTx != null) await localTx.CommitAsync();
                return (true, "Đã tạo biến thể hàng hóa LoadData thành công.", new ProductLoadDataItemVm { Product = prod, Extension = ext });
            }
            catch
            {
                if (localTx != null)
                {
                    await localTx.RollbackAsync();
                    db.ChangeTracker.Clear();
                }
                throw;
            }
            finally
            {
                if (localTx != null) await localTx.DisposeAsync();
            }
        }

        // Update path (partial PUT anti-wipe)
        if (!partial && string.IsNullOrWhiteSpace(input.ProductName))
            return (false, $"{ErrCode.Mst_Product_Update_InvalidProductName}: Tên hàng hóa không được trống.", null);

        IDbContextTransaction? updTx = null;
        if (db.Database.CurrentTransaction == null)
            updTx = await db.Database.BeginTransactionAsync();
        try
        {
            if (input.ProductCodeUser != null) existing.ProductCodeUser = input.ProductCodeUser.Trim();
            if (input.ProductName != null) existing.ProductName = input.ProductName.Trim();
            if (input.ProductType != null) existing.ProductType = input.ProductType.Trim();
            if (input.ProductGrpCode != null) existing.ProductGrpCode = input.ProductGrpCode.Trim();
            if (input.BrandCode != null) existing.BrandCode = input.BrandCode.Trim();
            if (input.UnitCode != null) existing.UnitCode = input.UnitCode.Trim();
            if (input.ValConvert.HasValue) existing.ValConvert = input.ValConvert.Value;
            if (input.UPBuy.HasValue) existing.UPBuy = input.UPBuy.Value;
            if (input.UPSell.HasValue) existing.UPSell = input.UPSell.Value;
            if (input.QtyEffSt.HasValue) existing.QtyEffSt = input.QtyEffSt.Value;
            if (input.FlagBuy.HasValue) existing.FlagBuy = input.FlagBuy.Value;
            if (input.FlagSell.HasValue) existing.FlagSell = input.FlagSell.Value;
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
            if (input.NetworkID != null) existing.NetworkID = input.NetworkID.Trim();
            existing.LUBy = actor;
            existing.UpdatedAt = now;

            var existingExt = await db.ProductVariantExtensions.FirstOrDefaultAsync(x => x.ProductCode == existing.ProductCode);
            if (existingExt == null)
            {
                existingExt = new ProductVariantExtension
                {
                    ProductId = existing.Id,
                    ProductCode = existing.ProductCode,
                    OrgID = input.OrgID ?? "ORG01",
                    ClientDelType = input.ClientDelType ?? existing.ProductDelType ?? "BasePrd",
                    DTimeUsed = now,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.ProductVariantExtensions.Add(existingExt);
            }
            else
            {
                if (input.OrgID != null) existingExt.OrgID = input.OrgID.Trim();
                if (input.ClientDelType != null) existingExt.ClientDelType = input.ClientDelType.Trim();
                existingExt.DTimeUsed = now;
                existingExt.LogLUDTimeUTC = now;
                existingExt.LogLUBy = actor;
            }
            await db.SaveChangesAsync();
            if (updTx != null) await updTx.CommitAsync();

            return (true, "Đã cập nhật biến thể hàng hóa LoadData thành công.", new ProductLoadDataItemVm { Product = existing, Extension = existingExt });
        }
        catch
        {
            if (updTx != null)
            {
                await updTx.RollbackAsync();
                db.ChangeTracker.Clear();
            }
            throw;
        }
        finally
        {
            if (updTx != null) await updTx.DisposeAsync();
        }
    }

    public async Task<(bool ok, string msg, Product? data)> GetProductUnitByExactCodeAsync(string productCode)
    {
        if (string.IsNullOrWhiteSpace(productCode))
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Mã hàng hóa trống.", null);
        var code = productCode.Trim();
        var prd = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == code);
        if (prd == null)
            return (false, $"{ErrCode.Mst_Product_CheckDB_ProductNotFound}: Không tìm thấy hàng hóa '{code}'.", null);
        return (true, "OK", prd);
    }

    // ── 2. Contract_Contract/LoadContract_ContractParty ─────────────────
    public async Task<ContractPartyPageVm> GetContractPartyPageAsync(string? contractCode, string? partyCode, string? status, string? keyword)
    {
        var contracts = await db.Contracts.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync();
        var cc = contractCode?.Trim();
        var pc = partyCode?.Trim();
        var st = status?.Trim();
        var kw = keyword?.Trim();

        var q = from p in db.Parties.Include(x => x.Contract)
                select p;

        if (!string.IsNullOrEmpty(cc))
            q = q.Where(p => p.Contract.Code == cc);
        if (!string.IsNullOrEmpty(pc))
            q = q.Where(p => p.PartyCode == pc);
        if (!string.IsNullOrEmpty(st))
            q = q.Where(p => p.ContractPartyStatus == st);
        if (!string.IsNullOrEmpty(kw))
        {
            var pat = $"%{kw}%";
            q = q.Where(p =>
                EF.Functions.Like(p.CustomerName ?? "", pat)
                || EF.Functions.Like(p.Name, pat)
                || EF.Functions.Like(p.CustomerCode ?? "", pat)
                || EF.Functions.Like(p.TaxCode ?? "", pat)
                || EF.Functions.Like(p.Email ?? "", pat));
        }

        var parties = await q.AsNoTracking().OrderBy(x => x.ContractId).ThenBy(x => x.SignOrder).ThenBy(x => x.Id).ToListAsync();
        var partyIds = parties.Select(x => x.Id).ToList();
        var exts = await db.ContractPartyExtendedInfos
            .Where(x => partyIds.Contains(x.ContractPartyId))
            .ToDictionaryAsync(x => x.ContractPartyId);

        var items = parties.Select(p =>
        {
            var ext = exts.TryGetValue(p.Id, out var found)
                ? found
                : new ContractPartyExtendedInfo
                {
                    ContractPartyId = p.Id,
                    ContractCode = p.Contract?.Code ?? "",
                    PartyCode = p.PartyCode ?? (p.Role == PartyRole.PartyA ? "PARTY_A" : "PARTY_B"),
                    PartyName = p.Role == PartyRole.PartyA ? "Bên A" : "Bên B",
                    FlagActive = true
                };
            return new ContractPartyCombinedVm
            {
                Party = p,
                Extended = ext,
                ContractCode = p.Contract?.Code ?? ext.ContractCode,
                ContractTitle = p.Contract?.Title
            };
        }).ToList();

        var uq = db.ContractPartyUsers.AsQueryable();
        if (!string.IsNullOrEmpty(cc))
            uq = uq.Where(u => u.ContractCode == cc);
        if (!string.IsNullOrEmpty(pc))
            uq = uq.Where(u => u.PartyCode == pc);
        var users = await uq.AsNoTracking().OrderBy(x => x.Idx).ThenBy(x => x.Id).ToListAsync();

        return new ContractPartyPageVm
        {
            ContractCode = cc,
            PartyCode = pc,
            Status = st,
            Keyword = kw,
            Contracts = contracts,
            Items = items,
            Users = users
        };
    }

    public async Task<(bool ok, string msg, ContractPartyCombinedVm? data)> SaveContractPartyAsync(ContractPartyW5Input input, bool partial, bool allowUpsert = false)
    {
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        ContractParty? party = null;
        if (input.Id.HasValue && input.Id.Value > 0)
            party = await db.Parties.Include(x => x.Contract).FirstOrDefaultAsync(x => x.Id == input.Id.Value);
        else if ((partial || allowUpsert) && !string.IsNullOrWhiteSpace(input.ContractCode) && !string.IsNullOrWhiteSpace(input.PartyCode))
        {
            var ccLookup = input.ContractCode.Trim();
            var pcLookup = input.PartyCode.Trim();
            party = await db.Parties.Include(x => x.Contract)
                .FirstOrDefaultAsync(x => x.Contract.Code == ccLookup && x.PartyCode == pcLookup);
        }

        if (party == null && (partial || (input.Id.HasValue && input.Id.Value > 0)))
            return (false, $"{ErrCode.Contract_ContractParty_CheckDB_OrganNotFound}: Không tìm thấy bên tham gia hợp đồng.", null);

        if (party == null)
        {
            var cc = input.ContractCode?.Trim() ?? "";
            if (string.IsNullOrEmpty(cc))
                return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Mã hợp đồng (ContractCode) là bắt buộc.", null);
            var contract = await db.Contracts.FirstOrDefaultAsync(x => x.Code == cc);
            if (contract == null)
                return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy hợp đồng '{cc}'.", null);

            var pc = string.IsNullOrWhiteSpace(input.PartyCode) ? "PARTY_B" : input.PartyCode.Trim().ToUpperInvariant();
            if (await db.Parties.AnyAsync(x => x.ContractId == contract.Id && x.PartyCode == pc))
                return (false, $"{ErrCode.Contract_ContractParty_CheckDB_OrganExist}: Bên '{pc}' đã tồn tại trong hợp đồng '{cc}'.", null);

            var custName = input.CustomerName?.Trim();
            var dispName = !string.IsNullOrWhiteSpace(input.UserNameSign) ? input.UserNameSign.Trim()
                : !string.IsNullOrWhiteSpace(input.RepresentName) ? input.RepresentName.Trim()
                : custName ?? "";
            if (string.IsNullOrWhiteSpace(dispName))
                return (false, $"{ErrCode.Contract_ContractParty_Update}: Tên đối tác / người ký không được trống.", null);

            var valContract = input.ValContract ?? contract.Value;
            var valPay = input.ValPaymented ?? 0m;
            var role = ParsePartyRole(input.Role, pc);

            IDbContextTransaction? localTx = null;
            if (db.Database.CurrentTransaction == null)
                localTx = await db.Database.BeginTransactionAsync();
            try
            {
                party = new ContractParty
                {
                    ContractId = contract.Id,
                    PartyCode = pc,
                    Name = dispName,
                    CustomerName = custName ?? dispName,
                    CustomerCodeSys = input.CustomerCodeSys?.Trim(),
                    CustomerCode = input.CustomerCode?.Trim(),
                    TaxCode = input.MST?.Trim(),
                    Email = input.CustomerEmail?.Trim(),
                    Phone = input.CustomerPhoneNo?.Trim(),
                    CustomerMobilePhone = input.CustomerMobilePhone?.Trim(),
                    CustomerAddress = input.CustomerAddress?.Trim(),
                    CustomerWebsite = input.CustomerWebsite?.Trim(),
                    ZaloUserID = input.ZaloUserID?.Trim(),
                    BankCode = input.BankCode?.Trim(),
                    BankName = input.BankName?.Trim(),
                    BankAccountNo = input.BankAccountNo?.Trim(),
                    RepresentName = input.RepresentName?.Trim(),
                    RepresentPosition = input.RepresentPosition?.Trim(),
                    Role = role,
                    SignOrder = input.SignOrder ?? (role == PartyRole.PartyA ? 1 : 2),
                    ValContract = valContract,
                    ValPaymented = valPay,
                    ValRemain = valContract - valPay,
                    ValExchange = input.ValExchange ?? valContract * contract.CurrencyRate,
                    Description = input.Description?.Trim(),
                    Remark = input.Remark?.Trim(),
                    FlagOrgCreate = input.FlagOrgCreate ?? (role == PartyRole.PartyA),
                    ContractPartyStatus = string.IsNullOrWhiteSpace(input.ContractPartyStatus) ? "PENDING" : input.ContractPartyStatus.Trim().ToUpperInvariant(),
                    UserToken = input.UserToken?.Trim(),
                    UserSignStatus = "PENDING"
                };
                db.Parties.Add(party);
                await db.SaveChangesAsync();

                var ext = new ContractPartyExtendedInfo
                {
                    ContractPartyId = party.Id,
                    ContractCode = contract.Code,
                    PartyCode = pc,
                    OrgID = input.OrgID?.Trim() ?? "ORG01",
                    NetworkID = input.NetworkID?.Trim() ?? "NET01",
                    OrgIDParty = input.OrgIDParty?.Trim(),
                    NetworkIDParty = input.NetworkIDParty?.Trim(),
                    PartyName = input.PartyName?.Trim() ?? (role == PartyRole.PartyA ? "Bên A" : "Bên B"),
                    UserCodeSign = input.UserCodeSign?.Trim() ?? party.Email,
                    UserNameSign = input.UserNameSign?.Trim() ?? dispName,
                    SignDateUTC = input.SignDateUTC,
                    SignBy = input.SignBy?.Trim(),
                    SignPosition = input.SignPosition?.Trim() ?? party.RepresentPosition,
                    EmailSend = input.EmailSend?.Trim() ?? party.Email,
                    SendEmailDTimeUTC = input.SendEmailDTimeUTC,
                    SendEmailBy = input.SendEmailBy?.Trim(),
                    ContractType = input.ContractType?.Trim(),
                    ContractTypeName = input.ContractTypeName?.Trim(),
                    ContractFinishReasonCode = input.ContractFinishReasonCode?.Trim(),
                    ContractFinishReasonName = input.ContractFinishReasonName?.Trim(),
                    ContractFinishReasonFilePath = input.ContractFinishReasonFilePath?.Trim(),
                    FinishFileDesc = input.FinishFileDesc?.Trim(),
                    FinishDescription = input.FinishDescription?.Trim(),
                    FinishedDate = input.FinishedDate,
                    FinishedDTimeUTC = input.FinishedDTimeUTC,
                    FinishedBy = input.FinishedBy?.Trim(),
                    CancelDTimeUTC = input.CancelDTimeUTC,
                    CancelBy = input.CancelBy?.Trim(),
                    ContractFileSpec = input.ContractFileSpec?.Trim(),
                    ContractFileName = input.ContractFileName?.Trim(),
                    ContractFinishReasonFilePathVersion = input.ContractFinishReasonFilePathVersion?.Trim(),
                    ContractFileVersion = input.ContractFileVersion?.Trim() ?? "1.0",
                    ContractFileRef = input.ContractFileRef?.Trim(),
                    ContractFileRefName = input.ContractFileRefName?.Trim(),
                    CTSPath = input.CTSPath?.Trim(),
                    InfoToken = input.InfoToken?.Trim(),
                    FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst ?? false,
                    FlagCheckPageSign = input.FlagCheckPageSign ?? (role != PartyRole.PartyA),
                    FlagActive = input.FlagActive ?? true,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                db.ContractPartyExtendedInfos.Add(ext);
                await db.SaveChangesAsync();

                if (localTx != null) await localTx.CommitAsync();
                return (true, $"Đã thêm bên '{pc}' vào hợp đồng '{contract.Code}'.", new ContractPartyCombinedVm
                {
                    Party = party,
                    Extended = ext,
                    ContractCode = contract.Code,
                    ContractTitle = contract.Title
                });
            }
            catch
            {
                if (localTx != null)
                {
                    await localTx.RollbackAsync();
                    db.ChangeTracker.Clear();
                }
                throw;
            }
            finally
            {
                if (localTx != null) await localTx.DisposeAsync();
            }
        }

        // Update path (partial PUT anti-wipe)
        if (!partial && string.IsNullOrWhiteSpace(input.CustomerName) && string.IsNullOrWhiteSpace(input.UserNameSign))
            return (false, $"{ErrCode.Contract_ContractParty_Update}: Tên đối tác / người ký không được trống.", null);

        IDbContextTransaction? updTx = null;
        if (db.Database.CurrentTransaction == null)
            updTx = await db.Database.BeginTransactionAsync();
        try
        {
            if (input.CustomerName != null) party.CustomerName = input.CustomerName.Trim();
            if (input.UserNameSign != null) party.Name = input.UserNameSign.Trim();
            else if (input.RepresentName != null && string.IsNullOrWhiteSpace(party.Name)) party.Name = input.RepresentName.Trim();
            else if (input.CustomerName != null && string.IsNullOrWhiteSpace(party.Name)) party.Name = input.CustomerName.Trim();

            if (input.CustomerCodeSys != null) party.CustomerCodeSys = input.CustomerCodeSys.Trim();
            if (input.CustomerCode != null) party.CustomerCode = input.CustomerCode.Trim();
            if (input.MST != null) party.TaxCode = input.MST.Trim();
            if (input.CustomerEmail != null) party.Email = input.CustomerEmail.Trim();
            if (input.CustomerPhoneNo != null) party.Phone = input.CustomerPhoneNo.Trim();
            if (input.CustomerMobilePhone != null) party.CustomerMobilePhone = input.CustomerMobilePhone.Trim();
            if (input.CustomerAddress != null) party.CustomerAddress = input.CustomerAddress.Trim();
            if (input.CustomerWebsite != null) party.CustomerWebsite = input.CustomerWebsite.Trim();
            if (input.ZaloUserID != null) party.ZaloUserID = input.ZaloUserID.Trim();
            if (input.BankCode != null) party.BankCode = input.BankCode.Trim();
            if (input.BankName != null) party.BankName = input.BankName.Trim();
            if (input.BankAccountNo != null) party.BankAccountNo = input.BankAccountNo.Trim();
            if (input.RepresentName != null) party.RepresentName = input.RepresentName.Trim();
            if (input.RepresentPosition != null) party.RepresentPosition = input.RepresentPosition.Trim();
            if (input.SignOrder.HasValue) party.SignOrder = input.SignOrder.Value;
            if (input.ValContract.HasValue) party.ValContract = input.ValContract.Value;
            if (input.ValPaymented.HasValue) party.ValPaymented = input.ValPaymented.Value;
            party.ValRemain = party.ValContract - party.ValPaymented;
            if (input.ValExchange.HasValue) party.ValExchange = input.ValExchange.Value;
            if (input.Description != null) party.Description = input.Description.Trim();
            if (input.Remark != null) party.Remark = input.Remark.Trim();
            if (input.FlagOrgCreate.HasValue) party.FlagOrgCreate = input.FlagOrgCreate.Value;
            if (input.ContractPartyStatus != null) party.ContractPartyStatus = input.ContractPartyStatus.Trim().ToUpperInvariant();
            if (input.UserToken != null) party.UserToken = input.UserToken.Trim();

            var existingExt = await db.ContractPartyExtendedInfos.FirstOrDefaultAsync(x => x.ContractPartyId == party.Id);
            if (existingExt == null)
            {
                existingExt = new ContractPartyExtendedInfo
                {
                    ContractPartyId = party.Id,
                    ContractCode = party.Contract?.Code ?? input.ContractCode ?? "",
                    PartyCode = party.PartyCode ?? "PARTY_B",
                    FlagActive = true
                };
                db.ContractPartyExtendedInfos.Add(existingExt);
            }

            if (input.OrgID != null) existingExt.OrgID = input.OrgID.Trim();
            if (input.NetworkID != null) existingExt.NetworkID = input.NetworkID.Trim();
            if (input.OrgIDParty != null) existingExt.OrgIDParty = input.OrgIDParty.Trim();
            if (input.NetworkIDParty != null) existingExt.NetworkIDParty = input.NetworkIDParty.Trim();
            if (input.PartyName != null) existingExt.PartyName = input.PartyName.Trim();
            if (input.UserCodeSign != null) existingExt.UserCodeSign = input.UserCodeSign.Trim();
            if (input.UserNameSign != null) existingExt.UserNameSign = input.UserNameSign.Trim();
            if (input.SignDateUTC.HasValue) existingExt.SignDateUTC = input.SignDateUTC.Value;
            if (input.SignBy != null) existingExt.SignBy = input.SignBy.Trim();
            if (input.SignPosition != null) existingExt.SignPosition = input.SignPosition.Trim();
            if (input.EmailSend != null) existingExt.EmailSend = input.EmailSend.Trim();
            if (input.SendEmailDTimeUTC.HasValue) existingExt.SendEmailDTimeUTC = input.SendEmailDTimeUTC.Value;
            if (input.SendEmailBy != null) existingExt.SendEmailBy = input.SendEmailBy.Trim();
            if (input.ContractType != null) existingExt.ContractType = input.ContractType.Trim();
            if (input.ContractTypeName != null) existingExt.ContractTypeName = input.ContractTypeName.Trim();
            if (input.ContractFinishReasonCode != null) existingExt.ContractFinishReasonCode = input.ContractFinishReasonCode.Trim();
            if (input.ContractFinishReasonName != null) existingExt.ContractFinishReasonName = input.ContractFinishReasonName.Trim();
            if (input.ContractFinishReasonFilePath != null) existingExt.ContractFinishReasonFilePath = input.ContractFinishReasonFilePath.Trim();
            if (input.FinishFileDesc != null) existingExt.FinishFileDesc = input.FinishFileDesc.Trim();
            if (input.FinishDescription != null) existingExt.FinishDescription = input.FinishDescription.Trim();
            if (input.FinishedDate.HasValue) existingExt.FinishedDate = input.FinishedDate.Value;
            if (input.FinishedDTimeUTC.HasValue) existingExt.FinishedDTimeUTC = input.FinishedDTimeUTC.Value;
            if (input.FinishedBy != null) existingExt.FinishedBy = input.FinishedBy.Trim();
            if (input.CancelDTimeUTC.HasValue) existingExt.CancelDTimeUTC = input.CancelDTimeUTC.Value;
            if (input.CancelBy != null) existingExt.CancelBy = input.CancelBy.Trim();
            if (input.ContractFileSpec != null) existingExt.ContractFileSpec = input.ContractFileSpec.Trim();
            if (input.ContractFileName != null) existingExt.ContractFileName = input.ContractFileName.Trim();
            if (input.ContractFinishReasonFilePathVersion != null) existingExt.ContractFinishReasonFilePathVersion = input.ContractFinishReasonFilePathVersion.Trim();
            if (input.ContractFileVersion != null) existingExt.ContractFileVersion = input.ContractFileVersion.Trim();
            if (input.ContractFileRef != null) existingExt.ContractFileRef = input.ContractFileRef.Trim();
            if (input.ContractFileRefName != null) existingExt.ContractFileRefName = input.ContractFileRefName.Trim();
            if (input.CTSPath != null) existingExt.CTSPath = input.CTSPath.Trim();
            if (input.InfoToken != null) existingExt.InfoToken = input.InfoToken.Trim();
            if (input.FlagCreatePartnerSignFirst.HasValue) existingExt.FlagCreatePartnerSignFirst = input.FlagCreatePartnerSignFirst.Value;
            if (input.FlagCheckPageSign.HasValue) existingExt.FlagCheckPageSign = input.FlagCheckPageSign.Value;
            if (input.FlagActive.HasValue) existingExt.FlagActive = input.FlagActive.Value;
            existingExt.LogLUDTimeUTC = now;
            existingExt.LogLUBy = actor;

            await db.SaveChangesAsync();
            if (updTx != null) await updTx.CommitAsync();
            return (true, $"Đã cập nhật bên '{party.PartyCode}' thành công.", new ContractPartyCombinedVm
            {
                Party = party,
                Extended = existingExt,
                ContractCode = existingExt.ContractCode,
                ContractTitle = party.Contract?.Title
            });
        }
        catch
        {
            if (updTx != null)
            {
                await updTx.RollbackAsync();
                db.ChangeTracker.Clear();
            }
            throw;
        }
        finally
        {
            if (updTx != null) await updTx.DisposeAsync();
        }
    }

    public async Task<(bool ok, string msg)> DeleteContractPartyAsync(int partyId)
    {
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == partyId);
        if (party == null)
            return (false, $"{ErrCode.Contract_ContractParty_CheckDB_OrganNotFound}: Không tìm thấy bên tham gia Id={partyId}.");

        var ext = await db.ContractPartyExtendedInfos.FirstOrDefaultAsync(x => x.ContractPartyId == partyId);
        if (ext != null) db.ContractPartyExtendedInfos.Remove(ext);
        db.Parties.Remove(party);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa bên '{party.PartyCode ?? party.Name}'.");
    }

    // ── 3. Contract_Contract/Modal_Mst_Customer ─────────────────────────
    public async Task<ModalCustomerPageVm> GetModalCustomerPageAsync(
        string? contractCode,
        int ctLevel,
        string? partyCode,
        string? customerCode,
        string? customerType,
        string? customerGrpCode,
        int page,
        int recordCount)
    {
        if (ctLevel < 2 || ctLevel > 4) ctLevel = 2;
        if (recordCount <= 0) recordCount = 10;
        if (page < 0) page = 0;

        var contracts = await db.Contracts.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync();
        var selectedCode = !string.IsNullOrWhiteSpace(contractCode)
            ? contractCode.Trim()
            : contracts.FirstOrDefault()?.Code ?? "";

        var types = await db.CustomerTypeMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerType).ToListAsync();
        var groups = await db.CustomerGroups.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.CustomerGrpCode).ToListAsync();

        var q = db.Customers.Where(x => x.FlagActive);
        if (!string.IsNullOrWhiteSpace(customerCode))
        {
            var pat = $"%{customerCode.Trim()}%";
            q = q.Where(c =>
                EF.Functions.Like(c.CustomerCode, pat)
                || EF.Functions.Like(c.CustomerName, pat)
                || EF.Functions.Like(c.MST ?? "", pat)
                || EF.Functions.Like(c.CustomerPhoneNo ?? "", pat)
                || EF.Functions.Like(c.CustomerMobilePhone ?? "", pat));
        }
        if (!string.IsNullOrWhiteSpace(customerType))
        {
            var ct = customerType.Trim();
            q = q.Where(c => EF.Functions.Like(c.CustomerType ?? "", ct));
        }
        if (!string.IsNullOrWhiteSpace(customerGrpCode))
        {
            var cg = customerGrpCode.Trim();
            q = q.Where(c => EF.Functions.Like(c.CustomerGrpCode ?? "", cg));
        }

        var total = await q.CountAsync();
        var rows = await q.AsNoTracking().OrderBy(x => x.Id).Skip(page * recordCount).Take(recordCount).ToListAsync();
        var sysCodes = rows.Select(x => x.CustomerCodeSys).ToList();
        var exts = await db.CustomerExtendedInfos
            .Where(x => sysCodes.Contains(x.CustomerCodeSys))
            .ToDictionaryAsync(x => x.CustomerCodeSys, StringComparer.Ordinal);

        var partyVm = string.IsNullOrEmpty(selectedCode)
            ? new ContractPartyPageVm()
            : await GetContractPartyPageAsync(selectedCode, null, null, null);

        return new ModalCustomerPageVm
        {
            ContractCode = selectedCode,
            CtLevel = ctLevel,
            PartyCode = string.IsNullOrWhiteSpace(partyCode) ? PartyCodeFromLevel(ctLevel) : partyCode.Trim(),
            CustomerCode = customerCode?.Trim(),
            CustomerType = customerType?.Trim(),
            CustomerGrpCode = customerGrpCode?.Trim(),
            Page = page,
            RecordCount = recordCount,
            TotalCount = total,
            Contracts = contracts,
            CustomerTypes = types,
            CustomerGroups = groups,
            Customers = rows.Select(c => (c, exts.TryGetValue(c.CustomerCodeSys, out var e) ? e : null)).ToList(),
            CurrentParties = partyVm.Items,
            CurrentPartyUsers = partyVm.Users
        };
    }

    public async Task<(bool ok, string msg, List<ContractPartyCombinedVm> assigned)> AssignCustomersToPartyAsync(ModalAssignCustomerInput input)
    {
        var cc = input.ContractCode?.Trim() ?? "";
        if (string.IsNullOrEmpty(cc))
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Mã hợp đồng (ContractCode) là bắt buộc.", []);

        var contract = await db.Contracts.FirstOrDefaultAsync(x => x.Code == cc);
        if (contract == null)
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy hợp đồng '{cc}'.", []);

        var sysList = (input.CustomerCodeSysList ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (sysList.Count == 0)
            return (false, $"{ErrCode.Contract_ContractParty_UpdateX}: Chưa chọn đối tác từ danh sách Mst_Customer.", []);

        var ctLevel = input.CtLevel is >= 2 and <= 4 ? input.CtLevel : 2;
        var basePartyCode = string.IsNullOrWhiteSpace(input.PartyCode) ? PartyCodeFromLevel(ctLevel) : input.PartyCode.Trim().ToUpperInvariant();
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;
        var assigned = new List<ContractPartyCombinedVm>();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            for (int i = 0; i < sysList.Count; i++)
            {
                var sys = sysList[i];
                var cust = await db.Customers.FirstOrDefaultAsync(x => x.CustomerCodeSys == sys);
                if (cust == null)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return (false, $"{ErrCode.Mst_Customer_CheckDB_CustomerNotFound}: Không tìm thấy đối tác '{sys}'.", []);
                }

                var partyCode = i == 0 ? basePartyCode : $"{basePartyCode}_{i + 1}";
                var email = !string.IsNullOrWhiteSpace(cust.ContactEmail) ? cust.ContactEmail : cust.CustomerEmail;
                var signerName = !string.IsNullOrWhiteSpace(cust.RepresentName) ? cust.RepresentName : cust.CustomerName;

                var saveRes = await SaveContractPartyAsync(new ContractPartyW5Input
                {
                    ContractCode = cc,
                    PartyCode = partyCode,
                    PartyName = ctLevel == 2 ? "Bên B" : ctLevel == 3 ? "Bên C" : "Bên D",
                    Role = "B",
                    SignOrder = ctLevel + i,
                    CustomerCodeSys = cust.CustomerCodeSys,
                    CustomerCode = cust.CustomerCode,
                    CustomerName = cust.CustomerName,
                    MST = cust.MST ?? cust.TaxCode,
                    CustomerAddress = cust.CustomerAddress,
                    CustomerEmail = email,
                    CustomerPhoneNo = cust.CustomerPhoneNo,
                    CustomerMobilePhone = cust.CustomerMobilePhone,
                    CustomerWebsite = cust.Facebook,
                    ZaloUserID = cust.ZaloUserID,
                    BankCode = cust.BankCode,
                    BankName = cust.BankName,
                    BankAccountNo = cust.BankAccountNo,
                    RepresentName = cust.RepresentName,
                    RepresentPosition = cust.RepresentPosition,
                    UserNameSign = signerName,
                    UserCodeSign = email,
                    EmailSend = email,
                    FlagOrgCreate = false,
                    FlagCheckPageSign = true,
                    FlagActive = true,
                    Actor = actor
                }, partial: false);

                if (!saveRes.ok && saveRes.msg.Contains(ErrCode.Contract_ContractParty_CheckDB_OrganExist))
                {
                    saveRes = await SaveContractPartyAsync(new ContractPartyW5Input
                    {
                        ContractCode = cc,
                        PartyCode = partyCode,
                        CustomerCodeSys = cust.CustomerCodeSys,
                        CustomerCode = cust.CustomerCode,
                        CustomerName = cust.CustomerName,
                        MST = cust.MST ?? cust.TaxCode,
                        CustomerAddress = cust.CustomerAddress,
                        CustomerEmail = email,
                        CustomerPhoneNo = cust.CustomerPhoneNo,
                        CustomerMobilePhone = cust.CustomerMobilePhone,
                        ZaloUserID = cust.ZaloUserID,
                        BankCode = cust.BankCode,
                        BankName = cust.BankName,
                        BankAccountNo = cust.BankAccountNo,
                        RepresentName = cust.RepresentName,
                        RepresentPosition = cust.RepresentPosition,
                        UserNameSign = signerName,
                        UserCodeSign = email,
                        EmailSend = email,
                        Actor = actor
                    }, partial: true);
                }

                if (!saveRes.ok)
                {
                    await tx.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return (false, saveRes.msg, []);
                }

                if (saveRes.data != null)
                    assigned.Add(saveRes.data);

                var userSys = $"USR-{cust.CustomerCodeSys}";
                var partyUser = await db.ContractPartyUsers.FirstOrDefaultAsync(x =>
                    x.ContractCode == cc && x.PartyCode == partyCode && x.UserCodeSysSign == userSys);
                if (partyUser == null)
                {
                    db.ContractPartyUsers.Add(new ContractPartyUser
                    {
                        ContractCode = cc,
                        PartyCode = partyCode,
                        UserCodeSysSign = userSys,
                        Idx = 1,
                        UserCodeSign = cust.CustomerCode,
                        UserNameSign = signerName ?? cust.CustomerName,
                        UserEmail = email,
                        UserPhone = cust.CustomerPhoneNo ?? cust.CustomerMobilePhone,
                        UserZalo = cust.ZaloUserID,
                        UserSignSatus = "PENDING",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
                else
                {
                    partyUser.UserNameSign = signerName ?? cust.CustomerName;
                    partyUser.UserEmail = email;
                    partyUser.UserPhone = cust.CustomerPhoneNo ?? cust.CustomerMobilePhone;
                    partyUser.UserZalo = cust.ZaloUserID;
                    partyUser.LogLUDTimeUTC = now;
                    partyUser.LogLUBy = actor;
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, $"Đã gán {assigned.Count} đối tác vào hợp đồng '{cc}' (Cấp bên {ctLevel}).", assigned);
        }
        catch
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }

    // ── 4. Contract_Contract/Scripts_Pdf_Multi ──────────────────────────
    public async Task<PdfMultiPageVm> GetPdfMultiPageAsync(string? contractCode, string? batchGuid, int currentPdfDataIdx)
    {
        var contracts = await db.Contracts.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync();
        var selectedContract = !string.IsNullOrWhiteSpace(contractCode)
            ? contracts.FirstOrDefault(x => x.Code == contractCode.Trim()) ?? await db.Contracts.AsNoTracking().FirstOrDefaultAsync(x => x.Code == contractCode.Trim())
            : contracts.FirstOrDefault();

        var cc = selectedContract?.Code ?? contractCode?.Trim() ?? "HD-2026-0001";
        var bg = !string.IsNullOrWhiteSpace(batchGuid)
            ? batchGuid.Trim()
            : selectedContract?.BatchGuid ?? "BATCH-DEMO-W5";

        var tbody = await db.ContractTBodyRecords.AsNoTracking().FirstOrDefaultAsync(x => x.ContractCode == cc);
        var paramElements = await db.ParamContractElements.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.Id).ToListAsync();
        var pdfConfigs = await db.ContractElementPdfConfigs.AsNoTracking().Where(x => x.ContractCode == cc && x.FlagActive).OrderBy(x => x.Id).ToListAsync();
        var sigUsers = await db.ContractPartyUsers
            .AsNoTracking()
            .Where(x => x.ContractCode == cc && x.PartyCode != "PARTY_A")
            .OrderBy(x => x.Idx).ThenBy(x => x.Id)
            .ToListAsync();

        var batchRows = await db.ContractPdfMultiRows
            .AsNoTracking()
            .Where(x => (x.BatchGuid == bg || x.ContractCode == cc) && x.FlagActive)
            .OrderBy(x => x.RowIdx).ThenBy(x => x.Id)
            .ToListAsync();

        if (currentPdfDataIdx < 0) currentPdfDataIdx = 0;
        if (batchRows.Count > 0 && currentPdfDataIdx >= batchRows.Count)
            currentPdfDataIdx = batchRows.Count - 1;

        var statusStr = selectedContract?.Status switch
        {
            ContractStatus.Draft => "PENDING",
            ContractStatus.Sent or ContractStatus.PartiallySigned => "ONPROCESS",
            ContractStatus.Completed => "CONFIRMED",
            ContractStatus.Cancelled => "CANCELED",
            _ => "PENDING"
        };

        var fileUrl = statusStr == "PENDING"
            ? (tbody is { FlagContractAvailable: true } ? tbody.ContractFilePath ?? "" : selectedContract?.ContractFilePath ?? "")
            : (selectedContract?.ContractFilePath ?? tbody?.ContractFilePath ?? "");

        var posList = pdfConfigs.Select(c =>
        {
            if (!string.IsNullOrWhiteSpace(c.ElementJson))
            {
                try { return JsonSerializer.Deserialize<object>(c.ElementJson)!; } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Deserialize ElementJson failed: " + ex.Message); }
            }
            return new { c.ElementID, c.ElementType, c.ParamContractCode, c.PartyCode, PageIdx = 1, ElementX = 120, ElementY = 120, ElementWidth = 180, ElementHeight = 60 };
        }).ToList();

        var pdfInitObj = new
        {
            url = fileUrl.Replace("\\", "/"),
            posList,
            listMst_ParamContractElement = paramElements.Select(p => new { p.ParamContractCode, p.ParamContractName, p.ParamContractType, p.ParamContractDes }),
            mode = "view"
        };

        var userSigListObj = sigUsers.Select(u => new
        {
            u.PartyCode,
            u.UserCodeSysSign,
            u.UserCodeSign,
            u.UserNameSign,
            u.UserEmail
        }).ToList();

        return new PdfMultiPageVm
        {
            ContractCode = cc,
            BatchGuid = bg,
            CurrentPdfDataIdx = currentPdfDataIdx,
            FileUrl = fileUrl.Replace("\\", "/"),
            ContractStatus = statusStr,
            Contract = selectedContract,
            TBody = tbody,
            Contracts = contracts,
            ParamElements = paramElements,
            PdfElements = pdfConfigs,
            SigUsers = sigUsers,
            BatchRows = batchRows,
            PdfSettingsJson = JsonSerializer.Serialize(pdfInitObj),
            SysUserSigListJson = JsonSerializer.Serialize(userSigListObj)
        };
    }

    public async Task<(bool ok, string msg, ContractPdfMultiRow? data)> UpsertPdfMultiRowAsync(PdfMultiRowInput input, bool partial)
    {
        var cc = input.ContractCode?.Trim() ?? "";
        if (string.IsNullOrEmpty(cc))
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Mã hợp đồng (ContractCode) là bắt buộc.", null);

        var contract = await db.Contracts.FirstOrDefaultAsync(x => x.Code == cc);
        if (contract == null)
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy hợp đồng '{cc}'.", null);

        var bg = string.IsNullOrWhiteSpace(input.BatchGuid) ? (contract.BatchGuid ?? "BATCH-DEMO-W5") : input.BatchGuid.Trim();
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        // Cập nhật ContractTBodyRecord nếu có truyền file path / spec / body
        if (input.ContractFilePath != null || input.ContractFileName != null || input.ContractFileSpec != null || input.FlagIsFilePath.HasValue || input.TContractBody != null || input.FlagContractAvailable.HasValue)
        {
            if (input.ContractFilePath != null && string.IsNullOrWhiteSpace(input.ContractFilePath) && (input.FlagContractAvailable ?? true))
                return (false, $"{ErrCode.Contract_Contract_UpdateFilePath}: Đường dẫn file hợp đồng không được trống.", null);

            var tbody = await db.ContractTBodyRecords.FirstOrDefaultAsync(x => x.ContractCode == cc);
            if (tbody == null)
            {
                tbody = new ContractTBodyRecord { ContractCode = cc };
                db.ContractTBodyRecords.Add(tbody);
            }
            if (input.ContractFileName != null) tbody.ContractFileName = input.ContractFileName.Trim();
            if (input.ContractFilePath != null) tbody.ContractFilePath = input.ContractFilePath.Trim();
            if (input.ContractFileSpec != null) tbody.ContractFileSpec = input.ContractFileSpec;
            if (input.FlagIsFilePath.HasValue) tbody.FlagIsFilePath = input.FlagIsFilePath.Value;
            if (input.TContractBody != null) tbody.TContractBody = input.TContractBody;
            if (input.FlagContractAvailable.HasValue) tbody.FlagContractAvailable = input.FlagContractAvailable.Value;
            tbody.LogLUDTimeUTC = now;
            tbody.LogLUBy = actor;
        }

        ContractPdfMultiRow? row = null;
        if (input.Id.HasValue && input.Id.Value > 0)
            row = await db.ContractPdfMultiRows.FirstOrDefaultAsync(x => x.Id == input.Id.Value);
        else if (input.RowIdx.HasValue)
            row = await db.ContractPdfMultiRows.FirstOrDefaultAsync(x => x.BatchGuid == bg && x.ContractCode == cc && x.RowIdx == input.RowIdx.Value);

        if (row == null && partial && input.Id.HasValue && input.Id.Value > 0)
            return (false, $"{ErrCode.Contract_ContractParty_CheckDB_OrganNotFound}: Không tìm thấy dòng lô PDF Id={input.Id.Value}.", null);

        if (row == null)
        {
            var nextIdx = input.RowIdx ?? (await db.ContractPdfMultiRows.Where(x => x.BatchGuid == bg && x.ContractCode == cc).CountAsync());
            var jsonParams = NormalizeParamsJson(input.ParamsJson);
            row = new ContractPdfMultiRow
            {
                BatchGuid = bg,
                ContractCode = cc,
                RowIdx = nextIdx,
                CustomerCodeSys = input.CustomerCodeSys?.Trim() ?? "",
                PartyCode = string.IsNullOrWhiteSpace(input.PartyCode) ? "PARTY_B" : input.PartyCode.Trim().ToUpperInvariant(),
                UserNameSign = input.UserNameSign?.Trim() ?? "",
                UserEmail = input.UserEmail?.Trim(),
                ParamsJson = jsonParams,
                FlagActive = input.FlagActive ?? true,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.ContractPdfMultiRows.Add(row);
        }
        else
        {
            if (input.CustomerCodeSys != null) row.CustomerCodeSys = input.CustomerCodeSys.Trim();
            if (input.PartyCode != null) row.PartyCode = input.PartyCode.Trim().ToUpperInvariant();
            if (input.UserNameSign != null) row.UserNameSign = input.UserNameSign.Trim();
            if (input.UserEmail != null) row.UserEmail = input.UserEmail.Trim();
            if (input.ParamsJson != null) row.ParamsJson = NormalizeParamsJson(input.ParamsJson);
            if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
            row.LogLUDTimeUTC = now;
            row.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return (true, "Đã lưu dòng dữ liệu PDF Multi thành công.", row);
    }

    public async Task<(bool ok, string msg, ContractElementPdfConfig? data)> SavePdfElementConfigAsync(PdfElementConfigInput input, bool partial)
    {
        var cc = input.ContractCode?.Trim() ?? "";
        var eid = input.ElementID?.Trim() ?? "";
        if (string.IsNullOrEmpty(cc))
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Mã hợp đồng (ContractCode) là bắt buộc.", null);
        if (string.IsNullOrEmpty(eid))
            return (false, $"{ErrCode.Contract_ContractElementX_IsNullElementType}: ElementID không được trống.", null);
        if (!await db.Contracts.AnyAsync(x => x.Code == cc))
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy hợp đồng '{cc}'.", null);

        var existing = await db.ContractElementPdfConfigs.FirstOrDefaultAsync(x => x.ContractCode == cc && x.ElementID == eid);
        if (existing == null && partial)
            return (false, $"{ErrCode.Contract_ContractElement_Confirm_Contract_ContractElementNotFound}: Không tìm thấy ô ký/tham số '{eid}' trên hợp đồng '{cc}'.", null);

        if (input.ElementType != null && !ValidElementTypes.Contains(input.ElementType.Trim()))
            return (false, $"{ErrCode.Contract_ContractElementX_InvalidElementType}: Loại ô ký '{input.ElementType}' không hợp lệ.", null);

        if (!string.IsNullOrWhiteSpace(input.ParamContractCode))
        {
            var pc = input.ParamContractCode.Trim();
            if (!await db.ParamContractElements.AnyAsync(x => x.ParamContractCode == pc))
                return (false, $"{ErrCode.Contract_ContractElementX_InvalidParamContractCode}: Tham số '{pc}' chưa được khai báo trong Mst_ParamContractElement.", null);
        }

        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        if (existing == null)
        {
            if (string.IsNullOrWhiteSpace(input.ElementType))
                return (false, $"{ErrCode.Contract_ContractElementX_IsNullElementType}: ElementType là bắt buộc.", null);

            existing = new ContractElementPdfConfig
            {
                ContractCode = cc,
                ElementID = eid,
                PartyCode = input.PartyCode?.Trim(),
                UserCodeSysSign = input.UserCodeSysSign?.Trim(),
                ElementType = input.ElementType.Trim().ToUpperInvariant(),
                ParamContractCode = input.ParamContractCode?.Trim(),
                PageWidth = input.PageWidth ?? 794m,
                PageHeight = input.PageHeight ?? 1123m,
                FontSize1 = input.FontSize1 ?? 12,
                FontSize2 = input.FontSize2 ?? 11,
                SignFrom = string.IsNullOrWhiteSpace(input.SignFrom) ? "WEB" : input.SignFrom.Trim(),
                ElementImageSpec = input.ElementImageSpec?.Trim(),
                ElementImageName = input.ElementImageName?.Trim(),
                FlagIsFilePath = input.FlagIsFilePath ?? false,
                ElementOpSys = input.ElementOpSys?.Trim(),
                ElementBrowser = input.ElementBrowser?.Trim(),
                ElementIP = input.ElementIP?.Trim(),
                InfoToken = input.InfoToken?.Trim(),
                ElementJson = string.IsNullOrWhiteSpace(input.ElementJson)
                    ? JsonSerializer.Serialize(new { ElementID = eid, ElementType = input.ElementType.Trim().ToUpperInvariant(), input.ParamContractCode, input.PartyCode, PageIdx = 1, ElementX = 120, ElementY = 120, ElementWidth = 180, ElementHeight = 60 })
                    : input.ElementJson.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.ContractElementPdfConfigs.Add(existing);
        }
        else
        {
            if (input.PartyCode != null) existing.PartyCode = input.PartyCode.Trim();
            if (input.UserCodeSysSign != null) existing.UserCodeSysSign = input.UserCodeSysSign.Trim();
            if (input.ElementType != null) existing.ElementType = input.ElementType.Trim().ToUpperInvariant();
            if (input.ParamContractCode != null) existing.ParamContractCode = input.ParamContractCode.Trim();
            if (input.PageWidth.HasValue) existing.PageWidth = input.PageWidth.Value;
            if (input.PageHeight.HasValue) existing.PageHeight = input.PageHeight.Value;
            if (input.FontSize1.HasValue) existing.FontSize1 = input.FontSize1.Value;
            if (input.FontSize2.HasValue) existing.FontSize2 = input.FontSize2.Value;
            if (input.SignFrom != null) existing.SignFrom = input.SignFrom.Trim();
            if (input.ElementImageSpec != null) existing.ElementImageSpec = input.ElementImageSpec.Trim();
            if (input.ElementImageName != null) existing.ElementImageName = input.ElementImageName.Trim();
            if (input.FlagIsFilePath.HasValue) existing.FlagIsFilePath = input.FlagIsFilePath.Value;
            if (input.ElementOpSys != null) existing.ElementOpSys = input.ElementOpSys.Trim();
            if (input.ElementBrowser != null) existing.ElementBrowser = input.ElementBrowser.Trim();
            if (input.ElementIP != null) existing.ElementIP = input.ElementIP.Trim();
            if (input.InfoToken != null) existing.InfoToken = input.InfoToken.Trim();
            if (input.ElementJson != null) existing.ElementJson = input.ElementJson.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return (true, $"Đã lưu cấu hình ô PDF '{eid}'.", existing);
    }

    // ── 5. Contract_Contract/Template ───────────────────────────────────
    public async Task<ContractTemplatePageVm> GetTemplatePageAsync(string? contractCode, string? elementType)
    {
        var sigsQ = db.UserSignatureTemplates.AsQueryable();
        if (!string.IsNullOrWhiteSpace(elementType))
        {
            var et = elementType.Trim().ToUpperInvariant();
            sigsQ = sigsQ.Where(x => x.ElementType == et);
        }

        var cfgsQ = db.ContractElementPdfConfigs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(contractCode))
        {
            var cc = contractCode.Trim();
            cfgsQ = cfgsQ.Where(x => x.ContractCode == cc);
        }

        return new ContractTemplatePageVm
        {
            ContractCode = contractCode?.Trim(),
            ElementType = elementType?.Trim(),
            SignatureTemplates = await sigsQ.AsNoTracking().OrderByDescending(x => x.FlagDefault).ThenBy(x => x.Id).ToListAsync(),
            ParamElements = await db.ParamContractElements.AsNoTracking().OrderBy(x => x.Id).ToListAsync(),
            ElementConfigs = await cfgsQ.AsNoTracking().OrderBy(x => x.Id).ToListAsync()
        };
    }

    public async Task<(bool ok, string msg, UserSignatureTemplate? data)> SaveSignatureTemplateAsync(SignatureTemplateInput input, bool partial)
    {
        var code = input.TemplateCode?.Trim() ?? "";
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(input.ElementType) && !ValidElementTypes.Contains(input.ElementType.Trim()))
            return (false, $"{ErrCode.Contract_ContractElementX_InvalidElementType}: Loại chữ ký '{input.ElementType}' không hợp lệ.", null);

        var existing = string.IsNullOrEmpty(code)
            ? null
            : await db.UserSignatureTemplates.FirstOrDefaultAsync(x => x.TemplateCode == code);

        if (existing == null && partial && !string.IsNullOrEmpty(code))
            return (false, $"{ErrCode.Contract_ContractElement_Confirm_Contract_ContractElementNotFound}: Không tìm thấy mẫu chữ ký '{code}'.", null);

        if (existing == null)
        {
            if (string.IsNullOrWhiteSpace(input.FullName))
                return (false, $"{ErrCode.Contract_ContractElementX_IsNullElementType}: Họ tên mẫu chữ ký không được trống.", null);

            if (string.IsNullOrEmpty(code))
                code = $"SIG-{Guid.NewGuid():N}"[..14].ToUpperInvariant();

            existing = new UserSignatureTemplate
            {
                TemplateCode = code,
                UserCode = string.IsNullOrWhiteSpace(input.UserCode) ? "admin@vinacore.vn" : input.UserCode.Trim(),
                FullName = input.FullName.Trim(),
                Position = input.Position?.Trim(),
                WorkUnit = input.WorkUnit?.Trim(),
                Email = input.Email?.Trim(),
                ElementType = string.IsNullOrWhiteSpace(input.ElementType) ? "ELECTRONIC" : input.ElementType.Trim().ToUpperInvariant(),
                SignatureImageBase64 = input.SignatureImageBase64?.Trim(),
                SignByText = string.IsNullOrWhiteSpace(input.SignByText) ? input.FullName.Trim() : input.SignByText.Trim(),
                ElementName = string.IsNullOrWhiteSpace(input.ElementName) ? "Chữ ký điện tử" : input.ElementName.Trim(),
                FlagDefault = input.FlagDefault ?? false,
                FlagActive = input.FlagActive ?? true,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.UserSignatureTemplates.Add(existing);
        }
        else
        {
            if (!partial && string.IsNullOrWhiteSpace(input.FullName))
                return (false, $"{ErrCode.Contract_ContractElementX_IsNullElementType}: Họ tên mẫu chữ ký không được trống.", null);

            if (input.UserCode != null) existing.UserCode = input.UserCode.Trim();
            if (input.FullName != null) existing.FullName = input.FullName.Trim();
            if (input.Position != null) existing.Position = input.Position.Trim();
            if (input.WorkUnit != null) existing.WorkUnit = input.WorkUnit.Trim();
            if (input.Email != null) existing.Email = input.Email.Trim();
            if (input.ElementType != null) existing.ElementType = input.ElementType.Trim().ToUpperInvariant();
            if (input.SignatureImageBase64 != null) existing.SignatureImageBase64 = input.SignatureImageBase64.Trim();
            if (input.SignByText != null) existing.SignByText = input.SignByText.Trim();
            if (input.ElementName != null) existing.ElementName = input.ElementName.Trim();
            if (input.FlagDefault.HasValue) existing.FlagDefault = input.FlagDefault.Value;
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return (true, $"Đã lưu mẫu chữ ký '{existing.TemplateCode}'.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteSignatureTemplateAsync(string templateCode)
    {
        if (string.IsNullOrWhiteSpace(templateCode))
            return (false, $"{ErrCode.Contract_ContractElement_Confirm_Contract_ContractElementNotFound}: Mã mẫu chữ ký trống.");
        var code = templateCode.Trim();
        var item = await db.UserSignatureTemplates.FirstOrDefaultAsync(x => x.TemplateCode == code);
        if (item == null)
            return (false, $"{ErrCode.Contract_ContractElement_Confirm_Contract_ContractElementNotFound}: Không tìm thấy mẫu chữ ký '{code}'.");

        db.UserSignatureTemplates.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa mẫu chữ ký '{code}'.");
    }

    public async Task<(bool ok, string msg, ParamContractElement? data)> SaveParamContractElementAsync(ParamContractElementInput input, bool partial)
    {
        var code = input.ParamContractCode?.Trim() ?? "";
        if (string.IsNullOrEmpty(code))
            return (false, $"{ErrCode.Mst_ParamContractElement_CheckDB_ParamContractCodeNotFound}: Mã tham số (ParamContractCode) không được trống.", null);

        var existing = await db.ParamContractElements.FirstOrDefaultAsync(x => x.ParamContractCode == code);
        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;

        if (existing == null && partial)
            return (false, $"{ErrCode.Mst_ParamContractElement_CheckDB_ParamContractCodeNotFound}: Không tìm thấy tham số '{code}'.", null);

        if (existing == null)
        {
            if (string.IsNullOrWhiteSpace(input.ParamContractName))
                return (false, $"{ErrCode.Contract_ContractElementX_InvalidParamContractCode}: Tên tham số không được trống.", null);

            existing = new ParamContractElement
            {
                ParamContractCode = code,
                ParamContractName = input.ParamContractName.Trim(),
                ParamContractType = string.IsNullOrWhiteSpace(input.ParamContractType) ? "TEXT" : input.ParamContractType.Trim().ToUpperInvariant(),
                ParamContractDes = input.ParamContractDes?.Trim(),
                FlagActive = input.FlagActive ?? true,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            db.ParamContractElements.Add(existing);
        }
        else
        {
            if (input.ParamContractName != null) existing.ParamContractName = input.ParamContractName.Trim();
            if (input.ParamContractType != null) existing.ParamContractType = input.ParamContractType.Trim().ToUpperInvariant();
            if (input.ParamContractDes != null) existing.ParamContractDes = input.ParamContractDes.Trim();
            if (input.FlagActive.HasValue) existing.FlagActive = input.FlagActive.Value;
            existing.LogLUDTimeUTC = now;
            existing.LogLUBy = actor;
        }

        await db.SaveChangesAsync();
        return (true, $"Đã lưu tham số ô PDF '{code}'.", existing);
    }

    // ── 6-9. Idealer Surveys ────────────────────────────────────────────
    public async Task<IdealerSurveyPageVm> GetIdealerSurveyPageAsync(string dealerCode, string? surveyId, string? contractCode, string? customerCodeSys)
    {
        var code = dealerCode.Trim().ToUpperInvariant();
        var all = await db.IdealerSurveyConfigs.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        var cfg = all.FirstOrDefault(x => x.DealerCode == code)
            ?? new IdealerSurveyConfig
            {
                DealerCode = code,
                ActionName = $"Idealer{code}Survey",
                DealerName = $"Hyundai {code}",
                SurveyDomainUrl = "http://khaosat.idealer.vn/"
            };

        var sid = (surveyId ?? "").Trim();
        var redirectUrl = BuildSafeSurveyUrl(cfg.SurveyDomainUrl, sid);
        var logs = await db.IdealerSurveyDispatchLogs
            .AsNoTracking()
            .Where(x => x.DealerCode == code)
            .OrderByDescending(x => x.Id)
            .Take(25)
            .ToListAsync();

        return new IdealerSurveyPageVm
        {
            Config = cfg,
            SurveyId = sid,
            ComputedRedirectUrl = redirectUrl,
            ContractCode = contractCode?.Trim(),
            CustomerCodeSys = customerCodeSys?.Trim(),
            AllConfigs = all,
            DispatchLogs = logs
        };
    }

    public async Task<(bool ok, string msg, IdealerSurveyConfig? data)> UpdateIdealerConfigAsync(string dealerCode, IdealerConfigPatchInput input)
    {
        var code = dealerCode.Trim().ToUpperInvariant();
        var cfg = await db.IdealerSurveyConfigs.FirstOrDefaultAsync(x => x.DealerCode == code);
        if (cfg == null)
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy cấu hình Idealer '{code}'.", null);

        if (input.SurveyDomainUrl != null)
        {
            var url = input.SurveyDomainUrl.Trim();
            if (!IsSafeHttpUrl(url))
                return (false, $"{ErrCode.Contract_Contract_UpdateFilePath}: URL domain khảo sát phải bắt đầu bằng http:// hoặc https://.", null);
            cfg.SurveyDomainUrl = url;
        }
        if (input.DealerName != null) cfg.DealerName = input.DealerName.Trim();
        if (input.FlagAutoRedirect.HasValue) cfg.FlagAutoRedirect = input.FlagAutoRedirect.Value;
        if (input.FlagActive.HasValue) cfg.FlagActive = input.FlagActive.Value;
        if (input.Description != null) cfg.Description = input.Description.Trim();
        cfg.LogLUDTimeUTC = DateTime.UtcNow;
        cfg.LogLUBy = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật cấu hình khảo sát {cfg.DealerName}.", cfg);
    }

    public async Task<(bool ok, string msg, IdealerSurveyDispatchLog? data)> RecordIdealerDispatchAsync(IdealerDispatchInput input)
    {
        var code = (input.DealerCode ?? "").Trim().ToUpperInvariant();
        var cfg = await db.IdealerSurveyConfigs.FirstOrDefaultAsync(x => x.DealerCode == code);
        if (cfg == null)
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Không tìm thấy đại lý Idealer '{code}'.", null);

        var sid = (input.SurveyId ?? "").Trim();
        if (string.IsNullOrEmpty(sid))
            return (false, $"{ErrCode.Contract_Contract_CheckDB_OrganNotFound}: Mã khảo sát (ID) là bắt buộc.", null);

        var actor = string.IsNullOrWhiteSpace(input.Actor) ? "system" : input.Actor.Trim();
        var now = DateTime.UtcNow;
        var log = new IdealerSurveyDispatchLog
        {
            DealerCode = code,
            SurveyId = sid,
            ContractCode = input.ContractCode?.Trim(),
            CustomerCodeSys = input.CustomerCodeSys?.Trim(),
            CustomerName = input.CustomerName?.Trim(),
            PhoneNo = input.PhoneNo?.Trim(),
            Email = input.Email?.Trim(),
            RedirectUrl = BuildSafeSurveyUrl(cfg.SurveyDomainUrl, sid),
            SurveyStatus = string.IsNullOrWhiteSpace(input.SurveyStatus) ? "READY" : input.SurveyStatus.Trim().ToUpperInvariant(),
            Note = input.Note?.Trim(),
            CreateBy = actor,
            CreatedAt = now,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.IdealerSurveyDispatchLogs.Add(log);
        await db.SaveChangesAsync();
        return (true, $"Đã ghi nhận liên kết khảo sát {cfg.DealerName} cho ID '{sid}'.", log);
    }

    // ── Helpers ─────────────────────────────────────────────────────────
    private static PartyRole ParsePartyRole(string? role, string partyCode)
    {
        if (!string.IsNullOrWhiteSpace(role))
        {
            var r = role.Trim().ToUpperInvariant();
            if (r == "A" || r == "PARTYA" || r == "PARTY_A") return PartyRole.PartyA;
            if (r == "WITNESS" || r == "W") return PartyRole.Witness;
        }
        return partyCode.Equals("PARTY_A", StringComparison.OrdinalIgnoreCase) ? PartyRole.PartyA : PartyRole.PartyB;
    }

    private static string PartyCodeFromLevel(int ctLevel) => ctLevel switch
    {
        3 => "PARTY_C",
        4 => "PARTY_D",
        _ => "PARTY_B"
    };

    private static string NormalizeParamsJson(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "[]";
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return doc.RootElement.GetRawText();
        }
        catch
        {
            return "[]";
        }
    }

    private static bool IsSafeHttpUrl(string url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static string BuildSafeSurveyUrl(string domain, string surveyId)
    {
        var baseUrl = IsSafeHttpUrl(domain) ? domain : "http://khaosat.idealer.vn/";
        if (!baseUrl.EndsWith('/') && !baseUrl.Contains('?'))
            baseUrl += "/";
        var sep = baseUrl.Contains('?') ? (baseUrl.EndsWith('?') || baseUrl.EndsWith('&') ? "" : "&") : "?";
        return $"{baseUrl}{sep}ID={Uri.EscapeDataString(surveyId ?? "")}";
    }

    // Hằng mã lỗi thật trích nguyên văn từ VinaContract/VinaCore.Contract.Constants/Error*.cs
    private static class ErrCode
    {
        public const string Mst_Product_CheckDB_ProductNotFound = "ErrVinaContract.Mst_Product_CheckDB_ProductNotFound";
        public const string Mst_Product_CheckDB_ProductExist = "ErrVinaContract.Mst_Product_CheckDB_ProductExist";
        public const string Mst_Product_Create_InvalidProductName = "ErrVinaContract.Mst_Product_Create_InvalidProductName";
        public const string Mst_Product_Update_InvalidProductName = "ErrVinaContract.Mst_Product_Update_InvalidProductName";

        public const string Mst_Customer_CheckDB_CustomerNotFound = "ErrVinaContract.Mst_Customer_CheckDB_CustomerNotFound";

        public const string Contract_Contract_CheckDB_OrganNotFound = "ErrVinaContract.Contract_Contract_CheckDB_OrganNotFound";
        public const string Contract_Contract_UpdateFilePath = "ErrVinaContract.Contract_Contract_UpdateFilePath";

        public const string Contract_ContractParty_CheckDB_OrganNotFound = "ErrVinaContract.Contract_ContractParty_CheckDB_OrganNotFound";
        public const string Contract_ContractParty_CheckDB_OrganExist = "ErrVinaContract.Contract_ContractParty_CheckDB_OrganExist";
        public const string Contract_ContractParty_Update = "ErrVinaContract.Contract_ContractParty_Update";
        public const string Contract_ContractParty_UpdateX = "ErrVinaContract.Contract_ContractParty_UpdateX";

        public const string Contract_ContractElement_Confirm_Contract_ContractElementNotFound = "ErrVinaContract.Contract_ContractElement_Confirm_Contract_ContractElementNotFound";
        public const string Contract_ContractElementX_IsNullElementType = "ErrVinaContract.Contract_ContractElementX_IsNullElementType";
        public const string Contract_ContractElementX_InvalidElementType = "ErrVinaContract.Contract_ContractElementX_InvalidElementType";
        public const string Contract_ContractElementX_InvalidParamContractCode = "ErrVinaContract.Contract_ContractElementX_InvalidParamContractCode";

        public const string Mst_ParamContractElement_CheckDB_ParamContractCodeNotFound = "ErrVinaContract.Mst_ParamContractElement_CheckDB_ParamContractCodeNotFound";
    }
}
