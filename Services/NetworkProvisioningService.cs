using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;

namespace MiniContract.Services;

public sealed class NetworkProvisionUpsertInput
{
    public string? NetworkID { get; set; }
    public string? MST { get; set; }
    public string? TenantName { get; set; }
    public string? DealerCode { get; set; }
    public string? GovTaxID { get; set; }
    public string? ProvinceCode { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? AdminUserCode { get; set; }
    public string? AdminEmail { get; set; }
    public string? PackageCode { get; set; }
    public decimal? QuotaTotal { get; set; }
    public string? TemplateBundleCode { get; set; }
    public string? SeqPrefix { get; set; }
    public int? SeqLength { get; set; }
    public string? SigningMode { get; set; }
    public string? DefaultSignType { get; set; }
    public string? ChannelContract { get; set; }
    public string? ChannelOTP { get; set; }
    public bool? FlagCheckOTP { get; set; }
    public string? Remark { get; set; }
    public bool AutoProvision { get; set; } = true;
}

public sealed class NetworkQuotaInput
{
    public string? PackageCode { get; set; }
    public decimal? AddQuota { get; set; }
    public decimal? QuotaTotal { get; set; }
    public decimal? QuotaUsed { get; set; }
    public string? Note { get; set; }
}

public sealed class NetworkTemplateSyncInput
{
    public string? TemplateBundleCode { get; set; }
    public string? SeqPrefix { get; set; }
    public int? SeqLength { get; set; }
}

public sealed class NetworkWorkflowBootstrapInput
{
    public string? SigningMode { get; set; }
    public string? DefaultSignType { get; set; }
    public string? ChannelContract { get; set; }
    public string? ChannelOTP { get; set; }
    public bool? FlagCheckOTP { get; set; }
}

public interface INetworkProvisioningService
{
    Task<object> GetOverviewAsync();
    Task<PagedResult<NetworkTenantProvision>> SearchAsync(string? q, string? status, string? packageCode, int page, int pageSize);
    Task<NetworkTenantProvision?> GetAsync(int id);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> CreateAsync(NetworkProvisionUpsertInput input, string actor);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> UpdateAsync(int id, NetworkProvisionUpsertInput input, string actor);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> ProvisionFullAsync(int id, string actor);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> AllocateQuotaAsync(int id, NetworkQuotaInput input, string actor);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> DistributeTemplatesAsync(int id, NetworkTemplateSyncInput input, string actor);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> BootstrapWorkflowAsync(int id, NetworkWorkflowBootstrapInput input, string actor);
    Task<(bool ok, string msg, NetworkTenantProvision? data)> ToggleStatusAsync(int id, bool active, string actor);
    Task<(bool ok, string msg)> DeleteAsync(int id);
    Task<byte[]> ExportExcelAsync(string? q, string? status, string? packageCode);
    Task<byte[]> ExportPdfAsync(string? q, string? status, string? packageCode);
}

/// <summary>
/// Dịch vụ Cấp phát Tenant Network, Hạn mức Hợp đồng, Phân phối Gói Mẫu &amp; Bootstrap Ký số
/// hợp nhất nghiệp vụ 27 Controller của ToolGenNetWork vào MiniContract.
/// </summary>
public sealed class NetworkProvisioningService(AppDbContext db) : INetworkProvisioningService
{
    private static readonly (string Code, string Name, decimal DefaultQuota)[] PackageTiers =
    [
        ("STARTER-1000", "Gói Khởi nghiệp (1.000 HĐĐT)", 1000m),
        ("BUSINESS-5000", "Gói Doanh nghiệp (5.000 HĐĐT)", 5000m),
        ("ENTERPRISE-50000", "Gói Tập đoàn (50.000 HĐĐT)", 50000m)
    ];

    private static readonly (string Code, string Name, string Summary)[] TemplateBundles =
    [
        ("BUNDLE-HDDV-STD", "Gói Mẫu Dịch vụ Chuẩn (12 Điều)", "Gồm HĐDV Chuẩn, HĐ Mua bán, Bảo mật NDA & Bộ tham số ô ký"),
        ("BUNDLE-HDDV-ENT", "Gói Mẫu Dịch vụ Doanh nghiệp (11 Điều + SLA)", "Gồm HĐDV Doanh nghiệp, Bảng cước 8 cột, Phụ lục & Thông báo Email/ZNS"),
        ("BUNDLE-DAILY-DMS", "Gói Mẫu Đại lý & Phân phối Đa vùng", "Gồm HĐ Nguyên tắc Đại lý, Đơn hàng PO & Quy trình ký tuần tự"),
        ("BUNDLE-NDA-B2B", "Gói Mẫu Bảo mật & Tuân thủ Dữ liệu", "Gồm NDA Song phương, Điều khoản NĐ 13/2023 & Xác thực OTP")
    ];

