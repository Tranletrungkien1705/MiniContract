using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public class ProductSearchFilter
{
    public string? Keyword { get; set; }
    public string? ProductGrpCode { get; set; }
    public List<string>? ProductTypes { get; set; } // PRODUCT, SERVICE, COMBO
    public bool? FlagActive { get; set; }
    public Dictionary<string, string>? AttributeFilters { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 10;
}

public record ProductListRow(
    Product Product,
    int CountPrdBase,
    int SubUnitCount);

public record ProductListPage(
    List<ProductListRow> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public class ProductSubUnitInput
{
    public int? Id { get; set; }
    public string? ProductCode { get; set; }
    public string UnitCode { get; set; } = "";
    public decimal ValConvert { get; set; } = 1m;
    public decimal UPBuy { get; set; }
    public decimal UPSell { get; set; }
    public bool FlagSell { get; set; } = true;
    public bool FlagBuy { get; set; } = true;
}

public class ProductAttributeInput
{
    public string AttributeCode { get; set; } = "";
    public string AttributeValue { get; set; } = "";
}

public class ProductImageInput
{
    public int Idx { get; set; }
    public string ProductImagePath { get; set; } = "";
    public string? ProductImageName { get; set; }
    public string? ProductImageDesc { get; set; }
    public bool FlagIsImagePath { get; set; } = true;
    public bool FlagPrimaryImage { get; set; }
}

public class ProductFileInput
{
    public int Idx { get; set; }
    public string ProductFileName { get; set; } = "";
    public string ProductFilePath { get; set; } = "";
    public string? ProductFileSpec { get; set; }
    public string? ProductFileDesc { get; set; }
    public bool FlagIsFilePath { get; set; } = true;
}

public class ProductUpsertInput
{
    public string? NetworkID { get; set; }
    public string? ProductCode { get; set; }
    public string ProductLevelSys { get; set; } = "ROOTPRD";
    public string ProductCodeUser { get; set; } = "";
    public string ProductType { get; set; } = "PRODUCT";
    public string ProductGrpCode { get; set; } = "";
    public string? BrandCode { get; set; }
    public string ProductName { get; set; } = "";
    public string? ProductNameEN { get; set; }
    public string? ProductBarCode { get; set; }
    public string? UnitCode { get; set; }
    public decimal ValConvert { get; set; } = 1m;
    public bool FlagSell { get; set; } = true;
    public bool FlagBuy { get; set; } = true;
    public decimal UPBuy { get; set; }
    public decimal UPSell { get; set; }
    public string? VATRateCode { get; set; } = "10";
    public decimal QtyMinSt { get; set; }
    public decimal QtyEffSt { get; set; }
    public decimal QtyMaxSt { get; set; }
    public bool FlagSerial { get; set; }
    public bool FlagLot { get; set; }
    public bool FlagFG { get; set; }
    public string? ProductStd { get; set; }
    public string? ProductExpiry { get; set; }
    public string? ProductQuyCach { get; set; }
    public string? ProductMnfUrl { get; set; }
    public string? ProductIntro { get; set; }
    public string? ProductUserGuide { get; set; }
    public string? ProductDrawing { get; set; }
    public string? ProductOrigin { get; set; }
    public string? CustomField1 { get; set; }
    public string? CustomField2 { get; set; }
    public string? CustomField3 { get; set; }
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
    public string? Remark { get; set; }
    public bool FlagActive { get; set; } = true;
    public bool ConfirmSpecialChar { get; set; }
    public string? Actor { get; set; } = "web";
    public Dictionary<string, string>? DynamicFields { get; set; }
    public List<ProductAttributeInput>? Attributes { get; set; }
    public List<ProductSubUnitInput>? Units { get; set; }
    public List<ProductImageInput>? Images { get; set; }
    public List<ProductFileInput>? Files { get; set; }
}

public record ProductSaveResult(
    bool Ok,
    string Message,
    int? ProductId = null,
    string? ProductCode = null,
    bool RequiresSpecialCharConfirm = false);

public record ProductDetailVm(
    Product Product,
    List<Product> SubUnits,
    List<Product> SameKindProducts,
    Dictionary<string, string> DynamicFields,
    string? UnitCodeBase);

public record ProductLookupsVm(
    List<ProductTypeMaster> Types,
    List<ProductGroup> Groups,
    List<ProductBrand> Brands,
    List<VatRate> VatRates,
    List<ProductAttribute> Attributes,
    List<ProductDynamicField> DynamicFields);

public class ProductPatchInput
{
    public string? ProductCodeUser { get; set; }
    public string? ProductType { get; set; }
    public string? ProductGrpCode { get; set; }
    public string? BrandCode { get; set; }
    public string? ProductName { get; set; }
    public string? ProductNameEN { get; set; }
    public string? ProductBarCode { get; set; }
    public string? UnitCode { get; set; }
    public decimal? ValConvert { get; set; }
    public bool? FlagSell { get; set; }
    public bool? FlagBuy { get; set; }
    public decimal? UPBuy { get; set; }
    public decimal? UPSell { get; set; }
    public string? VATRateCode { get; set; }
    public decimal? QtyMinSt { get; set; }
    public decimal? QtyEffSt { get; set; }
    public decimal? QtyMaxSt { get; set; }
    public bool? FlagSerial { get; set; }
    public bool? FlagLot { get; set; }
    public bool? FlagFG { get; set; }
    public string? ProductStd { get; set; }
    public string? ProductExpiry { get; set; }
    public string? ProductQuyCach { get; set; }
    public string? ProductMnfUrl { get; set; }
    public string? ProductIntro { get; set; }
    public string? ProductUserGuide { get; set; }
    public string? ProductDrawing { get; set; }
    public string? ProductOrigin { get; set; }
    public string? CustomField1 { get; set; }
    public string? CustomField2 { get; set; }
    public string? CustomField3 { get; set; }
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
    public string? Remark { get; set; }
    public bool? FlagActive { get; set; }
    public bool ConfirmSpecialChar { get; set; }
    public string? Actor { get; set; }
    public Dictionary<string, string>? DynamicFields { get; set; }
    public List<ProductAttributeInput>? Attributes { get; set; }
    public List<ProductSubUnitInput>? Units { get; set; }
    public List<ProductImageInput>? Images { get; set; }
    public List<ProductFileInput>? Files { get; set; }
}

public class ProductBomItemInput
{
    public int ComponentProductId { get; set; }
    public string? ProductCode { get; set; }
    public decimal Qty { get; set; } = 1m;
}

public record ProductBomVm(
    Product ParentProduct,
    List<ProductBom> Items,
    decimal TotalBuyAmount,
    decimal TotalSellAmount);

public interface IProductService
{
    Task<ProductLookupsVm> GetLookupsAsync();
    Task<ProductListPage> SearchAsync(ProductSearchFilter filter);
    Task<ProductDetailVm?> GetDetailAsync(int id);
    Task<ProductSaveResult> CreateAsync(ProductUpsertInput input);
    Task<ProductSaveResult> UpdateAsync(int id, ProductUpsertInput input);
    Task<ProductSaveResult> PatchAsync(int id, ProductPatchInput patch);
    Task<(bool ok, string msg)> DeleteUnitAsync(int unitId);
    Task<(bool ok, string msg, int count)> DeleteProductsAsync(List<int> ids);
    Task<(bool ok, string msg, int count)> SetActiveProductsAsync(List<int> ids, bool active);

    // Inline modal CRUD trên ProductInformation / ProductInformation_Update
    Task<(bool ok, string msg, ProductGroup? data)> CreateGroupAsync(string name, string? parentCode);
    Task<(bool ok, string msg, ProductBrand? data)> CreateBrandAsync(string name);
    Task<(bool ok, string msg, ProductAttribute? data)> CreateAttributeAsync(string name);
    Task<(bool ok, string msg, ProductAttribute? data)> UpdateAttributeAsync(string code, string name);
    Task<(bool ok, string msg, ProductDynamicField? data)> CreateDynamicFieldAsync(string? code, string title, int controlType, int dataType);
    Task<(bool ok, string msg, ProductDynamicField? data)> UpdateDynamicFieldAsync(string code, string title, int controlType, int dataType);

    Task<byte[]> ExportCsvAsync(ProductSearchFilter filter);
    byte[] ExportTemplateCsv();

    // Wave 5 — Thành phần hàng hóa (Mst_Product/ProductIngredient.cshtml — Prd_BOM)
    Task<ProductBomVm?> GetBomAsync(int parentProductId);
    Task<(bool ok, string msg, ProductBomVm? data)> SaveBomAsync(int parentProductId, List<ProductBomItemInput> items, string actor = "web");
    Task<List<Product>> SearchBomComponentsAsync(int excludeProductId, string? keyword, string? productGrpCode = null, string? types = null);
}

public class ProductService(AppDbContext db) : IProductService
{
    private static readonly Regex SafeCodeRegex = new(@"^[A-Za-z0-9._\-]+$", RegexOptions.Compiled);
    private static readonly Regex SpecialNameRegex = new(@"[<>""';\\/*?|:!@#$%^&()=+\[\]{}]", RegexOptions.Compiled);
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase) { "PRODUCT", "SERVICE", "COMBO" };
    private static readonly Regex AllowedFileExtRegex = new(@"\.(doc|docx|xls|xlsx|ppt|pptx|pdf|gif|jpg|jpeg|png|bmp|svg|webp|mp4|webm|rar|zip|7z)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<ProductLookupsVm> GetLookupsAsync() => new(
        await db.ProductTypeMasters.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.Id).ToListAsync(),
        await db.ProductGroups.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.ProductGrpLevel).ThenBy(x => x.ProductGrpName).ToListAsync(),
        await db.ProductBrands.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.BrandName).ToListAsync(),
        (await db.VatRates.AsNoTracking().Where(x => x.FlagActive).ToListAsync()).OrderBy(x => x.VATRate).ToList(),
        await db.ProductAttributes.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.AttributeName).ToListAsync(),
        await db.ProductDynamicFields.AsNoTracking().Where(x => x.FlagActive).OrderBy(x => x.Title).ToListAsync());

    public async Task<ProductListPage> SearchAsync(ProductSearchFilter filter)
    {
        var page = Math.Max(0, filter.Page);
        var pageSize = filter.PageSize is > 0 and <= 200 ? filter.PageSize : 10;

        var query = db.Products
            .Include(p => p.Attributes)
            .Include(p => p.Images)
            .Include(p => p.Files)
            .Where(p => p.ProductLevelSys == "ROOTPRD")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var pattern = $"%{filter.Keyword.Trim()}%";
            query = query.Where(p =>
                EF.Functions.Like(p.ProductCodeUser, pattern) ||
                EF.Functions.Like(p.ProductName, pattern) ||
                (p.ProductBarCode != null && EF.Functions.Like(p.ProductBarCode, pattern)));
        }

        if (!string.IsNullOrWhiteSpace(filter.ProductGrpCode))
        {
            var grpPattern = filter.ProductGrpCode.Trim();
            query = query.Where(p => p.ProductGrpCode == grpPattern);
        }

        if (filter.ProductTypes is { Count: > 0 })
        {
            var normTypes = filter.ProductTypes
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim().ToUpperInvariant())
                .Distinct()
                .ToList();
            if (normTypes.Count > 0)
                query = query.Where(p => normTypes.Contains(p.ProductType));
        }

        if (filter.FlagActive.HasValue)
            query = query.Where(p => p.FlagActive == filter.FlagActive.Value);

        if (filter.AttributeFilters is { Count: > 0 })
        {
            foreach (var kv in filter.AttributeFilters.Where(x => !string.IsNullOrWhiteSpace(x.Key) && !string.IsNullOrWhiteSpace(x.Value)))
            {
                var code = kv.Key.Trim();
                var valPat = $"%{kv.Value.Trim()}%";
                query = query.Where(p => p.Attributes.Any(a =>
                    a.AttributeCode == code &&
                    EF.Functions.Like(a.AttributeValue, valPat)));
            }
        }

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages > 0 && page >= totalPages) page = totalPages - 1;

        var roots = await query
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var rootCodes = roots.Select(r => r.ProductCode).ToList();
        var children = rootCodes.Count == 0
            ? []
            : await db.Products
                .AsNoTracking()
                .Where(p => p.ProductCodeRoot != null && rootCodes.Contains(p.ProductCodeRoot) && p.ProductLevelSys != "ROOTPRD")
                .ToListAsync();

        var rows = roots.Select(r =>
        {
            var baseCount = children.Count(c => c.ProductCodeRoot == r.ProductCode && c.ProductLevelSys == "BASEPRD") + 1;
            var l2Count = children.Count(c => c.ProductCodeRoot == r.ProductCode && c.ProductLevelSys == "L2PRD");
            return new ProductListRow(r, baseCount, l2Count);
        }).ToList();

        return new ProductListPage(rows, page, pageSize, totalCount, totalPages);
    }

    public async Task<ProductDetailVm?> GetDetailAsync(int id)
    {
        var p = await db.Products
            .AsNoTracking()
            .Include(x => x.Images.OrderBy(i => i.Idx))
            .Include(x => x.Files.OrderBy(f => f.Idx))
            .Include(x => x.Attributes)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return null;

        var rootCode = string.IsNullOrWhiteSpace(p.ProductCodeRoot) ? p.ProductCode : p.ProductCodeRoot;
        var baseCode = string.IsNullOrWhiteSpace(p.ProductCodeBase) ? p.ProductCode : p.ProductCodeBase;

        var subUnits = (await db.Products
            .AsNoTracking()
            .Where(x => x.ProductCodeBase == baseCode && x.ProductLevelSys == "L2PRD" && x.Id != p.Id)
            .ToListAsync())
            .OrderBy(x => x.ValConvert)
            .ThenBy(x => x.Id)
            .ToList();

        var sameKind = await db.Products
            .AsNoTracking()
            .Where(x => x.ProductCodeRoot == rootCode && x.Id != p.Id)
            .OrderBy(x => x.ProductLevelSys)
            .ThenBy(x => x.Id)
            .ToListAsync();

        string? unitCodeBase = p.UnitCode;
        if (string.Equals(p.ProductLevelSys, "L2PRD", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(p.ProductCodeBase))
        {
            var basePrd = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.ProductCode == p.ProductCodeBase);
            if (basePrd != null) unitCodeBase = basePrd.UnitCode;
        }

        var dyn = ParseDynamicFields(p.ListOfPrdDynamicFieldValue);
        return new ProductDetailVm(p, subUnits, sameKind, dyn, unitCodeBase);
    }

    public async Task<ProductSaveResult> CreateAsync(ProductUpsertInput input)
    {
        var check = await ValidateProductInputAsync(input, existingId: null, existingProduct: null);
        if (!check.Ok) return check;

        var pType = input.ProductType.Trim().ToUpperInvariant();
        var codeUser = input.ProductCodeUser.Trim();
        var prodCode = string.IsNullOrWhiteSpace(input.ProductCode)
            ? await NextUniqueProductCodeAsync()
            : input.ProductCode.Trim();

        var typeMaster = await db.ProductTypeMasters.FirstOrDefaultAsync(x => x.ProductType == pType);
        var grp = await db.ProductGroups.FirstOrDefaultAsync(x => x.ProductGrpCode == input.ProductGrpCode.Trim());
        var brand = !string.IsNullOrWhiteSpace(input.BrandCode)
            ? await db.ProductBrands.FirstOrDefaultAsync(x => x.BrandCode == input.BrandCode.Trim())
            : null;
        var vat = !string.IsNullOrWhiteSpace(input.VATRateCode)
            ? await db.VatRates.FirstOrDefaultAsync(x => x.VATRateCode == input.VATRateCode.Trim())
            : null;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var entity = new Product
            {
                NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET01" : input.NetworkID.Trim(),
                ProductCode = prodCode,
                ProductLevelSys = string.IsNullOrWhiteSpace(input.ProductLevelSys) ? "ROOTPRD" : input.ProductLevelSys.Trim().ToUpperInvariant(),
                ProductCodeUser = codeUser,
                ProductCodeRoot = prodCode,
                ProductCodeBase = prodCode,
                ProductDelType = "ROOTPRD",
                ProductType = pType,
                ProductTypeName = typeMaster?.ProductTypeName ?? ProductTypeLabel(pType),
                ProductGrpCode = input.ProductGrpCode.Trim(),
                ProductGrpName = grp?.ProductGrpName ?? input.ProductGrpCode.Trim(),
                BrandCode = string.IsNullOrWhiteSpace(input.BrandCode) ? null : input.BrandCode.Trim(),
                BrandName = brand?.BrandName,
                ProductName = input.ProductName.Trim(),
                ProductNameEN = input.ProductNameEN?.Trim(),
                ProductBarCode = input.ProductBarCode?.Trim(),
                UnitCode = input.UnitCode?.Trim(),
                ValConvert = input.ValConvert <= 0 ? 1m : input.ValConvert,
                FlagSell = input.FlagSell,
                FlagBuy = input.FlagBuy,
                UPBuy = input.UPBuy,
                UPSell = input.UPSell,
                VATRateCode = vat?.VATRateCode ?? input.VATRateCode?.Trim() ?? "10",
                VATRate = vat?.VATRate ?? 0m,
                QtyMinSt = input.QtyMinSt,
                QtyEffSt = input.QtyEffSt,
                QtyMaxSt = input.QtyMaxSt,
                FlagSerial = input.FlagSerial,
                FlagLot = input.FlagLot,
                FlagFG = input.FlagFG,
                ProductStd = input.ProductStd?.Trim(),
                ProductExpiry = input.ProductExpiry?.Trim(),
                ProductQuyCach = input.ProductQuyCach?.Trim(),
                ProductMnfUrl = input.ProductMnfUrl?.Trim(),
                ProductIntro = input.ProductIntro?.Trim(),
                ProductUserGuide = input.ProductUserGuide?.Trim(),
                ProductDrawing = input.ProductDrawing?.Trim(),
                ProductOrigin = input.ProductOrigin?.Trim(),
                CustomField1 = input.CustomField1?.Trim(),
                CustomField2 = input.CustomField2?.Trim(),
                CustomField3 = input.CustomField3?.Trim(),
                CustomField4 = input.CustomField4?.Trim(),
                CustomField5 = input.CustomField5?.Trim(),
                ListOfPrdDynamicFieldValue = SerializeDynamicFields(input.DynamicFields),
                Remark = input.Remark?.Trim(),
                FlagActive = input.FlagActive,
                CodeGuid = Guid.NewGuid().ToString("N"),
                CreateBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim(),
                CreatedAt = DateTime.Now
            };

            await AttachCollectionsAsync(entity, input);
            db.Products.Add(entity);
            await db.SaveChangesAsync();

            // Tạo các đơn vị quy đổi L2PRD gắn cùng ProductCodeRoot & ProductCodeBase
            if (input.Units is { Count: > 0 } && !string.Equals(pType, "COMBO", StringComparison.OrdinalIgnoreCase))
            {
                int uIdx = 1;
                foreach (var u in input.Units.Where(x => !string.IsNullOrWhiteSpace(x.UnitCode)))
                {
                    var subCode = $"{prodCode}-L2-{uIdx++}";
                    db.Products.Add(new Product
                    {
                        NetworkID = entity.NetworkID,
                        ProductCode = subCode,
                        ProductCodeRoot = entity.ProductCode,
                        ProductCodeBase = entity.ProductCode,
                        ProductLevelSys = "L2PRD",
                        ProductDelType = "L2PRD",
                        ProductCodeUser = $"{entity.ProductCodeUser}-{SanitizeCodeSuffix(u.UnitCode)}",
                        ProductName = $"{entity.ProductName} ({u.UnitCode.Trim()})",
                        ProductType = entity.ProductType,
                        ProductTypeName = entity.ProductTypeName,
                        ProductGrpCode = entity.ProductGrpCode,
                        ProductGrpName = entity.ProductGrpName,
                        BrandCode = entity.BrandCode,
                        BrandName = entity.BrandName,
                        UnitCode = u.UnitCode.Trim(),
                        ValConvert = u.ValConvert <= 0 ? 1m : u.ValConvert,
                        UPBuy = u.UPBuy,
                        UPSell = u.UPSell,
                        VATRateCode = entity.VATRateCode,
                        VATRate = entity.VATRate,
                        FlagSell = u.FlagSell,
                        FlagBuy = u.FlagBuy,
                        FlagActive = entity.FlagActive,
                        CreateBy = entity.CreateBy,
                        CreatedAt = DateTime.Now
                    });
                }
                await db.SaveChangesAsync();
            }

            await tx.CommitAsync();
            return new(true, $"Đã tạo hàng hóa '{entity.ProductCodeUser}' thành công.", entity.Id, entity.ProductCode);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<ProductSaveResult> UpdateAsync(int id, ProductUpsertInput input)
    {
        var entity = await db.Products
            .Include(x => x.Images)
            .Include(x => x.Files)
            .Include(x => x.Attributes)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) return new(false, "Không tìm thấy hàng hóa.");

        var check = await ValidateProductInputAsync(input, existingId: id, existingProduct: entity);
        if (!check.Ok) return check;

        bool isL2 = string.Equals(entity.ProductLevelSys, "L2PRD", StringComparison.OrdinalIgnoreCase);

        // Guard canonical: ProductInformation_Update.cshtml:130 — không đổi ProductType khi cập nhật
        if (!string.IsNullOrWhiteSpace(input.ProductType) &&
            !string.Equals(input.ProductType.Trim(), entity.ProductType, StringComparison.OrdinalIgnoreCase))
            return new(false, "Không được thay đổi Loại hàng (ProductType) khi cập nhật hàng hóa.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            entity.ProductCodeUser = input.ProductCodeUser.Trim();
            entity.ProductName = input.ProductName.Trim();
            entity.ProductNameEN = input.ProductNameEN?.Trim();
            entity.ProductBarCode = input.ProductBarCode?.Trim();

            if (!isL2)
            {
                var grp = await db.ProductGroups.FirstOrDefaultAsync(x => x.ProductGrpCode == input.ProductGrpCode.Trim());
                var brand = !string.IsNullOrWhiteSpace(input.BrandCode)
                    ? await db.ProductBrands.FirstOrDefaultAsync(x => x.BrandCode == input.BrandCode.Trim())
                    : null;
                entity.ProductGrpCode = input.ProductGrpCode.Trim();
                entity.ProductGrpName = grp?.ProductGrpName ?? entity.ProductGrpCode;
                entity.BrandCode = string.IsNullOrWhiteSpace(input.BrandCode) ? null : input.BrandCode.Trim();
                entity.BrandName = brand?.BrandName;
                entity.UnitCode = input.UnitCode?.Trim();
                entity.ValConvert = input.ValConvert <= 0 ? 1m : input.ValConvert;
            }

            var vat = !string.IsNullOrWhiteSpace(input.VATRateCode)
                ? await db.VatRates.FirstOrDefaultAsync(x => x.VATRateCode == input.VATRateCode.Trim())
                : null;
            entity.VATRateCode = vat?.VATRateCode ?? input.VATRateCode?.Trim() ?? entity.VATRateCode;
            entity.VATRate = vat?.VATRate ?? entity.VATRate;
            entity.UPBuy = input.UPBuy;
            entity.UPSell = input.UPSell;
            entity.FlagSell = input.FlagSell;
            entity.FlagBuy = input.FlagBuy;
            entity.QtyMinSt = input.QtyMinSt;
            entity.QtyEffSt = input.QtyEffSt;
            entity.QtyMaxSt = input.QtyMaxSt;
            entity.FlagSerial = input.FlagSerial;
            entity.FlagLot = input.FlagLot;
            entity.FlagFG = input.FlagFG;
            entity.ProductStd = input.ProductStd?.Trim();
            entity.ProductExpiry = input.ProductExpiry?.Trim();
            entity.ProductQuyCach = input.ProductQuyCach?.Trim();
            entity.ProductMnfUrl = input.ProductMnfUrl?.Trim();
            entity.ProductIntro = input.ProductIntro?.Trim();
            entity.ProductUserGuide = input.ProductUserGuide?.Trim();
            entity.ProductDrawing = input.ProductDrawing?.Trim();
            entity.ProductOrigin = input.ProductOrigin?.Trim();
            entity.CustomField1 = input.CustomField1?.Trim();
            entity.CustomField2 = input.CustomField2?.Trim();
            entity.CustomField3 = input.CustomField3?.Trim();
            entity.CustomField4 = input.CustomField4?.Trim();
            entity.CustomField5 = input.CustomField5?.Trim();
            entity.Remark = input.Remark?.Trim();
            entity.FlagActive = input.FlagActive;
            entity.LUBy = string.IsNullOrWhiteSpace(input.Actor) ? "web" : input.Actor.Trim();
            entity.UpdatedAt = DateTime.Now;

            if (!isL2 && input.DynamicFields != null)
                entity.ListOfPrdDynamicFieldValue = SerializeDynamicFields(input.DynamicFields);

            // Thay thế Images, Files, Attributes theo đúng Biz LIVE Product.cs:5278-5567 (delete-then-insert)
            if (input.Images != null)
            {
                db.ProductImages.RemoveRange(entity.Images);
                entity.Images.Clear();
            }
            if (input.Files != null && !isL2)
            {
                db.ProductFiles.RemoveRange(entity.Files);
                entity.Files.Clear();
            }
            if (input.Attributes != null && !isL2)
            {
                db.ProductAttributeValues.RemoveRange(entity.Attributes);
                entity.Attributes.Clear();
            }
            await AttachCollectionsAsync(entity, input, skipAttributes: isL2, skipFiles: isL2);

            // Đồng bộ danh sách đơn vị quy đổi L2PRD (chỉ khi ROOTPRD/BASEPRD và không phải COMBO)
            if (!isL2 && input.Units != null && !string.Equals(entity.ProductType, "COMBO", StringComparison.OrdinalIgnoreCase))
            {
                var existingSubs = await db.Products
                    .Where(x => x.ProductCodeBase == entity.ProductCode && x.ProductLevelSys == "L2PRD")
                    .ToListAsync();
                var keepIds = new HashSet<int>();
                int seq = existingSubs.Count + 1;

                foreach (var u in input.Units.Where(x => !string.IsNullOrWhiteSpace(x.UnitCode)))
                {
                    var match = u.Id.HasValue ? existingSubs.FirstOrDefault(x => x.Id == u.Id.Value) : null;
                    if (match != null)
                    {
                        keepIds.Add(match.Id);
                        match.UnitCode = u.UnitCode.Trim();
                        match.UPBuy = u.UPBuy;
                        match.UPSell = u.UPSell;
                        match.FlagSell = u.FlagSell;
                        match.FlagBuy = u.FlagBuy;
                        match.ProductGrpCode = entity.ProductGrpCode;
                        match.ProductGrpName = entity.ProductGrpName;
                        match.BrandCode = entity.BrandCode;
                        match.BrandName = entity.BrandName;
                        match.UpdatedAt = DateTime.Now;
                    }
                    else
                    {
                        var subCode = $"{entity.ProductCode}-L2-{seq++}-{Random.Shared.Next(10, 99)}";
                        db.Products.Add(new Product
                        {
                            NetworkID = entity.NetworkID,
                            ProductCode = subCode,
                            ProductCodeRoot = entity.ProductCodeRoot ?? entity.ProductCode,
                            ProductCodeBase = entity.ProductCode,
                            ProductLevelSys = "L2PRD",
                            ProductDelType = "L2PRD",
                            ProductCodeUser = $"{entity.ProductCodeUser}-{SanitizeCodeSuffix(u.UnitCode)}",
                            ProductName = $"{entity.ProductName} ({u.UnitCode.Trim()})",
                            ProductType = entity.ProductType,
                            ProductTypeName = entity.ProductTypeName,
                            ProductGrpCode = entity.ProductGrpCode,
                            ProductGrpName = entity.ProductGrpName,
                            BrandCode = entity.BrandCode,
                            BrandName = entity.BrandName,
                            UnitCode = u.UnitCode.Trim(),
                            ValConvert = u.ValConvert <= 0 ? 1m : u.ValConvert,
                            UPBuy = u.UPBuy,
                            UPSell = u.UPSell,
                            VATRateCode = entity.VATRateCode,
                            VATRate = entity.VATRate,
                            FlagSell = u.FlagSell,
                            FlagBuy = u.FlagBuy,
                            FlagActive = entity.FlagActive,
                            CreateBy = entity.LUBy,
                            CreatedAt = DateTime.Now
                        });
                    }
                }

                var toDelete = existingSubs.Where(x => !keepIds.Contains(x.Id)).ToList();
                if (toDelete.Count > 0) db.Products.RemoveRange(toDelete);
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new(true, $"Đã cập nhật hàng hóa '{entity.ProductCodeUser}'.", entity.Id, entity.ProductCode);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<ProductSaveResult> PatchAsync(int id, ProductPatchInput patch)
    {
        var vm = await GetDetailAsync(id);
        if (vm == null) return new(false, "Không tìm thấy hàng hóa.");
        var e = vm.Product;
        var merged = new ProductUpsertInput
        {
            NetworkID = e.NetworkID,
            ProductCode = e.ProductCode,
            ProductLevelSys = e.ProductLevelSys,
            ProductCodeUser = patch.ProductCodeUser ?? e.ProductCodeUser,
            ProductType = patch.ProductType ?? e.ProductType,
            ProductGrpCode = patch.ProductGrpCode ?? e.ProductGrpCode,
            BrandCode = patch.BrandCode ?? e.BrandCode,
            ProductName = patch.ProductName ?? e.ProductName,
            ProductNameEN = patch.ProductNameEN ?? e.ProductNameEN,
            ProductBarCode = patch.ProductBarCode ?? e.ProductBarCode,
            UnitCode = patch.UnitCode ?? e.UnitCode,
            ValConvert = patch.ValConvert ?? e.ValConvert,
            FlagSell = patch.FlagSell ?? e.FlagSell,
            FlagBuy = patch.FlagBuy ?? e.FlagBuy,
            UPBuy = patch.UPBuy ?? e.UPBuy,
            UPSell = patch.UPSell ?? e.UPSell,
            VATRateCode = patch.VATRateCode ?? e.VATRateCode,
            QtyMinSt = patch.QtyMinSt ?? e.QtyMinSt,
            QtyEffSt = patch.QtyEffSt ?? e.QtyEffSt,
            QtyMaxSt = patch.QtyMaxSt ?? e.QtyMaxSt,
            FlagSerial = patch.FlagSerial ?? e.FlagSerial,
            FlagLot = patch.FlagLot ?? e.FlagLot,
            FlagFG = patch.FlagFG ?? e.FlagFG,
            ProductStd = patch.ProductStd ?? e.ProductStd,
            ProductExpiry = patch.ProductExpiry ?? e.ProductExpiry,
            ProductQuyCach = patch.ProductQuyCach ?? e.ProductQuyCach,
            ProductMnfUrl = patch.ProductMnfUrl ?? e.ProductMnfUrl,
            ProductIntro = patch.ProductIntro ?? e.ProductIntro,
            ProductUserGuide = patch.ProductUserGuide ?? e.ProductUserGuide,
            ProductDrawing = patch.ProductDrawing ?? e.ProductDrawing,
            ProductOrigin = patch.ProductOrigin ?? e.ProductOrigin,
            CustomField1 = patch.CustomField1 ?? e.CustomField1,
            CustomField2 = patch.CustomField2 ?? e.CustomField2,
            CustomField3 = patch.CustomField3 ?? e.CustomField3,
            CustomField4 = patch.CustomField4 ?? e.CustomField4,
            CustomField5 = patch.CustomField5 ?? e.CustomField5,
            Remark = patch.Remark ?? e.Remark,
            FlagActive = patch.FlagActive ?? e.FlagActive,
            ConfirmSpecialChar = patch.ConfirmSpecialChar,
            Actor = patch.Actor ?? "api",
            DynamicFields = patch.DynamicFields,
            Attributes = patch.Attributes,
            Units = patch.Units,
            Images = patch.Images,
            Files = patch.Files
        };
        return await UpdateAsync(id, merged);
    }

    public async Task<(bool ok, string msg)> DeleteUnitAsync(int unitId)
    {
        var unit = await db.Products.FirstOrDefaultAsync(x => x.Id == unitId);
        if (unit == null) return (false, "Không tìm thấy đơn vị hàng hóa cần xóa.");
        if (!string.Equals(unit.ProductLevelSys, "L2PRD", StringComparison.OrdinalIgnoreCase))
            return (false, "Chỉ được xóa đơn vị quy đổi (L2PRD), không thể xóa hàng hóa gốc qua thao tác này.");
        db.Products.Remove(unit);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa đơn vị '{unit.UnitCode}'.");
    }

    public async Task<(bool ok, string msg, int count)> DeleteProductsAsync(List<int> ids)
    {
        var distinct = (ids ?? []).Distinct().ToList();
        if (distinct.Count == 0) return (false, "Chưa chọn hàng hóa cần xóa.", 0);

        var targets = await db.Products.Where(x => distinct.Contains(x.Id)).ToListAsync();
        if (targets.Count == 0) return (false, "Không tìm thấy hàng hóa cần xóa.", 0);

        var rootCodes = targets.Where(x => x.ProductLevelSys == "ROOTPRD").Select(x => x.ProductCode).ToList();
        var children = rootCodes.Count == 0
            ? []
            : await db.Products.Where(x => x.ProductCodeRoot != null && rootCodes.Contains(x.ProductCodeRoot) && !distinct.Contains(x.Id)).ToListAsync();

        db.Products.RemoveRange(children);
        db.Products.RemoveRange(targets);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa {targets.Count} hàng hóa thành công!", targets.Count);
    }

    public async Task<(bool ok, string msg, int count)> SetActiveProductsAsync(List<int> ids, bool active)
    {
        var distinct = (ids ?? []).Distinct().ToList();
        if (distinct.Count == 0) return (false, "Chưa chọn hàng hóa cần cập nhật trạng thái.", 0);

        var targets = await db.Products.Where(x => distinct.Contains(x.Id)).ToListAsync();
        if (targets.Count == 0) return (false, "Không tìm thấy hàng hóa.", 0);

        var rootCodes = targets.Where(x => x.ProductLevelSys == "ROOTPRD").Select(x => x.ProductCode).ToList();
        var children = rootCodes.Count == 0
            ? []
            : await db.Products.Where(x => x.ProductCodeRoot != null && rootCodes.Contains(x.ProductCodeRoot)).ToListAsync();

        foreach (var p in targets.Concat(children).DistinctBy(x => x.Id))
        {
            p.FlagActive = active;
            p.UpdatedAt = DateTime.Now;
        }
        await db.SaveChangesAsync();
        var verb = active ? "Kinh doanh" : "Ngừng kinh doanh";
        return (true, $"{verb} {targets.Count} hàng hóa thành công!", targets.Count);
    }

    public async Task<(bool ok, string msg, ProductGroup? data)> CreateGroupAsync(string name, string? parentCode)
    {
        var clean = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(clean)) return (false, "Tên nhóm hàng không được trống.", null);
        if (SpecialNameRegex.IsMatch(clean)) return (false, "Tên nhóm hàng không được chứa ký tự đặc biệt!", null);

        int level = 0;
        if (!string.IsNullOrWhiteSpace(parentCode))
        {
            var parent = await db.ProductGroups.FirstOrDefaultAsync(x => x.ProductGrpCode == parentCode.Trim());
            if (parent == null) return (false, "Không tìm thấy nhóm hàng cha.", null);
            if (parent.ProductGrpLevel >= 2) return (false, "Hệ thống chỉ hỗ trợ tối đa 3 cấp nhóm hàng.", null);
            level = parent.ProductGrpLevel + 1;
        }

        var code = $"GRP-{SanitizeCodeSuffix(clean)}-{Random.Shared.Next(100, 999)}";
        var item = new ProductGroup
        {
            ProductGrpCode = code,
            ProductGrpCodeParent = string.IsNullOrWhiteSpace(parentCode) ? null : parentCode.Trim(),
            ProductGrpName = clean,
            ProductGrpLevel = level,
            FlagActive = true
        };
        db.ProductGroups.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm nhóm hàng '{clean}'.", item);
    }

    public async Task<(bool ok, string msg, ProductBrand? data)> CreateBrandAsync(string name)
    {
        var clean = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(clean)) return (false, "Tên nhãn hiệu không được trống.", null);
        if (SpecialNameRegex.IsMatch(clean)) return (false, "Tên nhãn hiệu không được chứa ký tự đặc biệt!", null);

        var lower = clean.ToLower();
        if (await db.ProductBrands.AnyAsync(x => x.BrandName.ToLower() == lower))
            return (false, $"Nhãn hiệu '{clean}' đã tồn tại.", null);

        var item = new ProductBrand
        {
            BrandCode = $"BR-{SanitizeCodeSuffix(clean)}-{Random.Shared.Next(10, 99)}",
            BrandName = clean,
            FlagActive = true
        };
        db.ProductBrands.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm nhãn hiệu '{clean}'.", item);
    }

    public async Task<(bool ok, string msg, ProductAttribute? data)> CreateAttributeAsync(string name)
    {
        var clean = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(clean)) return (false, "Tên thuộc tính không được trống.", null);
        if (SpecialNameRegex.IsMatch(clean)) return (false, "Tên thuộc tính không được chứa ký tự đặc biệt!", null);

        var lower = clean.ToLower();
        if (await db.ProductAttributes.AnyAsync(x => x.AttributeName.ToLower() == lower))
            return (false, $"Thuộc tính '{clean}' đã tồn tại.", null);

        var item = new ProductAttribute
        {
            AttributeCode = $"ATT_{SanitizeCodeSuffix(clean)}_{Random.Shared.Next(10, 99)}",
            AttributeName = clean,
            FlagActive = true
        };
        db.ProductAttributes.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm thuộc tính '{clean}'.", item);
    }

    public async Task<(bool ok, string msg, ProductAttribute? data)> UpdateAttributeAsync(string code, string name)
    {
        var clean = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(clean)) return (false, "Tên thuộc tính không được trống.", null);
        if (SpecialNameRegex.IsMatch(clean)) return (false, "Tên thuộc tính không được chứa ký tự đặc biệt!", null);

        var item = await db.ProductAttributes.FirstOrDefaultAsync(x => x.AttributeCode == code.Trim());
        if (item == null) return (false, "Không tìm thấy thuộc tính cần sửa.", null);

        item.AttributeName = clean;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật thuộc tính '{clean}'.", item);
    }

    public async Task<(bool ok, string msg, ProductDynamicField? data)> CreateDynamicFieldAsync(string? code, string title, int controlType, int dataType)
    {
        var cleanTitle = (title ?? "").Trim();
        if (string.IsNullOrWhiteSpace(cleanTitle)) return (false, "Tên thông tin bổ sung không được trống.", null);

        var cleanCode = string.IsNullOrWhiteSpace(code)
            ? $"DYN_{SanitizeCodeSuffix(cleanTitle)}_{Random.Shared.Next(10, 99)}"
            : code.Trim().ToUpperInvariant();

        var lower = cleanCode.ToLower();
        if (await db.ProductDynamicFields.AnyAsync(x => x.Code.ToLower() == lower))
            return (false, $"Mã thông tin '{cleanCode}' đã tồn tại.", null);

        var item = new ProductDynamicField
        {
            Code = cleanCode,
            Title = cleanTitle,
            ControlType = controlType is 0 or 1 or 3 ? controlType : 1,
            DataType = dataType is >= 1 and <= 6 ? dataType : 1,
            FlagActive = true
        };
        db.ProductDynamicFields.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm trường thông tin '{cleanTitle}'.", item);
    }

    public async Task<(bool ok, string msg, ProductDynamicField? data)> UpdateDynamicFieldAsync(string code, string title, int controlType, int dataType)
    {
        var cleanTitle = (title ?? "").Trim();
        if (string.IsNullOrWhiteSpace(cleanTitle)) return (false, "Tên thông tin bổ sung không được trống.", null);

        var item = await db.ProductDynamicFields.FirstOrDefaultAsync(x => x.Code == code.Trim());
        if (item == null) return (false, "Không tìm thấy trường thông tin cần sửa.", null);

        item.Title = cleanTitle;
        item.ControlType = controlType is 0 or 1 or 3 ? controlType : item.ControlType;
        item.DataType = dataType is >= 1 and <= 6 ? dataType : item.DataType;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật trường thông tin '{cleanTitle}'.", item);
    }

    public async Task<byte[]> ExportCsvAsync(ProductSearchFilter filter)
    {
        filter.Page = 0;
        filter.PageSize = 200;
        var data = await SearchAsync(filter);
        var sb = new StringBuilder();
        sb.AppendLine("STT,MaHang,TenHang,LoaiHang,NhomHang,NhanHieu,DonVi,DuocMua,DuocBan,GiaMua,GiaBan,VAT,TrangThai");
        int i = 1;
        foreach (var row in data.Items)
        {
            var p = row.Product;
            sb.AppendLine(string.Join(",",
                i++,
                Csv(p.ProductCodeUser),
                Csv(p.ProductName),
                Csv(p.ProductTypeName ?? p.ProductType),
                Csv(p.ProductGrpName ?? p.ProductGrpCode),
                Csv(p.BrandName ?? p.BrandCode ?? ""),
                Csv(p.UnitCode ?? ""),
                p.FlagBuy ? "Co" : "Khong",
                p.FlagSell ? "Co" : "Khong",
                p.UPBuy.ToString(System.Globalization.CultureInfo.InvariantCulture),
                p.UPSell.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Csv(p.VATRateCode ?? ""),
                p.FlagActive ? "Dang kinh doanh" : "Ngung kinh doanh"));
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public byte[] ExportTemplateCsv()
    {
        var content = "MaHang,TenHang,LoaiHang(PRODUCT|SERVICE|COMBO),MaNhomHang,MaNhanHieu,DonVi,GiaMua,GiaBan,MaVAT,TonMin,TonToiUu,TonMax,GhiChu\n" +
                      "SP-DEMO-01,San pham mau 01,PRODUCT,GRP-TB,HTC,Cai,100000,150000,10,5,20,100,Mau nhap Excel\n";
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(content)).ToArray();
    }

    // ── Helpers & Validation Guards ──────────────────────────────────
    private async Task<ProductSaveResult> ValidateProductInputAsync(ProductUpsertInput input, int? existingId, Product? existingProduct)
    {
        var pType = (input.ProductType ?? "").Trim().ToUpperInvariant();
        if (!AllowedTypes.Contains(pType))
            return new(false, "Loại hàng (ProductType) không hợp lệ — chỉ chấp nhận PRODUCT, SERVICE hoặc COMBO.");

        if (string.IsNullOrWhiteSpace(input.ProductCodeUser))
            return new(false, "Mã hàng (ProductCodeUser) không được trống.");

        var codeUser = input.ProductCodeUser.Trim();
        if (!input.ConfirmSpecialChar && !SafeCodeRegex.IsMatch(codeUser))
            return new(false, "Mã hàng chứa ký tự đặc biệt, bạn chắc chắn muốn lưu?", RequiresSpecialCharConfirm: true);

        if (string.IsNullOrWhiteSpace(input.ProductName))
            return new(false, "Tên hàng (ProductName) không được trống.");

        bool isL2 = existingProduct != null && string.Equals(existingProduct.ProductLevelSys, "L2PRD", StringComparison.OrdinalIgnoreCase);
        if (!isL2 && string.IsNullOrWhiteSpace(input.ProductGrpCode))
            return new(false, "Nhóm hàng (ProductGrpCode) không được trống.");

        var lowerCode = codeUser.ToLower();
        var dup = await db.Products.AnyAsync(x => x.Id != (existingId ?? 0) && x.ProductCodeUser.ToLower() == lowerCode);
        if (dup) return new(false, $"Mã hàng '{codeUser}' đã tồn tại trong hệ thống.");

        if (input.UPBuy < 0 || input.UPSell < 0)
            return new(false, "Giá mua và giá bán không được âm.");
        if (input.QtyMinSt < 0 || input.QtyEffSt < 0 || input.QtyMaxSt < 0)
            return new(false, "Tồn nhỏ nhất / tối ưu / lớn nhất không được âm.");
        if (input.QtyMaxSt > 0 && input.QtyMinSt > input.QtyMaxSt)
            return new(false, "Tồn nhỏ nhất (QtyMinSt) không được lớn hơn tồn lớn nhất (QtyMaxSt).");
        if (input.QtyMaxSt > 0 && input.QtyEffSt > input.QtyMaxSt)
            return new(false, "Tồn tối ưu (QtyEffSt) không được lớn hơn tồn lớn nhất (QtyMaxSt).");

        if (input.Images is { Count: > 5 })
            return new(false, "Mỗi hàng hóa chỉ hỗ trợ tối đa 5 ảnh.");

        if (input.Files != null)
        {
            var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in input.Files.Where(x => !string.IsNullOrWhiteSpace(x.ProductFileName)))
            {
                var name = f.ProductFileName.Trim();
                if (!AllowedFileExtRegex.IsMatch(name))
                    return new(false, $"File '{name}' không đúng định dạng cho phép (doc|docx|xls|xlsx|ppt|pptx|pdf|gif|jpg|jpeg|png|bmp|rar|zip|7z).");
                if (!seenFiles.Add(name))
                    return new(false, $"File: {name} đã tồn tại!");
            }
        }

        if (input.Units is { Count: > 0 })
        {
            if (string.Equals(pType, "COMBO", StringComparison.OrdinalIgnoreCase))
                return new(false, "Hàng hóa loại COMBO không hỗ trợ thêm đơn vị quy đổi.");
            var seenUnits = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(input.UnitCode)) seenUnits.Add(input.UnitCode.Trim());
            foreach (var u in input.Units.Where(x => !string.IsNullOrWhiteSpace(x.UnitCode)))
            {
                if (u.ValConvert <= 0) return new(false, $"Đơn vị '{u.UnitCode}': SL quy đổi phải lớn hơn 0.");
                if (u.UPBuy < 0 || u.UPSell < 0) return new(false, $"Đơn vị '{u.UnitCode}': Giá mua/bán không được âm.");
                if (!seenUnits.Add(u.UnitCode.Trim()))
                    return new(false, $"Trùng tên đơn vị '{u.UnitCode.Trim()}'.");
            }
        }

        return new(true, "OK");
    }

    private async Task AttachCollectionsAsync(Product entity, ProductUpsertInput input, bool skipAttributes = false, bool skipFiles = false)
    {
        if (input.Images != null)
        {
            int idx = 0;
            foreach (var img in input.Images.Where(x => !string.IsNullOrWhiteSpace(x.ProductImagePath)).Take(5))
            {
                entity.Images.Add(new ProductImage
                {
                    Idx = idx,
                    ProductCode = entity.ProductCode,
                    ProductImagePath = img.ProductImagePath.Trim(),
                    ProductImageName = string.IsNullOrWhiteSpace(img.ProductImageName) ? $"image-{idx + 1}.png" : img.ProductImageName.Trim(),
                    ProductImageDesc = img.ProductImageDesc?.Trim(),
                    FlagIsImagePath = img.FlagIsImagePath,
                    FlagPrimaryImage = idx == 0 || img.FlagPrimaryImage,
                    FlagActive = true
                });
                idx++;
            }
        }

        if (!skipFiles && input.Files != null)
        {
            int idx = 0;
            foreach (var f in input.Files.Where(x => !string.IsNullOrWhiteSpace(x.ProductFileName)))
            {
                entity.Files.Add(new ProductFile
                {
                    Idx = idx++,
                    ProductCode = entity.ProductCode,
                    ProductFileName = f.ProductFileName.Trim(),
                    ProductFilePath = string.IsNullOrWhiteSpace(f.ProductFilePath) ? $"/files/{f.ProductFileName.Trim()}" : f.ProductFilePath.Trim(),
                    ProductFileSpec = f.ProductFileSpec?.Trim(),
                    ProductFileDesc = f.ProductFileDesc?.Trim(),
                    FlagIsFilePath = f.FlagIsFilePath,
                    FlagActive = true
                });
            }
        }

        if (!skipAttributes && input.Attributes != null)
        {
            var masters = await db.ProductAttributes.AsNoTracking().ToListAsync();
            foreach (var a in input.Attributes.Where(x => !string.IsNullOrWhiteSpace(x.AttributeCode) && !string.IsNullOrWhiteSpace(x.AttributeValue)))
            {
                var code = a.AttributeCode.Trim();
                var m = masters.FirstOrDefault(x => string.Equals(x.AttributeCode, code, StringComparison.OrdinalIgnoreCase));
                entity.Attributes.Add(new ProductAttributeValue
                {
                    ProductCode = entity.ProductCode,
                    AttributeCode = m?.AttributeCode ?? code,
                    AttributeName = m?.AttributeName ?? code,
                    AttributeValue = a.AttributeValue.Trim(),
                    FlagActive = true
                });
            }
        }
    }

    private async Task<string> NextUniqueProductCodeAsync()
    {
        int seq = await db.Products.CountAsync() + 1;
        while (true)
        {
            var candidate = $"PRD-{DateTime.Now:yyyy}-{seq:D4}";
            if (!await db.Products.AnyAsync(x => x.ProductCode == candidate))
                return candidate;
            seq++;
        }
    }

    private static Dictionary<string, string> ParseDynamicFields(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? []; }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("ParseDynamicFields failed: " + ex.Message); return []; }
    }

    private static string? SerializeDynamicFields(Dictionary<string, string>? dict)
    {
        if (dict == null) return null;
        var clean = dict.Where(kv => !string.IsNullOrWhiteSpace(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key.Trim(), kv => kv.Value.Trim());
        return clean.Count == 0 ? null : JsonSerializer.Serialize(clean);
    }

    private static string ProductTypeLabel(string type) => type.ToUpperInvariant() switch
    {
        "SERVICE" => "Dịch vụ",
        "COMBO" => "Combo",
        _ => "Sản phẩm"
    };

    private static string SanitizeCodeSuffix(string input)
    {
        var sb = new StringBuilder();
        foreach (var ch in input.ToUpperInvariant())
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
        var s = sb.ToString();
        return string.IsNullOrEmpty(s) ? "ITEM" : (s.Length > 12 ? s[..12] : s);
    }

    private static string Csv(string v) => $"\"{v.Replace("\"", "\"\"")}\"";

    // ── Wave 5: Thành phần hàng hóa (Prd_BOM) ────────────────────────
    public async Task<ProductBomVm?> GetBomAsync(int parentProductId)
    {
        var parent = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == parentProductId);
        if (parent == null) return null;

        var items = await db.ProductBoms
            .AsNoTracking()
            .Where(x => x.ParentProductId == parentProductId && x.FlagActive)
            .OrderBy(x => x.Id)
            .ToListAsync();

        var totalBuy = items.Sum(x => x.Qty * x.UPBuy);
        var totalSell = items.Sum(x => x.Qty * x.UPSell);
        return new ProductBomVm(parent, items, totalBuy, totalSell);
    }

    public async Task<(bool ok, string msg, ProductBomVm? data)> SaveBomAsync(
        int parentProductId,
        List<ProductBomItemInput> items,
        string actor = "web")
    {
        var parent = await db.Products.FirstOrDefaultAsync(x => x.Id == parentProductId);
        if (parent == null) return (false, "Không tìm thấy hàng hóa cha.", null);

        var list = items ?? [];
        var seenIds = new HashSet<int>();
        var resolved = new List<(Product Comp, decimal Qty)>();

        foreach (var it in list)
        {
            if (it.Qty <= 0)
                return (false, "Số lượng thành phần BOM phải lớn hơn 0.", null);

            Product? comp = null;
            if (it.ComponentProductId > 0)
                comp = await db.Products.FirstOrDefaultAsync(x => x.Id == it.ComponentProductId);
            else if (!string.IsNullOrWhiteSpace(it.ProductCode))
            {
                var code = it.ProductCode.Trim();
                comp = await db.Products.FirstOrDefaultAsync(x => x.ProductCode == code);
            }
            if (comp == null)
                return (false, $"Không tìm thấy hàng hóa thành phần (ID={it.ComponentProductId}, Code='{it.ProductCode}').", null);

            if (comp.Id == parent.Id)
                return (false, $"Không thể thêm chính hàng hóa '{comp.ProductCodeUser}' vào thành phần của chính nó.", null);

            if (!seenIds.Add(comp.Id))
                return (false, $"Hàng hóa thành phần '{comp.ProductName}' bị trùng lặp trong danh sách BOM.", null);

            resolved.Add((comp, it.Qty));
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var oldRows = await db.ProductBoms.Where(x => x.ParentProductId == parentProductId).ToListAsync();
            db.ProductBoms.RemoveRange(oldRows);

            var cleanActor = string.IsNullOrWhiteSpace(actor) ? "web" : actor.Trim();
            foreach (var (comp, qty) in resolved)
            {
                db.ProductBoms.Add(new ProductBom
                {
                    ParentProductId = parent.Id,
                    ProductCodeParent = parent.ProductCode,
                    ComponentProductId = comp.Id,
                    ProductCode = comp.ProductCode,
                    ProductCodeUser = comp.ProductCodeUser,
                    ProductName = comp.ProductName,
                    UnitCode = comp.UnitCode,
                    Qty = qty,
                    UPBuy = comp.UPBuy,
                    UPSell = comp.UPSell,
                    FlagActive = true,
                    CreateBy = cleanActor,
                    CreatedAt = DateTime.Now,
                    LUBy = cleanActor,
                    UpdatedAt = DateTime.Now
                });
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            var vm = await GetBomAsync(parentProductId);
            return (true, $"Đã lưu {resolved.Count} thành phần BOM cho '{parent.ProductName}'.", vm);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, ex.Message, null);
        }
    }

    public async Task<List<Product>> SearchBomComponentsAsync(
        int excludeProductId,
        string? keyword,
        string? productGrpCode = null,
        string? types = null)
    {
        var query = db.Products.Where(x => x.Id != excludeProductId && x.FlagActive);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pat = $"%{keyword.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.ProductCode, pat) ||
                EF.Functions.Like(x.ProductCodeUser, pat) ||
                EF.Functions.Like(x.ProductName, pat));
        }
        if (!string.IsNullOrWhiteSpace(productGrpCode))
        {
            var g = productGrpCode.Trim();
            query = query.Where(x => x.ProductGrpCode == g);
        }
        if (!string.IsNullOrWhiteSpace(types))
        {
            var list = types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant()).ToList();
            if (list.Count > 0)
                query = query.Where(x => list.Contains(x.ProductType.ToUpper()));
        }
        return await query.AsNoTracking().OrderBy(x => x.ProductName).Take(50).ToListAsync();
    }
}
