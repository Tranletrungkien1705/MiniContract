using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Controllers;

/// <summary>
/// Bộ điều khiển Danh mục Master QContract (/api/v1/master/*) cung cấp CRUD, tìm kiếm và phân trang chuẩn
/// cho toàn bộ bảng Master (Mst_Channel, Mst_Customer, Mst_Product, Prd_BOM, Sys_User, Sys_Access,
/// Map_UserInNotifyType, Mst_NNT, Mst_ParamContractElement, ZaloCustomerInfo) dùng chung SQLite &amp; PostgreSQL.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/master")]
[Produces("application/json")]
public sealed class MasterCatalogController(AppDbContext db) : ControllerBase
{
    private static async Task<object> ToPagedResultAsync<T, TDto>(
        IQueryable<T> query,
        int page,
        int pageSize,
        Func<T, TDto> projector) where T : class
    {
        page = Math.Max(0, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var rows = await query.AsNoTracking().Skip(page * pageSize).Take(pageSize).ToListAsync();
        return new
        {
            page,
            pageSize,
            totalCount,
            totalPages,
            items = rows.Select(projector).ToList()
        };
    }

    private static string Norm(string? s) => (s ?? "").Trim();

    // ── 0. Tổng hợp số lượng bản ghi các bảng Master ─────────────────────
    [HttpGet("catalog-summary")]
    public async Task<IActionResult> CatalogSummary()
    {
        return Ok(new
        {
            channels = await db.MasterChannelItems.CountAsync(),
            contractTypes = await db.ContractTypes.CountAsync(),
            customers = await db.Customers.CountAsync(),
            finishedContractReasons = await db.FinishedContractReasons.CountAsync(),
            products = await db.Products.CountAsync(),
            productBoms = await db.PrdBoms.CountAsync(),
            orderPos = await db.OrdOrderPOs.CountAsync(),
            submissionForms = await db.SubmissionForms.CountAsync(),
            columnConfigGroups = await db.ColumnConfigGroups.CountAsync(),
            areas = await db.AreaMasters.CountAsync(),
            provinces = await db.ProvinceMasters.CountAsync(),
            districts = await db.DistrictMasters.CountAsync(),
            wards = await db.WardMasters.CountAsync(),
            customerGroups = await db.CustomerGroups.CountAsync(),
            customerSources = await db.CustomerSources.CountAsync(),
            govIdTypes = await db.GovIdTypeMasters.CountAsync(),
            sysGroups = await db.SysGroups.CountAsync(),
            sysUsers = await db.SysUsers.CountAsync(),
            sysAccess = await db.SysAccesses.CountAsync(),
            userNotifyMaps = await db.UserInNotifyTypes.CountAsync(),
            orgBranches = await db.OrgBranches.CountAsync(),
            paramElements = await db.ParamContractElements.CountAsync(),
            zaloCustomers = await db.ZaloCustomerInfos.CountAsync()
        });
    }

    // ── 1. Mst_Channel (Email / SMS / Zalo) ──────────────────────────────
    [HttpGet("channels")]
    public async Task<IActionResult> ListChannels(
        [FromQuery] string? q,
        [FromQuery] string? channelType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.MasterChannelItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(channelType))
        {
            var ct = channelType.Trim().ToUpperInvariant();
            query = query.Where(x => x.ChannelType.ToUpper() == ct);
        }
        if (flagActive.HasValue)
            query = query.Where(x => x.FlagActive == flagActive.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.ChannelCode.ToLower().Contains(kw) ||
                x.ChannelName.ToLower().Contains(kw) ||
                (x.ProviderName ?? "").ToLower().Contains(kw) ||
                (x.AccountOrSender ?? "").ToLower().Contains(kw) ||
                (x.OaIdOrBrandName ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.ChannelType).ThenBy(x => x.ChannelCode), page, pageSize, ProjectChannel));
    }

    [HttpGet("channels/{code}")]
    public async Task<IActionResult> GetChannel(string code)
    {
        var item = await db.MasterChannelItems.AsNoTracking().FirstOrDefaultAsync(x => x.ChannelCode == code);
        return item == null ? NotFound(new { error = $"Không tìm thấy kênh gửi '{code}'." }) : Ok(ProjectChannel(item));
    }

    [HttpPost("channels")]
    public async Task<IActionResult> CreateChannel([FromBody] MasterChannelDto input)
    {
        var code = Norm(input.ChannelCode).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.ChannelName))
            return BadRequest(new { error = "Cần nhập mã kênh (channelCode) và tên kênh (channelName)." });
        if (await db.MasterChannelItems.AnyAsync(x => x.ChannelCode == code))
            return BadRequest(new { error = $"Mã kênh '{code}' đã tồn tại." });

        var row = new MasterChannelItem
        {
            ChannelCode = code,
            ChannelType = string.IsNullOrWhiteSpace(input.ChannelType) ? "EMAIL" : input.ChannelType.Trim().ToUpperInvariant(),
            ChannelName = input.ChannelName.Trim(),
            ProviderName = input.ProviderName?.Trim(),
            AccountOrSender = input.AccountOrSender?.Trim(),
            FormCodeContract = input.FormCodeContract?.Trim(),
            FormCodeOTP = input.FormCodeOTP?.Trim(),
            FormCodeAccessKey = input.FormCodeAccessKey?.Trim(),
            AppIdOrApiKey = input.AppIdOrApiKey?.Trim(),
            OaIdOrBrandName = input.OaIdOrBrandName?.Trim(),
            EndpointUrl = input.EndpointUrl?.Trim(),
            FlagConnect = input.FlagConnect ?? true,
            FlagDefault = input.FlagDefault ?? false,
            FlagActive = input.FlagActive ?? true,
            Remark = input.Remark?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            LUBy = "api"
        };
        db.MasterChannelItems.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã tạo kênh gửi mới.", data = ProjectChannel(row) });
    }

    [HttpPut("channels/{code}")]
    [HttpPatch("channels/{code}")]
    public async Task<IActionResult> UpdateChannel(string code, [FromBody] MasterChannelDto input)
    {
        var row = await db.MasterChannelItems.FirstOrDefaultAsync(x => x.ChannelCode == code);
        if (row == null) return NotFound(new { error = $"Không tìm thấy kênh gửi '{code}'." });

        if (!string.IsNullOrWhiteSpace(input.ChannelType)) row.ChannelType = input.ChannelType.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.ChannelName)) row.ChannelName = input.ChannelName.Trim();
        if (input.ProviderName != null) row.ProviderName = input.ProviderName.Trim();
        if (input.AccountOrSender != null) row.AccountOrSender = input.AccountOrSender.Trim();
        if (input.FormCodeContract != null) row.FormCodeContract = input.FormCodeContract.Trim();
        if (input.FormCodeOTP != null) row.FormCodeOTP = input.FormCodeOTP.Trim();
        if (input.FormCodeAccessKey != null) row.FormCodeAccessKey = input.FormCodeAccessKey.Trim();
        if (input.AppIdOrApiKey != null) row.AppIdOrApiKey = input.AppIdOrApiKey.Trim();
        if (input.OaIdOrBrandName != null) row.OaIdOrBrandName = input.OaIdOrBrandName.Trim();
        if (input.EndpointUrl != null) row.EndpointUrl = input.EndpointUrl.Trim();
        if (input.FlagConnect.HasValue) row.FlagConnect = input.FlagConnect.Value;
        if (input.FlagDefault.HasValue) row.FlagDefault = input.FlagDefault.Value;
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        if (input.Remark != null) row.Remark = input.Remark.Trim();
        row.UpdatedAt = DateTime.UtcNow;
        row.LUBy = "api";

        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật kênh gửi.", data = ProjectChannel(row) });
    }

    [HttpDelete("channels/{code}")]
    public async Task<IActionResult> DeleteChannel(string code)
    {
        var row = await db.MasterChannelItems.FirstOrDefaultAsync(x => x.ChannelCode == code);
        if (row == null) return NotFound(new { error = $"Không tìm thấy kênh gửi '{code}'." });
        db.MasterChannelItems.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = $"Đã xóa kênh '{code}'." });
    }

    // ── 2. Mst_Customer ──────────────────────────────────────────────────
    [HttpGet("customers")]
    public async Task<IActionResult> ListCustomers(
        [FromQuery] string? q,
        [FromQuery] string? customerType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(customerType))
            query = query.Where(x => x.CustomerType == customerType.Trim());
        if (flagActive.HasValue)
            query = query.Where(x => x.FlagActive == flagActive.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.CustomerCode.ToLower().Contains(kw) ||
                x.CustomerName.ToLower().Contains(kw) ||
                (x.MST ?? "").ToLower().Contains(kw) ||
                (x.ContactEmail ?? x.CustomerEmail ?? "").ToLower().Contains(kw) ||
                (x.CustomerMobilePhone ?? x.CustomerPhoneNo ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderByDescending(x => x.Id), page, pageSize, ProjectCustomer));
    }

    [HttpGet("customers/{id:int}")]
    public async Task<IActionResult> GetCustomer(int id)
    {
        var c = await db.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return c == null ? NotFound(new { error = $"Không tìm thấy khách hàng #{id}." }) : Ok(ProjectCustomer(c));
    }

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] MasterCustomerDto input)
    {
        if (string.IsNullOrWhiteSpace(input.CustomerName))
            return BadRequest(new { error = "Cần nhập tên khách hàng (customerName)." });
        var code = string.IsNullOrWhiteSpace(input.CustomerCode)
            ? $"KH-{DateTime.UtcNow:yyyyMMddHHmmss}"
            : input.CustomerCode.Trim().ToUpperInvariant();
        if (await db.Customers.AnyAsync(x => x.CustomerCode == code))
            return BadRequest(new { error = $"Mã khách hàng '{code}' đã tồn tại." });

        var row = new Customer
        {
            NetworkID = "NET01",
            CustomerCodeSys = $"SYS-{code}",
            CustomerCode = code,
            CustomerName = input.CustomerName.Trim(),
            CustomerType = string.IsNullOrWhiteSpace(input.CustomerType) ? "TOCHUC" : input.CustomerType.Trim(),
            CustomerGrpCode = input.CustomerGrpCode?.Trim(),
            CustomerSourceCode = input.CustomerSourceCode?.Trim(),
            MST = input.Mst?.Trim(),
            TaxCode = input.Mst?.Trim(),
            CustomerMobilePhone = input.CustomerMobilePhone?.Trim(),
            CustomerPhoneNo = input.CustomerMobilePhone?.Trim(),
            ContactEmail = input.ContactEmail?.Trim(),
            CustomerEmail = input.ContactEmail?.Trim(),
            CustomerAddress = input.CustomerAddress?.Trim(),
            ProvinceCode = input.ProvinceCode?.Trim(),
            DistrictCode = input.DistrictCode?.Trim(),
            AreaCode = input.AreaCode?.Trim(),
            RepresentName = input.RepresentName?.Trim(),
            RepresentPosition = input.RepresentPosition?.Trim(),
            FlagDealer = input.FlagDealer ?? false,
            FlagEndUser = input.FlagEndUser ?? true,
            FlagActive = input.FlagActive ?? true,
            CreateBy = "api",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Customers.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thêm mới khách hàng.", data = ProjectCustomer(row) });
    }

    [HttpPut("customers/{id:int}")]
    [HttpPatch("customers/{id:int}")]
    public async Task<IActionResult> UpdateCustomer(int id, [FromBody] MasterCustomerDto input)
    {
        var row = await db.Customers.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy khách hàng #{id}." });

        if (!string.IsNullOrWhiteSpace(input.CustomerName)) row.CustomerName = input.CustomerName.Trim();
        if (!string.IsNullOrWhiteSpace(input.CustomerType)) row.CustomerType = input.CustomerType.Trim();
        if (input.CustomerGrpCode != null) row.CustomerGrpCode = input.CustomerGrpCode.Trim();
        if (input.CustomerSourceCode != null) row.CustomerSourceCode = input.CustomerSourceCode.Trim();
        if (input.Mst != null) { row.MST = input.Mst.Trim(); row.TaxCode = input.Mst.Trim(); }
        if (input.CustomerMobilePhone != null) { row.CustomerMobilePhone = input.CustomerMobilePhone.Trim(); row.CustomerPhoneNo = input.CustomerMobilePhone.Trim(); }
        if (input.ContactEmail != null) { row.ContactEmail = input.ContactEmail.Trim(); row.CustomerEmail = input.ContactEmail.Trim(); }
        if (input.CustomerAddress != null) row.CustomerAddress = input.CustomerAddress.Trim();
        if (input.ProvinceCode != null) row.ProvinceCode = input.ProvinceCode.Trim();
        if (input.DistrictCode != null) row.DistrictCode = input.DistrictCode.Trim();
        if (input.AreaCode != null) row.AreaCode = input.AreaCode.Trim();
        if (input.RepresentName != null) row.RepresentName = input.RepresentName.Trim();
        if (input.RepresentPosition != null) row.RepresentPosition = input.RepresentPosition.Trim();
        if (input.FlagDealer.HasValue) row.FlagDealer = input.FlagDealer.Value;
        if (input.FlagEndUser.HasValue) row.FlagEndUser = input.FlagEndUser.Value;
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.UpdatedAt = DateTime.UtcNow;
        row.LUBy = "api";

        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật khách hàng.", data = ProjectCustomer(row) });
    }

    [HttpDelete("customers/{id:int}")]
    public async Task<IActionResult> DeleteCustomer(int id)
    {
        var row = await db.Customers.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy khách hàng #{id}." });
        db.Customers.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = $"Đã xóa khách hàng '{row.CustomerCode}'." });
    }

    // ── 3. Mst_Product ───────────────────────────────────────────────────
    [HttpGet("products")]
    public async Task<IActionResult> ListProducts(
        [FromQuery] string? q,
        [FromQuery] string? productType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.Products
            .Include(x => x.Images)
            .Include(x => x.Files)
            .AsNoTracking();
        if (!string.IsNullOrWhiteSpace(productType))
            query = query.Where(x => x.ProductType == productType.Trim());
        if (flagActive.HasValue)
            query = query.Where(x => x.FlagActive == flagActive.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.ProductCodeUser.ToLower().Contains(kw) ||
                x.ProductCode.ToLower().Contains(kw) ||
                x.ProductName.ToLower().Contains(kw) ||
                (x.ProductGrpCode ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderByDescending(x => x.Id), page, pageSize, ProjectProduct));
    }

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> GetProduct(int id)
    {
        var p = await db.Products
            .Include(x => x.Images)
            .Include(x => x.Files)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
        return p == null ? NotFound(new { error = $"Không tìm thấy hàng hóa #{id}." }) : Ok(ProjectProduct(p));
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] MasterProductDto input)
    {
        if (string.IsNullOrWhiteSpace(input.ProductName))
            return BadRequest(new { error = "Cần nhập tên hàng hóa (productName)." });
        var codeUser = string.IsNullOrWhiteSpace(input.ProductCodeUser)
            ? $"SP-{DateTime.UtcNow:yyyyMMddHHmmss}"
            : input.ProductCodeUser.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(x => x.ProductCode == codeUser || x.ProductCodeUser == codeUser))
            return BadRequest(new { error = $"Mã hàng '{codeUser}' đã tồn tại." });

        var row = new Product
        {
            NetworkID = "NET01",
            ProductCode = codeUser,
            ProductCodeUser = codeUser,
            ProductLevelSys = "ROOTPRD",
            ProductName = input.ProductName.Trim(),
            ProductType = string.IsNullOrWhiteSpace(input.ProductType) ? "PRODUCT" : input.ProductType.Trim(),
            ProductGrpCode = string.IsNullOrWhiteSpace(input.ProductGrpCode) ? "GRP01" : input.ProductGrpCode.Trim(),
            BrandCode = input.BrandCode?.Trim(),
            UnitCode = string.IsNullOrWhiteSpace(input.UnitCode) ? "Gói" : input.UnitCode.Trim(),
            VATRateCode = string.IsNullOrWhiteSpace(input.VatRateCode) ? "10" : input.VatRateCode.Trim(),
            UPBuy = input.UpBuy ?? 0m,
            UPSell = input.UpSell ?? 0m,
            FlagBuy = input.FlagBuy ?? true,
            FlagSell = input.FlagSell ?? true,
            FlagActive = input.FlagActive ?? true,
            Remark = input.Remark?.Trim(),
            CreateBy = "api",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        if (!string.IsNullOrWhiteSpace(input.ImagePath))
        {
            row.Images.Add(new ProductImage { Idx = 0, ProductCode = row.ProductCode, ProductImagePath = input.ImagePath.Trim(), ProductImageName = "product-image.png", FlagIsImagePath = true, FlagPrimaryImage = true, FlagActive = true });
        }
        if (!string.IsNullOrWhiteSpace(input.VideoUrl))
        {
            row.Files.Add(new ProductFile { Idx = 0, ProductCode = row.ProductCode, ProductFileName = "product-video.mp4", ProductFilePath = input.VideoUrl.Trim(), ProductFileSpec = "video/mp4", FlagIsFilePath = true, FlagActive = true });
        }
        if (!string.IsNullOrWhiteSpace(input.PdfFilePath))
        {
            row.Files.Add(new ProductFile { Idx = 1, ProductCode = row.ProductCode, ProductFileName = "product-spec.pdf", ProductFilePath = input.PdfFilePath.Trim(), ProductFileSpec = "application/pdf", FlagIsFilePath = true, FlagActive = true });
        }
        db.Products.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thêm mới hàng hóa.", data = ProjectProduct(row) });
    }

    [HttpPut("products/{id:int}")]
    [HttpPatch("products/{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] MasterProductDto input)
    {
        var row = await db.Products.Include(x => x.Images).Include(x => x.Files).FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy hàng hóa #{id}." });

        if (!string.IsNullOrWhiteSpace(input.ProductName)) row.ProductName = input.ProductName.Trim();
        if (!string.IsNullOrWhiteSpace(input.ProductType)) row.ProductType = input.ProductType.Trim();
        if (!string.IsNullOrWhiteSpace(input.ProductGrpCode)) row.ProductGrpCode = input.ProductGrpCode.Trim();
        if (input.BrandCode != null) row.BrandCode = input.BrandCode.Trim();
        if (input.UnitCode != null) row.UnitCode = input.UnitCode.Trim();
        if (input.VatRateCode != null) row.VATRateCode = input.VatRateCode.Trim();
        if (input.UpBuy.HasValue) row.UPBuy = input.UpBuy.Value;
        if (input.UpSell.HasValue) row.UPSell = input.UpSell.Value;
        if (input.FlagBuy.HasValue) row.FlagBuy = input.FlagBuy.Value;
        if (input.FlagSell.HasValue) row.FlagSell = input.FlagSell.Value;
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        if (input.Remark != null) row.Remark = input.Remark.Trim();
        if (input.ImagePath != null)
        {
            db.ProductImages.RemoveRange(row.Images);
            row.Images.Clear();
            if (!string.IsNullOrWhiteSpace(input.ImagePath))
                row.Images.Add(new ProductImage { Idx = 0, ProductCode = row.ProductCode, ProductImagePath = input.ImagePath.Trim(), ProductImageName = "product-image.png", FlagIsImagePath = true, FlagPrimaryImage = true, FlagActive = true });
        }
        if (input.VideoUrl != null || input.PdfFilePath != null)
        {
            var nextVideo = input.VideoUrl ?? row.Files.FirstOrDefault(f => (f.ProductFileSpec ?? "").Contains("video", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.EndsWith(".webm", StringComparison.OrdinalIgnoreCase))?.ProductFilePath;
            var nextPdf = input.PdfFilePath ?? row.Files.FirstOrDefault(f => (f.ProductFileSpec ?? "").Contains("pdf", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))?.ProductFilePath;
            db.ProductFiles.RemoveRange(row.Files);
            row.Files.Clear();
            if (!string.IsNullOrWhiteSpace(nextVideo))
                row.Files.Add(new ProductFile { Idx = 0, ProductCode = row.ProductCode, ProductFileName = "product-video.mp4", ProductFilePath = nextVideo.Trim(), ProductFileSpec = "video/mp4", FlagIsFilePath = true, FlagActive = true });
            if (!string.IsNullOrWhiteSpace(nextPdf))
                row.Files.Add(new ProductFile { Idx = 1, ProductCode = row.ProductCode, ProductFileName = "product-spec.pdf", ProductFilePath = nextPdf.Trim(), ProductFileSpec = "application/pdf", FlagIsFilePath = true, FlagActive = true });
        }
        row.UpdatedAt = DateTime.UtcNow;
        row.LUBy = "api";

        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật hàng hóa.", data = ProjectProduct(row) });
    }

    [HttpDelete("products/{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var row = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy hàng hóa #{id}." });
        db.Products.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = $"Đã xóa hàng hóa '{row.ProductCodeUser}'." });
    }

    // ── 4. Prd_BOM (Định mức thành phần hàng hóa) ───────────────────────
    [HttpGet("product-boms")]
    public async Task<IActionResult> ListProductBoms(
        [FromQuery] string? q,
        [FromQuery] string? productCodeParent,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.PrdBoms.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(productCodeParent))
            query = query.Where(x => x.ProductCodeParent == productCodeParent.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.ProductCodeParent.ToLower().Contains(kw) ||
                x.ProductCode.ToLower().Contains(kw) ||
                (x.mp_ProductName ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.ProductCodeParent).ThenBy(x => x.ProductCode), page, pageSize, ProjectBom));
    }

    [HttpPost("product-boms")]
    public async Task<IActionResult> CreateProductBom([FromBody] MasterBomDto input)
    {
        if (string.IsNullOrWhiteSpace(input.ProductCodeParent) || string.IsNullOrWhiteSpace(input.ProductCode))
            return BadRequest(new { error = "Cần nhập mã hàng cha và mã thành phần." });
        var parent = input.ProductCodeParent.Trim();
        var child = input.ProductCode.Trim();
        if (await db.PrdBoms.AnyAsync(x => x.ProductCodeParent == parent && x.ProductCode == child))
            return BadRequest(new { error = $"Thành phần '{child}' đã tồn tại trong BOM '{parent}'." });

        var prd = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.ProductCode == child || x.ProductCodeUser == child);
        var row = new PrdBom
        {
            OrgID = "ORG01",
            OrgIDParent = "ORG01",
            NetworkID = "NET01",
            ProductCodeParent = parent,
            ProductCode = child,
            Qty = input.Qty ?? 1m,
            mp_ProductCode = prd?.ProductCode ?? child,
            mp_ProductCodeUser = prd?.ProductCodeUser ?? child,
            mp_ProductName = string.IsNullOrWhiteSpace(input.ProductName) ? (prd?.ProductName ?? child) : input.ProductName.Trim(),
            mp_UPBuy = input.MpUpBuy ?? prd?.UPBuy ?? 0m,
            mp_UPSell = input.MpUpSell ?? prd?.UPSell ?? 0m,
            FlagActive = input.FlagActive ?? true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = "api"
        };
        db.PrdBoms.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thêm thành phần BOM.", data = ProjectBom(row) });
    }

    [HttpPut("product-boms/{id:int}")]
    [HttpPatch("product-boms/{id:int}")]
    public async Task<IActionResult> UpdateProductBom(int id, [FromBody] MasterBomDto input)
    {
        var row = await db.PrdBoms.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy dòng BOM #{id}." });
        if (input.Qty.HasValue) row.Qty = input.Qty.Value;
        if (!string.IsNullOrWhiteSpace(input.ProductName)) row.mp_ProductName = input.ProductName.Trim();
        if (input.MpUpBuy.HasValue) row.mp_UPBuy = input.MpUpBuy.Value;
        if (input.MpUpSell.HasValue) row.mp_UPSell = input.MpUpSell.Value;
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật định mức BOM.", data = ProjectBom(row) });
    }

    [HttpDelete("product-boms/{id:int}")]
    public async Task<IActionResult> DeleteProductBom(int id)
    {
        var row = await db.PrdBoms.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy dòng BOM #{id}." });
        db.PrdBoms.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã xóa thành phần BOM." });
    }

    // ── 5. Sys_User ──────────────────────────────────────────────────────
    [HttpGet("sys-users")]
    public async Task<IActionResult> ListSysUsers(
        [FromQuery] string? q,
        [FromQuery] string? userType,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.SysUsers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(userType))
            query = query.Where(x => x.UserType == userType.Trim());
        if (flagActive.HasValue)
            query = query.Where(x => x.FlagActive == flagActive.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.UserCode.ToLower().Contains(kw) ||
                x.UserName.ToLower().Contains(kw) ||
                (x.EMail ?? "").ToLower().Contains(kw) ||
                (x.DepartmentName ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.UserCode), page, pageSize, ProjectSysUser));
    }

    [HttpPost("sys-users")]
    public async Task<IActionResult> CreateSysUser([FromBody] MasterSysUserDto input)
    {
        var code = Norm(input.UserCode).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.UserName))
            return BadRequest(new { error = "Cần nhập mã người dùng (userCode) và họ tên (userName)." });
        if ((input.Password ?? "").Trim().Length < 6)
            return BadRequest(new { error = "Mật khẩu khởi tạo phải có ít nhất 6 ký tự." });
        if (await db.SysUsers.AnyAsync(x => x.UserCode == code))
            return BadRequest(new { error = $"Người dùng '{code}' đã tồn tại." });

        var row = new SysUser
        {
            NetworkID = "NET01",
            UserCode = code,
            UserName = input.UserName.Trim(),
            UserPasswordHash = ContractActorAuth.HashPassword(input.Password!.Trim()),
            EMail = input.EMail?.Trim(),
            PhoneNo = input.PhoneNo?.Trim(),
            MST = input.Mst?.Trim(),
            OrganCode = input.OrganCode?.Trim(),
            DepartmentName = input.DepartmentName?.Trim(),
            Position = input.Position?.Trim(),
            UserType = string.IsNullOrWhiteSpace(input.UserType) ? "STAFF" : input.UserType.Trim(),
            FlagSysAdmin = input.FlagSysAdmin ?? false,
            FlagNNTAdmin = input.FlagNNTAdmin ?? false,
            FlagActive = input.FlagActive ?? true,
            CreateBy = "api",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.SysUsers.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã tạo tài khoản người dùng.", data = ProjectSysUser(row) });
    }

    [HttpPut("sys-users/{id:int}")]
    [HttpPatch("sys-users/{id:int}")]
    public async Task<IActionResult> UpdateSysUser(int id, [FromBody] MasterSysUserDto input)
    {
        var row = await db.SysUsers.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy người dùng #{id}." });
        if (!string.IsNullOrWhiteSpace(input.UserName)) row.UserName = input.UserName.Trim();
        if (input.EMail != null) row.EMail = input.EMail.Trim();
        if (input.PhoneNo != null) row.PhoneNo = input.PhoneNo.Trim();
        if (input.Mst != null) row.MST = input.Mst.Trim();
        if (input.OrganCode != null) row.OrganCode = input.OrganCode.Trim();
        if (input.DepartmentName != null) row.DepartmentName = input.DepartmentName.Trim();
        if (input.Position != null) row.Position = input.Position.Trim();
        if (!string.IsNullOrWhiteSpace(input.UserType)) row.UserType = input.UserType.Trim();
        if (input.FlagSysAdmin.HasValue) row.FlagSysAdmin = input.FlagSysAdmin.Value;
        if (input.FlagNNTAdmin.HasValue) row.FlagNNTAdmin = input.FlagNNTAdmin.Value;
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.UpdatedAt = DateTime.UtcNow;
        row.LUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật người dùng.", data = ProjectSysUser(row) });
    }

    [HttpDelete("sys-users/{id:int}")]
    public async Task<IActionResult> DeleteSysUser(int id)
    {
        var row = await db.SysUsers.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy người dùng #{id}." });
        db.SysUsers.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = $"Đã xóa người dùng '{row.UserCode}'." });
    }

    // ── 6. Sys_Access (Phân quyền Nhóm - Chức năng) ──────────────────────
    [HttpGet("sys-access")]
    public async Task<IActionResult> ListSysAccess(
        [FromQuery] string? q,
        [FromQuery] string? groupCode,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.SysAccesses.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(groupCode))
            query = query.Where(x => x.GroupCode == groupCode.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.GroupCode.ToLower().Contains(kw) ||
                x.ObjectCode.ToLower().Contains(kw) ||
                (x.so_ObjectName ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.GroupCode).ThenBy(x => x.ObjectCode), page, pageSize, ProjectSysAccess));
    }

    [HttpPost("sys-access")]
    public async Task<IActionResult> CreateSysAccess([FromBody] MasterSysAccessDto input)
    {
        var grp = Norm(input.GroupCode).ToUpperInvariant();
        var obj = Norm(input.ObjectCode).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(grp) || string.IsNullOrWhiteSpace(obj))
            return BadRequest(new { error = "Cần nhập mã nhóm (groupCode) và mã chức năng (objectCode)." });
        if (await db.SysAccesses.AnyAsync(x => x.GroupCode == grp && x.ObjectCode == obj))
            return BadRequest(new { error = $"Quyền '{grp} -> {obj}' đã tồn tại." });

        var sysObj = await db.SysObjects.AsNoTracking().FirstOrDefaultAsync(x => x.ObjectCode == obj);
        var row = new SysAccess
        {
            GroupCode = grp,
            ObjectCode = obj,
            so_ObjectCode = obj,
            so_ObjectName = string.IsNullOrWhiteSpace(input.ObjectName) ? (sysObj?.ObjectName ?? obj) : input.ObjectName.Trim(),
            so_ObjectType = string.IsNullOrWhiteSpace(input.ObjectType) ? (sysObj?.ObjectType ?? "MENU") : input.ObjectType.Trim(),
            so_ServiceCode = sysObj?.ServiceCode ?? "QCONTRACT",
            so_FlagActive = input.FlagActive ?? true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = "api"
        };
        db.SysAccesses.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã gán quyền chức năng.", data = ProjectSysAccess(row) });
    }

    [HttpPut("sys-access/{id:int}")]
    [HttpPatch("sys-access/{id:int}")]
    public async Task<IActionResult> UpdateSysAccess(int id, [FromBody] MasterSysAccessDto input)
    {
        var row = await db.SysAccesses.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy bản ghi phân quyền #{id}." });
        if (!string.IsNullOrWhiteSpace(input.ObjectName)) row.so_ObjectName = input.ObjectName.Trim();
        if (!string.IsNullOrWhiteSpace(input.ObjectType)) row.so_ObjectType = input.ObjectType.Trim();
        if (input.FlagActive.HasValue) row.so_FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật quyền chức năng.", data = ProjectSysAccess(row) });
    }

    [HttpDelete("sys-access/{id:int}")]
    public async Task<IActionResult> DeleteSysAccess(int id)
    {
        var row = await db.SysAccesses.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy bản ghi phân quyền #{id}." });
        db.SysAccesses.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thu hồi quyền chức năng." });
    }

    // ── 7. Map_UserInNotifyType ──────────────────────────────────────────
    [HttpGet("user-notify-maps")]
    public async Task<IActionResult> ListUserNotifyMaps(
        [FromQuery] string? q,
        [FromQuery] string? userCode,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.UserInNotifyTypes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(userCode))
            query = query.Where(x => x.UserCode == userCode.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x => x.UserCode.ToLower().Contains(kw) || x.NotifyType.ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.UserCode).ThenBy(x => x.NotifyType), page, pageSize, ProjectNotifyMap));
    }

    [HttpPost("user-notify-maps")]
    public async Task<IActionResult> CreateUserNotifyMap([FromBody] MasterUserNotifyDto input)
    {
        var user = Norm(input.UserCode);
        var nt = Norm(input.NotifyType).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(nt))
            return BadRequest(new { error = "Cần nhập userCode và notifyType." });
        if (await db.UserInNotifyTypes.AnyAsync(x => x.UserCode == user && x.NotifyType == nt))
            return BadRequest(new { error = $"Cấu hình '{user} - {nt}' đã tồn tại." });

        var row = new UserInNotifyType
        {
            UserCode = user,
            NotifyType = nt,
            FlagNotify = (input.FlagNotify ?? true) ? "1" : "0",
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = "api"
        };
        db.UserInNotifyTypes.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thêm phân quyền thông báo.", data = ProjectNotifyMap(row) });
    }

    [HttpPut("user-notify-maps/{id:int}")]
    [HttpPatch("user-notify-maps/{id:int}")]
    public async Task<IActionResult> UpdateUserNotifyMap(int id, [FromBody] MasterUserNotifyDto input)
    {
        var row = await db.UserInNotifyTypes.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy bản ghi #{id}." });
        if (input.FlagNotify.HasValue) row.FlagNotify = input.FlagNotify.Value ? "1" : "0";
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật phân quyền thông báo.", data = ProjectNotifyMap(row) });
    }

    [HttpDelete("user-notify-maps/{id:int}")]
    public async Task<IActionResult> DeleteUserNotifyMap(int id)
    {
        var row = await db.UserInNotifyTypes.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy bản ghi #{id}." });
        db.UserInNotifyTypes.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã xóa phân quyền thông báo." });
    }

    // ── 8. Mst_NNT / OrgBranches ─────────────────────────────────────────
    [HttpGet("org-branches")]
    public async Task<IActionResult> ListOrgBranches(
        [FromQuery] string? q,
        [FromQuery] bool? flagActive,
        [FromQuery] int page = 0,
        [FromQuery] int pageSize = 15)
    {
        var query = db.OrgBranches.AsNoTracking();
        if (flagActive.HasValue) query = query.Where(x => x.FlagActive == flagActive.Value);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.OrgCode.ToLower().Contains(kw) ||
                x.MST.ToLower().Contains(kw) ||
                x.NNTFullName.ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.OrgCode), page, pageSize, ProjectOrgBranch));
    }

    [HttpPost("org-branches")]
    public async Task<IActionResult> CreateOrgBranch([FromBody] MasterOrgBranchDto input)
    {
        if (string.IsNullOrWhiteSpace(input.Mst) || string.IsNullOrWhiteSpace(input.NntFullName))
            return BadRequest(new { error = "Cần nhập MST và tên đơn vị." });
        var mst = input.Mst.Trim();
        if (await db.OrgBranches.AnyAsync(x => x.MST == mst))
            return BadRequest(new { error = $"MST '{mst}' đã tồn tại." });

        var row = new OrgBranch
        {
            OrgCode = string.IsNullOrWhiteSpace(input.OrgCode) ? $"ORG-{mst}" : input.OrgCode.Trim(),
            NetworkID = "NET01",
            MST = mst,
            NNTFullName = input.NntFullName.Trim(),
            NNTAddress = input.NntAddress?.Trim() ?? "",
            PresentBy = input.PresentBy?.Trim() ?? "",
            NNTPosition = input.NntPosition?.Trim(),
            ContactName = input.ContactName?.Trim() ?? "",
            ContactEmail = input.ContactEmail?.Trim() ?? "",
            ContactPhone = input.ContactPhone?.Trim(),
            SignType = string.IsNullOrWhiteSpace(input.SignType) ? "USBTOKEN" : input.SignType.Trim(),
            CANumber = input.CaNumber?.Trim(),
            CAOrg = input.CaOrg?.Trim(),
            FlagActive = input.FlagActive ?? true,
            CreateBy = "api",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.OrgBranches.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thêm chi nhánh / đơn vị.", data = ProjectOrgBranch(row) });
    }

    [HttpPut("org-branches/{id:int}")]
    [HttpPatch("org-branches/{id:int}")]
    public async Task<IActionResult> UpdateOrgBranch(int id, [FromBody] MasterOrgBranchDto input)
    {
        var row = await db.OrgBranches.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy đơn vị #{id}." });
        if (!string.IsNullOrWhiteSpace(input.NntFullName)) row.NNTFullName = input.NntFullName.Trim();
        if (input.NntAddress != null) row.NNTAddress = input.NntAddress.Trim();
        if (input.PresentBy != null) row.PresentBy = input.PresentBy.Trim();
        if (input.NntPosition != null) row.NNTPosition = input.NntPosition.Trim();
        if (input.ContactName != null) row.ContactName = input.ContactName.Trim();
        if (input.ContactEmail != null) row.ContactEmail = input.ContactEmail.Trim();
        if (input.ContactPhone != null) row.ContactPhone = input.ContactPhone.Trim();
        if (!string.IsNullOrWhiteSpace(input.SignType)) row.SignType = input.SignType.Trim();
        if (input.CaNumber != null) row.CANumber = input.CaNumber.Trim();
        if (input.CaOrg != null) row.CAOrg = input.CaOrg.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.UpdatedAt = DateTime.UtcNow;
        row.LUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật đơn vị.", data = ProjectOrgBranch(row) });
    }

    [HttpDelete("org-branches/{id:int}")]
    public async Task<IActionResult> DeleteOrgBranch(int id)
    {
        var row = await db.OrgBranches.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy đơn vị #{id}." });
        db.OrgBranches.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = $"Đã xóa đơn vị '{row.MST}'." });
    }

    // ── 9. Mst_ParamContractElement ──────────────────────────────────────
    [HttpGet("param-elements")]
    public async Task<IActionResult> ListParamElements([FromQuery] string? q, [FromQuery] int page = 0, [FromQuery] int pageSize = 15)
    {
        var query = db.ParamContractElements.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.ParamContractCode.ToLower().Contains(kw) ||
                x.ParamContractName.ToLower().Contains(kw) ||
                (x.ParamContractDes ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.ParamContractCode), page, pageSize, ProjectParamElement));
    }

    [HttpPost("param-elements")]
    public async Task<IActionResult> CreateParamElement([FromBody] MasterParamElementDto input)
    {
        var code = Norm(input.ParamContractCode).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(input.ParamContractName))
            return BadRequest(new { error = "Cần nhập mã tham số và tên tham số." });
        if (await db.ParamContractElements.AnyAsync(x => x.ParamContractCode == code))
            return BadRequest(new { error = $"Tham số '{code}' đã tồn tại." });

        var row = new ParamContractElement
        {
            ParamContractCode = code,
            ParamContractName = input.ParamContractName.Trim(),
            ParamContractType = string.IsNullOrWhiteSpace(input.ParamContractType) ? "TEXT" : input.ParamContractType.Trim(),
            ParamContractDes = input.ParamContractDes?.Trim(),
            FlagActive = input.FlagActive ?? true,
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = "api"
        };
        db.ParamContractElements.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã tạo tham số mẫu.", data = ProjectParamElement(row) });
    }

    [HttpPut("param-elements/{code}")]
    [HttpPatch("param-elements/{code}")]
    public async Task<IActionResult> UpdateParamElement(string code, [FromBody] MasterParamElementDto input)
    {
        var row = await db.ParamContractElements.FirstOrDefaultAsync(x => x.ParamContractCode == code);
        if (row == null) return NotFound(new { error = $"Không tìm thấy tham số '{code}'." });
        if (!string.IsNullOrWhiteSpace(input.ParamContractName)) row.ParamContractName = input.ParamContractName.Trim();
        if (!string.IsNullOrWhiteSpace(input.ParamContractType)) row.ParamContractType = input.ParamContractType.Trim();
        if (input.ParamContractDes != null) row.ParamContractDes = input.ParamContractDes.Trim();
        if (input.FlagActive.HasValue) row.FlagActive = input.FlagActive.Value;
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật tham số.", data = ProjectParamElement(row) });
    }

    [HttpDelete("param-elements/{code}")]
    public async Task<IActionResult> DeleteParamElement(string code)
    {
        var row = await db.ParamContractElements.FirstOrDefaultAsync(x => x.ParamContractCode == code);
        if (row == null) return NotFound(new { error = $"Không tìm thấy tham số '{code}'." });
        db.ParamContractElements.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = $"Đã xóa tham số '{code}'." });
    }

    // ── 10. ZaloCustomerInfo (BindDataZaloCustomerInfo) ──────────────────
    [HttpGet("zalo-customers")]
    public async Task<IActionResult> ListZaloCustomers([FromQuery] string? q, [FromQuery] int page = 0, [FromQuery] int pageSize = 15)
    {
        var query = db.ZaloCustomerInfos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.user_id.ToLower().Contains(kw) ||
                x.display_name.ToLower().Contains(kw) ||
                (x.PhoneNo ?? "").ToLower().Contains(kw));
        }
        return Ok(await ToPagedResultAsync(query.OrderBy(x => x.display_name), page, pageSize, ProjectZaloCustomer));
    }

    [HttpPost("zalo-customers")]
    public async Task<IActionResult> CreateZaloCustomer([FromBody] MasterZaloCustomerDto input)
    {
        var uid = Norm(input.UserId);
        if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(input.DisplayName))
            return BadRequest(new { error = "Cần nhập user_id và display_name." });
        if (await db.ZaloCustomerInfos.AnyAsync(x => x.user_id == uid))
            return BadRequest(new { error = $"Zalo UserID '{uid}' đã tồn tại." });

        var row = new ZaloCustomerInfo
        {
            user_id = uid,
            display_name = input.DisplayName.Trim(),
            PhoneNo = input.Phone?.Trim(),
            CustomerCodeSys = input.CustomerCodeSys?.Trim(),
            LogLUDTimeUTC = DateTime.UtcNow,
            LogLUBy = "api"
        };
        db.ZaloCustomerInfos.Add(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã thêm khách hàng Zalo.", data = ProjectZaloCustomer(row) });
    }

    [HttpPut("zalo-customers/{id:int}")]
    [HttpPatch("zalo-customers/{id:int}")]
    public async Task<IActionResult> UpdateZaloCustomer(int id, [FromBody] MasterZaloCustomerDto input)
    {
        var row = await db.ZaloCustomerInfos.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy khách hàng Zalo #{id}." });
        if (!string.IsNullOrWhiteSpace(input.DisplayName)) row.display_name = input.DisplayName.Trim();
        if (input.Phone != null) row.PhoneNo = input.Phone.Trim();
        if (input.CustomerCodeSys != null) row.CustomerCodeSys = input.CustomerCodeSys?.Trim();
        row.LogLUDTimeUTC = DateTime.UtcNow;
        row.LogLUBy = "api";
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã cập nhật khách hàng Zalo.", data = ProjectZaloCustomer(row) });
    }

    [HttpDelete("zalo-customers/{id:int}")]
    public async Task<IActionResult> DeleteZaloCustomer(int id)
    {
        var row = await db.ZaloCustomerInfos.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return NotFound(new { error = $"Không tìm thấy khách hàng Zalo #{id}." });
        db.ZaloCustomerInfos.Remove(row);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, msg = "Đã xóa khách hàng Zalo." });
    }

    // ── Projections ──────────────────────────────────────────────────────
    private static object ProjectChannel(MasterChannelItem x) => new
    {
        x.Id, x.ChannelCode, x.ChannelType, x.ChannelName, x.ProviderName,
        x.AccountOrSender, x.FormCodeContract, x.FormCodeOTP, x.FormCodeAccessKey,
        x.AppIdOrApiKey, x.OaIdOrBrandName, x.EndpointUrl,
        x.FlagConnect, x.FlagDefault, x.FlagActive, x.Remark, x.UpdatedAt
    };

    private static object ProjectCustomer(Customer c) => new
    {
        c.Id, c.CustomerCode, c.CustomerName, c.CustomerType,
        c.CustomerGrpCode, c.CustomerSourceCode,
        mst = c.MST ?? c.TaxCode,
        c.CustomerMobilePhone, c.ContactEmail, c.CustomerAddress,
        c.ProvinceCode, c.DistrictCode, c.AreaCode,
        c.RepresentName, c.RepresentPosition,
        c.FlagDealer, c.FlagEndUser, c.FlagActive
    };

    private static object ProjectProduct(Product p) => new
    {
        p.Id, p.ProductCodeUser, p.ProductCode, p.ProductName,
        p.ProductType, p.ProductGrpCode, p.BrandCode,
        p.UnitCode, vatRateCode = p.VATRateCode,
        upBuy = p.UPBuy, upSell = p.UPSell,
        p.FlagBuy, p.FlagSell, p.FlagActive, p.Remark,
        imagePath = p.Images.OrderBy(i => i.Idx).Select(i => i.ProductImagePath).FirstOrDefault() ?? "",
        videoUrl = p.Files.OrderBy(f => f.Idx).Where(f => (f.ProductFileSpec ?? "").Contains("video", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.EndsWith(".webm", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.StartsWith("data:video/", StringComparison.OrdinalIgnoreCase)).Select(f => f.ProductFilePath).FirstOrDefault() ?? "",
        pdfFilePath = p.Files.OrderBy(f => f.Idx).Where(f => (f.ProductFileSpec ?? "").Contains("pdf", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || f.ProductFilePath.StartsWith("data:application/pdf", StringComparison.OrdinalIgnoreCase)).Select(f => f.ProductFilePath).FirstOrDefault() ?? ""
    };

    private static object ProjectBom(PrdBom b) => new
    {
        b.Id, b.ProductCodeParent, b.ProductCode,
        productName = b.mp_ProductName ?? b.ProductCode,
        b.Qty, mpUpBuy = b.mp_UPBuy, mpUpSell = b.mp_UPSell, b.FlagActive
    };

    private static object ProjectSysUser(SysUser u) => new
    {
        u.Id, u.UserCode, u.UserName,
        eMail = u.EMail, u.PhoneNo, mst = u.MST,
        u.OrganCode, u.DepartmentName, u.Position, u.UserType,
        u.FlagSysAdmin, u.FlagNNTAdmin, u.FlagActive
    };

    private static object ProjectSysAccess(SysAccess a) => new
    {
        a.Id, a.GroupCode, a.ObjectCode,
        objectName = a.so_ObjectName ?? a.ObjectCode,
        objectType = a.so_ObjectType ?? "MENU",
        serviceCode = a.so_ServiceCode ?? "QCONTRACT",
        flagActive = a.so_FlagActive
    };

    private static object ProjectNotifyMap(UserInNotifyType m) => new
    {
        m.Id, m.UserCode, m.NotifyType,
        flagNotify = m.FlagNotify == "1",
        flagNotifyCode = m.FlagNotify,
        m.LogLUDTimeUTC
    };

    private static object ProjectOrgBranch(OrgBranch o) => new
    {
        o.Id, o.OrgCode, mst = o.MST, nntFullName = o.NNTFullName,
        nntAddress = o.NNTAddress, o.PresentBy, nntPosition = o.NNTPosition,
        o.ContactName, o.ContactEmail, o.ContactPhone,
        o.SignType, caNumber = o.CANumber, caOrg = o.CAOrg, o.FlagActive
    };

    private static object ProjectParamElement(ParamContractElement p) => new
    {
        p.Id, p.ParamContractCode, p.ParamContractName,
        p.ParamContractType, p.ParamContractDes, p.FlagActive
    };

    private static object ProjectZaloCustomer(ZaloCustomerInfo z) => new
    {
        z.Id, userId = z.user_id, displayName = z.display_name,
        phone = z.PhoneNo, z.CustomerCodeSys, z.LogLUDTimeUTC
    };
}

public sealed record MasterChannelDto(
    string? ChannelCode, string? ChannelType, string? ChannelName, string? ProviderName,
    string? AccountOrSender, string? FormCodeContract, string? FormCodeOTP, string? FormCodeAccessKey,
    string? AppIdOrApiKey, string? OaIdOrBrandName, string? EndpointUrl,
    bool? FlagConnect, bool? FlagDefault, bool? FlagActive, string? Remark);

public sealed record MasterCustomerDto(
    string? CustomerCode, string? CustomerName, string? CustomerType,
    string? CustomerGrpCode, string? CustomerSourceCode, string? Mst,
    string? CustomerMobilePhone, string? ContactEmail, string? CustomerAddress,
    string? ProvinceCode, string? DistrictCode, string? AreaCode,
    string? RepresentName, string? RepresentPosition,
    bool? FlagDealer, bool? FlagEndUser, bool? FlagActive);

public sealed record MasterProductDto(
    string? ProductCodeUser, string? ProductName, string? ProductType,
    string? ProductGrpCode, string? BrandCode, string? UnitCode, string? VatRateCode,
    decimal? UpBuy, decimal? UpSell, bool? FlagBuy, bool? FlagSell, bool? FlagActive, string? Remark,
    string? ImagePath = null, string? VideoUrl = null, string? PdfFilePath = null);

public sealed record MasterBomDto(
    string? ProductCodeParent, string? ProductCode, string? ProductName,
    decimal? Qty, decimal? MpUpBuy, decimal? MpUpSell, bool? FlagActive);

public sealed record MasterSysUserDto(
    string? UserCode, string? UserName, string? Password, string? EMail, string? PhoneNo,
    string? Mst, string? OrganCode, string? DepartmentName, string? Position,
    string? UserType, bool? FlagSysAdmin, bool? FlagNNTAdmin, bool? FlagActive);

public sealed record MasterSysAccessDto(
    string? GroupCode, string? ObjectCode, string? ObjectName, string? ObjectType, bool? FlagActive);

public sealed record MasterUserNotifyDto(
    string? UserCode, string? NotifyType, bool? FlagNotify);

public sealed record MasterOrgBranchDto(
    string? OrgCode, string? Mst, string? NntFullName, string? NntAddress,
    string? PresentBy, string? NntPosition, string? ContactName, string? ContactEmail,
    string? ContactPhone, string? SignType, string? CaNumber, string? CaOrg, bool? FlagActive);

public sealed record MasterParamElementDto(
    string? ParamContractCode, string? ParamContractName, string? ParamContractType,
    string? ParamContractDes, bool? FlagActive);

public sealed record MasterZaloCustomerDto(
    string? UserId, string? DisplayName, string? Phone, string? CustomerCodeSys);