    private static readonly object[] ControllerParityPillars =
    [
        new
        {
            pillar = "1. Khởi tạo Tenant & Tổ chức (Master & Tax Registry)",
            controllers = new[]
            {
                "MstNNTController", "MstNNTTypeController", "MstCustomerNNTController", "MstCustomerNNTTypeController",
                "MstDealerController", "MstDepartmentController", "MstGovTaxIDController", "MstGovIDTypeController",
                "MstProvinceController", "MstDistrictController", "MstCountryController", "MasterServerController", "OSInosController"
            }
        },
        new
        {
            pillar = "2. Hạn mức License & Thống kê Sản lượng",
            controllers = new[]
            {
                "InvoicelicenseController", "MstPaymentMethodsController", "MstVATRateController",
                "ReportController", "ReportServerController"
            }
        },
        new
        {
            pillar = "3. Phân phối Gói Mẫu & Bộ đếm Số Hợp đồng",
            controllers = new[]
            {
                "InvoiceTempGroupController", "InvoiceTempInvoiceController", "MstInvoiceTypeController",
                "SeqController", "SysSolutionController", "CommonController"
            }
        },
        new
        {
            pillar = "4. Bootstrap Luồng Ký số, Phân quyền RBAC & Kênh gửi",
            controllers = new[]
            {
                "AccountController", "SysUserController", "RptSvSysUserController", "SysGroupController",
                "SysUserInGroupController", "SysModulesController", "SysObjectController", "SysObjectInModulesController",
                "SysAccessController", "EmailController"
            }
        }
    ];

    public async Task<object> GetOverviewAsync()
    {
        var items = await db.NetworkTenantProvisions.AsNoTracking().ToListAsync();
        var totalEvents = await db.NetworkProvisionEvents.CountAsync();
        var totalQuota = items.Sum(x => x.QuotaTotal);
        var usedQuota = items.Sum(x => x.QuotaUsed);
        var remainQuota = items.Sum(x => x.QuotaRemain);

        return new
        {
            summary = new
            {
                totalNetworks = items.Count,
                activeNetworks = items.Count(x => x.ProvisionStatus == "ACTIVE"),
                queuedNetworks = items.Count(x => x.ProvisionStatus is "QUEUED" or "PROVISIONED"),
                suspendedNetworks = items.Count(x => x.ProvisionStatus == "SUSPENDED"),
                totalQuota,
                usedQuota,
                remainQuota,
                totalEvents
            },
            packages = PackageTiers.Select(p => new { p.Code, p.Name, p.DefaultQuota }),
            templateBundles = TemplateBundles.Select(t => new { t.Code, t.Name, t.Summary }),
            controllerPillars = ControllerParityPillars
        };
    }

    public async Task<PagedResult<NetworkTenantProvision>> SearchAsync(string? q, string? status, string? packageCode, int page, int pageSize)
    {
        page = Math.Max(0, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = db.NetworkTenantProvisions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.ProvisionStatus.ToUpper() == st);
        }
        if (!string.IsNullOrWhiteSpace(packageCode))
        {
            var pk = packageCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.PackageCode.ToUpper() == pk);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(x =>
                x.NetworkID.ToLower().Contains(kw) ||
                x.OrgIDSln.ToLower().Contains(kw) ||
                x.MST.ToLower().Contains(kw) ||
                x.TenantName.ToLower().Contains(kw) ||
                (x.DealerCode ?? "").ToLower().Contains(kw) ||
                (x.AdminEmail ?? "").ToLower().Contains(kw));
        }

        var total = await query.CountAsync();
        var rows = await query
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Skip(page * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<NetworkTenantProvision>(rows, total, page, pageSize);
    }

    public Task<NetworkTenantProvision?> GetAsync(int id)
        => db.NetworkTenantProvisions
            .Include(x => x.Events.OrderByDescending(e => e.ExecutedAtUtc))
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> CreateAsync(NetworkProvisionUpsertInput input, string actor)
    {
        if (string.IsNullOrWhiteSpace(input.MST) || string.IsNullOrWhiteSpace(input.TenantName))
            return (false, "Cần nhập Mã số thuế (MST) và Tên đơn vị Tenant.", null);

        var netId = string.IsNullOrWhiteSpace(input.NetworkID)
            ? $"NET-{DateTime.UtcNow:yyMMddHHmm}"
            : input.NetworkID.Trim().ToUpperInvariant();

        if (await db.NetworkTenantProvisions.AnyAsync(x => x.NetworkID == netId))
            return (false, $"NetworkID '{netId}' đã tồn tại trên hệ thống.", null);

        var pkg = string.IsNullOrWhiteSpace(input.PackageCode) ? "BUSINESS-5000" : input.PackageCode.Trim().ToUpperInvariant();
        var defaultQuota = PackageTiers.FirstOrDefault(p => p.Code == pkg).DefaultQuota;
        var quota = input.QuotaTotal.HasValue && input.QuotaTotal.Value > 0 ? input.QuotaTotal.Value : (defaultQuota > 0 ? defaultQuota : 5000m);
        var sln = GenerateBase36Sln();

        var item = new NetworkTenantProvision
        {
            NetworkID = netId,
            OrgIDSln = sln,
            MST = input.MST.Trim(),
            TenantName = input.TenantName.Trim(),
            DealerCode = string.IsNullOrWhiteSpace(input.DealerCode) ? "DL-HN01" : input.DealerCode.Trim().ToUpperInvariant(),
            GovTaxID = string.IsNullOrWhiteSpace(input.GovTaxID) ? "CQT-0100" : input.GovTaxID.Trim().ToUpperInvariant(),
            ProvinceCode = string.IsNullOrWhiteSpace(input.ProvinceCode) ? "01" : input.ProvinceCode.Trim(),
            BizFieldCode = string.IsNullOrWhiteSpace(input.BizFieldCode) ? "CNTT-DV" : input.BizFieldCode.Trim(),
            BizSizeCode = string.IsNullOrWhiteSpace(input.BizSizeCode) ? "SME" : input.BizSizeCode.Trim(),
            AdminUserCode = string.IsNullOrWhiteSpace(input.AdminUserCode) ? $"ADMIN_{sln}" : input.AdminUserCode.Trim().ToUpperInvariant(),
            AdminEmail = input.AdminEmail?.Trim(),
            PackageCode = pkg,
            QuotaTotal = quota,
            QuotaIssued = quota,
            QuotaUsed = 0m,
            QuotaRemain = quota,
            TemplateBundleCode = string.IsNullOrWhiteSpace(input.TemplateBundleCode) ? "BUNDLE-HDDV-ENT" : input.TemplateBundleCode.Trim().ToUpperInvariant(),
            SeqPrefix = string.IsNullOrWhiteSpace(input.SeqPrefix) ? $"{netId.Split('-').LastOrDefault() ?? "VC"}-2026-" : input.SeqPrefix.Trim(),
            SeqLength = input.SeqLength is >= 3 and <= 9 ? input.SeqLength.Value : 4,
            SigningMode = NormalizeSigningMode(input.SigningMode),
            DefaultSignType = NormalizeSignType(input.DefaultSignType),
            ChannelContract = string.IsNullOrWhiteSpace(input.ChannelContract) ? "EMAIL" : input.ChannelContract.Trim().ToUpperInvariant(),
            ChannelOTP = string.IsNullOrWhiteSpace(input.ChannelOTP) ? "EMAIL" : input.ChannelOTP.Trim().ToUpperInvariant(),
            FlagCheckOTP = input.FlagCheckOTP ?? true,
            FlagRBACBootstrapped = false,
            FlagTemplatesSynced = false,
            ProvisionStatus = "QUEUED",
            WSUrlAddr = $"https://tenant-{netId.ToLowerInvariant()}.contract.vinacore.vn",
            DBName = $"QContract_{netId.Replace('-', '_')}",
            Remark = input.Remark?.Trim(),
            FlagActive = true,
            CreatedBy = actor,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.NetworkTenantProvisions.Add(item);
        await db.SaveChangesAsync();

        db.NetworkProvisionEvents.Add(new NetworkProvisionEvent
        {
            NetworkProvisionId = item.Id,
            NetworkID = item.NetworkID,
            StepCode = "STEP-00-REGISTER",
            StepName = "Tiếp nhận yêu cầu khởi tạo Tenant Network",
            ControllerScope = "MstNNTController, MstDealerController",
            Status = "COMPLETED",
            Detail = $"MST={item.MST} · OrgIDSln={item.OrgIDSln} · Gói={item.PackageCode}",
            Actor = actor,
            ExecutedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        if (input.AutoProvision)
        {
            return await ProvisionFullAsync(item.Id, actor);
        }

        return (true, $"Đã tạo hồ sơ cấp phát {item.NetworkID} (trạng thái QUEUED).", item);
    }

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> UpdateAsync(int id, NetworkProvisionUpsertInput input, string actor)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy Tenant Network #{id}.", null);

        if (!string.IsNullOrWhiteSpace(input.TenantName)) item.TenantName = input.TenantName.Trim();
        if (!string.IsNullOrWhiteSpace(input.MST)) item.MST = input.MST.Trim();
        if (input.DealerCode != null) item.DealerCode = input.DealerCode.Trim().ToUpperInvariant();
        if (input.GovTaxID != null) item.GovTaxID = input.GovTaxID.Trim().ToUpperInvariant();
        if (input.ProvinceCode != null) item.ProvinceCode = input.ProvinceCode.Trim();
        if (input.AdminUserCode != null) item.AdminUserCode = input.AdminUserCode.Trim().ToUpperInvariant();
        if (input.AdminEmail != null) item.AdminEmail = input.AdminEmail.Trim();
        if (!string.IsNullOrWhiteSpace(input.PackageCode)) item.PackageCode = input.PackageCode.Trim().ToUpperInvariant();
        if (input.QuotaTotal.HasValue && input.QuotaTotal.Value > 0)
        {
            item.QuotaTotal = input.QuotaTotal.Value;
            item.QuotaIssued = input.QuotaTotal.Value;
            item.QuotaRemain = Math.Max(0, item.QuotaIssued - item.QuotaUsed);
        }
        if (!string.IsNullOrWhiteSpace(input.TemplateBundleCode)) item.TemplateBundleCode = input.TemplateBundleCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.SeqPrefix)) item.SeqPrefix = input.SeqPrefix.Trim();
        if (input.SeqLength is >= 3 and <= 9) item.SeqLength = input.SeqLength.Value;
        if (!string.IsNullOrWhiteSpace(input.SigningMode)) item.SigningMode = NormalizeSigningMode(input.SigningMode);
        if (!string.IsNullOrWhiteSpace(input.DefaultSignType)) item.DefaultSignType = NormalizeSignType(input.DefaultSignType);
        if (!string.IsNullOrWhiteSpace(input.ChannelContract)) item.ChannelContract = input.ChannelContract.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.ChannelOTP)) item.ChannelOTP = input.ChannelOTP.Trim().ToUpperInvariant();
        if (input.FlagCheckOTP.HasValue) item.FlagCheckOTP = input.FlagCheckOTP.Value;
        if (input.Remark != null) item.Remark = input.Remark.Trim();
        item.UpdatedAt = DateTime.UtcNow;

        await SyncLicenseAndBranchAsync(item, actor);
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật cấu hình Tenant {item.NetworkID}.", item);
    }

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> ProvisionFullAsync(int id, string actor)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy đơn vị thuê bao mạng #{id}.", null);

        // Không bật trạng thái Hoạt động ngay từ đầu; chỉ kích hoạt ở bước cuối B11 sau khi hoàn tất cấp phát.
        item.FlagActive = false;
        item.ProvisionStatus = "PROVISIONING";
        item.UpdatedAt = DateTime.UtcNow;
        item.QuotaRemain = Math.Max(0, item.QuotaIssued - item.QuotaUsed);

        var t1 = DateTime.UtcNow;
        await SyncLicenseAndBranchAsync(item, actor);
        var t2 = DateTime.UtcNow;
        await EnsureTemplateSeqSyncAsync(item, actor);
        var t3 = DateTime.UtcNow;
        await EnsureRbacBootstrapAsync(item, actor);
        var t4 = DateTime.UtcNow;

        // Bước cuối B11: chỉ đặt trạng thái Hoạt động sau khi toàn bộ bước khởi tạo & đồng bộ hoàn tất
        item.FlagTemplatesSynced = true;
        item.FlagRBACBootstrapped = true;
        item.FlagActive = true;
        item.ProvisionStatus = "ACTIVE";
        item.ProvisionedAt ??= t4;
        item.UpdatedAt = t4;

        db.NetworkProvisionEvents.AddRange(
            new NetworkProvisionEvent
            {
                NetworkProvisionId = item.Id,
                NetworkID = item.NetworkID,
                StepCode = "STEP-01-TENANT",
                StepName = "Khởi tạo không gian Đơn vị & Chi nhánh Mst_NNT",
                ControllerScope = "MstNNTController, MasterServerController, OSInosController",
                Status = "COMPLETED",
                Detail = $"Đồng bộ chi nhánh MST={item.MST}, DB={item.DBName}, Endpoint={item.WSUrlAddr}",
                Actor = actor,
                ExecutedAtUtc = t1
            },
            new NetworkProvisionEvent
            {
                NetworkProvisionId = item.Id,
                NetworkID = item.NetworkID,
                StepCode = "STEP-02-QUOTA",
                StepName = "Cấp phát hạn mức Hợp đồng (Invoice_license)",
                ControllerScope = "InvoicelicenseController, ReportController, ReportServerController",
                Status = "COMPLETED",
                Detail = $"Gói {item.PackageCode}: Tổng={item.QuotaTotal:N0}, Còn lại={item.QuotaRemain:N0}",
                Actor = actor,
                ExecutedAtUtc = t2
            },
            new NetworkProvisionEvent
            {
                NetworkProvisionId = item.Id,
                NetworkID = item.NetworkID,
                StepCode = "STEP-03-TEMPLATES",
                StepName = "Phân phối Gói Mẫu & Bộ đếm Số HĐ (TempGroup / Seq)",
                ControllerScope = "InvoiceTempGroupController, InvoiceTempInvoiceController, SeqController",
                Status = "COMPLETED",
                Detail = $"Gói mẫu {item.TemplateBundleCode} · Tiền tố {item.SeqPrefix} ({item.SeqLength} ký tự)",
                Actor = actor,
                ExecutedAtUtc = t3
            },
            new NetworkProvisionEvent
            {
                NetworkProvisionId = item.Id,
                NetworkID = item.NetworkID,
                StepCode = "STEP-11-ACTIVATE",
                StepName = "Kích hoạt Phân quyền RBAC & Trạng thái Hoạt động (B11)",
                ControllerScope = "SysGroupController, SysUserController, SysAccessController, EmailController",
                Status = "COMPLETED",
                Detail = $"Luồng {item.SigningMode} · CKS {item.DefaultSignType} · Kênh {item.ChannelContract}/{item.ChannelOTP} · Đã bật Hoạt động ở bước B11",
                Actor = actor,
                ExecutedAtUtc = t4
            });

        await db.SaveChangesAsync();
        return (true, $"Đã cấp phát hoàn chỉnh đơn vị {item.NetworkID} ({item.TenantName})!", item);
    }

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> AllocateQuotaAsync(int id, NetworkQuotaInput input, string actor)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy Tenant Network #{id}.", null);

        if (!string.IsNullOrWhiteSpace(input.PackageCode))
            item.PackageCode = input.PackageCode.Trim().ToUpperInvariant();

        if (input.QuotaTotal.HasValue && input.QuotaTotal.Value > 0)
        {
            item.QuotaTotal = input.QuotaTotal.Value;
            item.QuotaIssued = input.QuotaTotal.Value;
        }
        else if (input.AddQuota.HasValue && input.AddQuota.Value > 0)
        {
            item.QuotaTotal += input.AddQuota.Value;
            item.QuotaIssued += input.AddQuota.Value;
        }

        if (input.QuotaUsed.HasValue && input.QuotaUsed.Value >= 0)
            item.QuotaUsed = input.QuotaUsed.Value;

        item.QuotaRemain = Math.Max(0, item.QuotaIssued - item.QuotaUsed);
        item.UpdatedAt = DateTime.UtcNow;

        await SyncLicenseAndBranchAsync(item, actor);
        db.NetworkProvisionEvents.Add(new NetworkProvisionEvent
        {
            NetworkProvisionId = item.Id,
            NetworkID = item.NetworkID,
            StepCode = "STEP-02-QUOTA",
            StepName = "Cập nhật Hạn mức Hợp đồng (Invoice_license)",
            ControllerScope = "InvoicelicenseController, OSInosController",
            Status = "COMPLETED",
            Detail = $"Gói {item.PackageCode} · Tổng cấp {item.QuotaIssued:N0} · Đã dùng {item.QuotaUsed:N0} · Còn {item.QuotaRemain:N0}" +
                     (string.IsNullOrWhiteSpace(input.Note) ? "" : $" ({input.Note})"),
            Actor = actor,
            ExecutedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (true, $"Đã cấp hạn mức cho {item.NetworkID}: {item.QuotaRemain:N0}/{item.QuotaIssued:N0} HĐ còn lại.", item);
    }

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> DistributeTemplatesAsync(int id, NetworkTemplateSyncInput input, string actor)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy Tenant Network #{id}.", null);

        if (!string.IsNullOrWhiteSpace(input.TemplateBundleCode))
            item.TemplateBundleCode = input.TemplateBundleCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.SeqPrefix))
            item.SeqPrefix = input.SeqPrefix.Trim();
        if (input.SeqLength is >= 3 and <= 9)
            item.SeqLength = input.SeqLength.Value;

        item.FlagTemplatesSynced = true;
        item.UpdatedAt = DateTime.UtcNow;

        await EnsureTemplateSeqSyncAsync(item, actor);
        db.NetworkProvisionEvents.Add(new NetworkProvisionEvent
        {
            NetworkProvisionId = item.Id,
            NetworkID = item.NetworkID,
            StepCode = "STEP-03-TEMPLATES",
            StepName = "Phân phối Gói Mẫu & Cấu hình Sinh số Tự động",
            ControllerScope = "InvoiceTempGroupController, InvoiceTempInvoiceController, SeqController",
            Status = "COMPLETED",
            Detail = $"Đồng bộ gói {item.TemplateBundleCode} với tiền tố số {item.SeqPrefix} ({item.SeqLength} chữ số)",
            Actor = actor,
            ExecutedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (true, $"Đã phân phối gói mẫu {item.TemplateBundleCode} cho {item.NetworkID}.", item);
    }

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> BootstrapWorkflowAsync(int id, NetworkWorkflowBootstrapInput input, string actor)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy Tenant Network #{id}.", null);

        if (!string.IsNullOrWhiteSpace(input.SigningMode)) item.SigningMode = NormalizeSigningMode(input.SigningMode);
        if (!string.IsNullOrWhiteSpace(input.DefaultSignType)) item.DefaultSignType = NormalizeSignType(input.DefaultSignType);
        if (!string.IsNullOrWhiteSpace(input.ChannelContract)) item.ChannelContract = input.ChannelContract.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.ChannelOTP)) item.ChannelOTP = input.ChannelOTP.Trim().ToUpperInvariant();
        if (input.FlagCheckOTP.HasValue) item.FlagCheckOTP = input.FlagCheckOTP.Value;

        item.FlagRBACBootstrapped = true;
        if (item.ProvisionStatus == "QUEUED") item.ProvisionStatus = "ACTIVE";
        item.UpdatedAt = DateTime.UtcNow;

        await EnsureRbacBootstrapAsync(item, actor);
        db.NetworkProvisionEvents.Add(new NetworkProvisionEvent
        {
            NetworkProvisionId = item.Id,
            NetworkID = item.NetworkID,
            StepCode = "STEP-04-WORKFLOW",
            StepName = "Bootstrap Luồng ký số & Nhóm quyền RBAC",
            ControllerScope = "SysGroupController, SysUserController, SysAccessController, EmailController",
            Status = "COMPLETED",
            Detail = $"Chế độ {item.SigningMode} · Phương thức {item.DefaultSignType} · OTP={(item.FlagCheckOTP ? "BẬT" : "TẮT")} ({item.ChannelOTP})",
            Actor = actor,
            ExecutedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (true, $"Đã bootstrap luồng ký & RBAC cho {item.NetworkID}.", item);
    }

    public async Task<(bool ok, string msg, NetworkTenantProvision? data)> ToggleStatusAsync(int id, bool active, string actor)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy Tenant Network #{id}.", null);

        item.FlagActive = active;
        item.ProvisionStatus = active ? "ACTIVE" : "SUSPENDED";
        item.UpdatedAt = DateTime.UtcNow;

        db.NetworkProvisionEvents.Add(new NetworkProvisionEvent
        {
            NetworkProvisionId = item.Id,
            NetworkID = item.NetworkID,
            StepCode = active ? "STEP-ACTIVATE" : "STEP-SUSPEND",
            StepName = active ? "Kích hoạt lại Tenant Network" : "Tạm ngưng Tenant Network",
            ControllerScope = "MstNNTController, MasterServerController",
            Status = "COMPLETED",
            Detail = active ? "Đã mở lại quyền phát hành và ký hợp đồng." : "Đã tạm ngưng cấp phát mới.",
            Actor = actor,
            ExecutedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (true, active ? $"Đã kích hoạt {item.NetworkID}." : $"Đã tạm ngưng {item.NetworkID}.", item);
    }

    public async Task<(bool ok, string msg)> DeleteAsync(int id)
    {
        var item = await db.NetworkTenantProvisions.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy Tenant Network #{id}.");

        db.NetworkTenantProvisions.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hồ sơ cấp phát {item.NetworkID}.");
    }

    public async Task<byte[]> ExportExcelAsync(string? q, string? status, string? packageCode)
    {
        var page = await SearchAsync(q, status, packageCode, 0, 200);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("CapPhatTenantNetwork");
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;

        var headers = new (string Title, double Width)[]
        {
            ("STT", 7), ("NetworkID", 16), ("OrgIDSln", 12), ("MST", 15),
            ("Tên đơn vị Tenant", 34), ("Gói cước", 20), ("Tổng hạn mức", 15),
            ("Đã dùng", 13), ("Còn lại", 13), ("Gói mẫu", 20),
            ("Tiền tố số HĐ", 15), ("Luồng ký", 14), ("CKS mặc định", 14),
            ("Trạng thái", 15), ("Endpoint Tenant", 38)
        };
        ContractExportService.ApplyTealHeader(ws, headers);

        for (var i = 0; i < page.Items.Count; i++)
        {
            var x = page.Items[i];
            var r = i + 2;
            ws.Cell(r, 1).Value = i + 1;
            ws.Cell(r, 2).Value = x.NetworkID;
            ws.Cell(r, 3).Value = x.OrgIDSln;
            ws.Cell(r, 4).Value = x.MST;
            ws.Cell(r, 5).Value = x.TenantName;
            ws.Cell(r, 6).Value = x.PackageCode;
            ws.Cell(r, 7).Value = x.QuotaTotal;
            ws.Cell(r, 8).Value = x.QuotaUsed;
            ws.Cell(r, 9).Value = x.QuotaRemain;
            ws.Cell(r, 10).Value = x.TemplateBundleCode;
            ws.Cell(r, 11).Value = x.SeqPrefix;
            ws.Cell(r, 12).Value = x.SigningMode;
            ws.Cell(r, 13).Value = x.DefaultSignType;
            ws.Cell(r, 14).Value = x.ProvisionStatus;
            ws.Cell(r, 15).Value = x.WSUrlAddr ?? "";

            ws.Cell(r, 7).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 8).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 9).Style.NumberFormat.Format = "#,##0";
            ws.Cell(r, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ContractExportService.StyleDataRow(ws, r, headers.Length, i % 2 == 1);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportPdfAsync(string? q, string? status, string? packageCode)
    {
        PdfLayoutWriter.EnsureFontResolver();
        var page = await SearchAsync(q, status, packageCode, 0, 200);
        var items = page.Items;

        using var pdf = new PdfLayoutWriter(
            "QCONTRACT PRO — QUẢN TRỊ CẤP PHÁT TENANT NETWORK",
            "BÁO CÁO CẤP PHÁT TENANT NETWORK, HẠN MỨC & GÓI MẪU",
            "Tổng hợp trạng thái khởi tạo tenant, hạn mức hợp đồng, phân phối gói mẫu & cấu hình ký số",
            ["MiniContract Provisioning", $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm}"],
            $"MiniContract · Tổng {items.Count} Tenant Network",
            landscape: true);

        pdf.AddKpiRow([
            ("Tổng Tenant", items.Count.ToString("N0"), "#0F766E"),
            ("Đang hoạt động", items.Count(x => x.ProvisionStatus == "ACTIVE").ToString("N0"), "#059669"),
            ("Chờ / Đã khởi tạo", items.Count(x => x.ProvisionStatus is "QUEUED" or "PROVISIONED").ToString("N0"), "#D97706"),
            ("Tổng hạn mức HĐ", $"{items.Sum(x => x.QuotaTotal):N0}", "#0F766E"),
            ("Hạn mức còn lại", $"{items.Sum(x => x.QuotaRemain):N0}", "#0369A1")
        ]);

        pdf.AddSectionHeading($"Danh sách Tenant Network ({items.Count} đơn vị)");
        var rows = items.Select((x, i) => (IReadOnlyList<string>)new[]
        {
            (i + 1).ToString(),
            x.NetworkID,
            x.MST,
            x.TenantName,
            x.PackageCode,
            $"{x.QuotaRemain:N0}/{x.QuotaTotal:N0}",
            x.TemplateBundleCode,
            $"{x.SigningMode}/{x.DefaultSignType}",
            x.ProvisionStatus
        }).ToList();

        pdf.AddTable(
            ["STT", "NetworkID", "MST", "Tên đơn vị Tenant", "Gói cước", "Còn lại / Tổng", "Gói mẫu", "Luồng ký", "Trạng thái"],
            [0.45f, 1.15f, 1.05f, 2.3f, 1.35f, 1.25f, 1.4f, 1.3f, 0.95f],
            rows,
            rightAlign: [false, false, false, false, false, true, false, false, false],
            centerAlign: [true, false, false, false, false, false, false, false, false]);

        return pdf.Finish();
    }

    private async Task SyncLicenseAndBranchAsync(NetworkTenantProvision item, string actor)
    {
        var branch = await db.OrgBranches.FirstOrDefaultAsync(b => b.MST == item.MST);
        if (branch == null)
        {
            db.OrgBranches.Add(new OrgBranch
            {
                OrgCode = item.OrgIDSln,
                NetworkID = item.NetworkID,
                MST = item.MST,
                NNTFullName = item.TenantName,
                NNTShortName = item.NetworkID,
                NNTAddress = "Đang cập nhật địa chỉ trụ sở",
                ProvinceCode = item.ProvinceCode,
                DLCode = item.DealerCode,
                GovTaxID = item.GovTaxID,
                BizFieldCode = item.BizFieldCode,
                BizSizeCode = item.BizSizeCode,
                PresentBy = item.AdminUserCode,
                ContactName = item.AdminUserCode,
                ContactEmail = item.AdminEmail ?? "",
                SignType = item.DefaultSignType,
                FlagActive = item.FlagActive,
                CreateBy = actor,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            branch.NetworkID = item.NetworkID;
            branch.NNTFullName = item.TenantName;
            branch.SignType = item.DefaultSignType;
            branch.FlagActive = item.FlagActive;
            branch.LUBy = actor;
            branch.UpdatedAt = DateTime.UtcNow;
        }

        var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(l => l.MST == item.MST);
        if (lic == null)
        {
            db.InvoiceLicenses.Add(new InvoiceLicense
            {
                MST = item.MST,
                NetworkID = item.NetworkID,
                PackageId = item.PackageCode,
                TotalQty = item.QuotaTotal,
                TotalQtyIssued = item.QuotaIssued,
                TotalQtyUsed = item.QuotaUsed,
                Qty = item.QuotaTotal,
                QtyRemain = item.QuotaRemain,
                StartDate = DateTime.UtcNow.Date,
                EndDate = DateTime.UtcNow.Date.AddYears(1),
                LicStatus = item.FlagActive ? "ACTIVE" : "SUSPENDED",
                FlagActive = item.FlagActive,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = actor
            });
        }
        else
        {
            lic.NetworkID = item.NetworkID;
            lic.PackageId = item.PackageCode;
            lic.TotalQty = item.QuotaTotal;
            lic.TotalQtyIssued = item.QuotaIssued;
            lic.TotalQtyUsed = item.QuotaUsed;
            lic.Qty = item.QuotaTotal;
            lic.QtyRemain = item.QuotaRemain;
            lic.LicStatus = item.FlagActive ? "ACTIVE" : "SUSPENDED";
            lic.FlagActive = item.FlagActive;
            lic.LogLUDTimeUTC = DateTime.UtcNow;
            lic.LogLUBy = actor;
        }
    }

    private async Task EnsureTemplateSeqSyncAsync(NetworkTenantProvision item, string actor)
    {
        var typeCode = $"NT_{item.OrgIDSln}";
        var existingType = await db.ContractTypes.FirstOrDefaultAsync(t => t.Code == typeCode);
        if (existingType == null)
        {
            db.ContractTypes.Add(new ContractType
            {
                NetworkID = item.NetworkID,
                Code = typeCode,
                Name = $"HĐ Tenant {item.TenantName}",
                Description = $"Đồng bộ từ gói {item.TemplateBundleCode}",
                FlagActive = true,
                FlagGenContractNo = true,
                TypefixCode = "PREFIX",
                TypefixInput = item.SeqPrefix,
                SeqNumberLength = item.SeqLength,
                FlagEmailContract = item.ChannelContract == "EMAIL",
                FlagSMSContract = item.ChannelContract == "SMS",
                FlagZaloContract = item.ChannelContract == "ZALO",
                FlagEmailOTP = item.ChannelOTP == "EMAIL",
                FlagSMSOTP = item.ChannelOTP == "SMS",
                FlagZaloOTP = item.ChannelOTP == "ZALO",
                CreateBy = actor,
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingType.TypefixInput = item.SeqPrefix;
            existingType.SeqNumberLength = item.SeqLength;
            existingType.LUBy = actor;
            existingType.UpdatedAt = DateTime.UtcNow;
        }
    }

    private async Task EnsureRbacBootstrapAsync(NetworkTenantProvision item, string actor)
    {
        var grpCode = $"GRP_{item.OrgIDSln}";
        if (!await db.SysGroups.AnyAsync(g => g.GroupCode == grpCode))
        {
            db.SysGroups.Add(new SysGroup
            {
                GroupCode = grpCode,
                GroupName = $"Quản trị {item.TenantName}",
                MST = item.MST,
                FlagActive = true,
                LogLUBy = actor,
                LogLUDTimeUTC = DateTime.UtcNow
            });
        }
    }

    private static string GenerateBase36Sln()
    {
        const string chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var n = Math.Abs(BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0)) % (36 * 36 * 36 * 36);
        var buf = new char[5];
        buf[0] = 'N';
        for (var i = 4; i >= 1; i--)
        {
            buf[i] = chars[n % 36];
            n /= 36;
        }
        return new string(buf);
    }

    private static string NormalizeSigningMode(string? s)
        => string.Equals(s?.Trim(), "PARALLEL", StringComparison.OrdinalIgnoreCase) ? "PARALLEL" : "SEQUENTIAL";

    private static string NormalizeSignType(string? s) => (s ?? "").Trim().ToUpperInvariant() switch
    {
        "SERVER" => "SERVER",
        "REMOTE" => "REMOTE",
        _ => "USBTOKEN"
    };
}
