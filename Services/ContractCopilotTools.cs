using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniContract.Data;
using MiniContract.Models;
using VinaCore.Core;
using VinaCore.Core.Copilot;

namespace MiniContract.Services;

public static class ContractPlatformRegistration
{
    public static IServiceCollection AddMiniContractVinaPlatform(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<IVinaCopilotTool, ContractListExpiringTool>();
        services.AddSingleton<IVinaCopilotTool, ContractCheckSigningStatusTool>();
        services.AddSingleton<IVinaCopilotTool, ContractCreateServiceDraftTool>();
        services.AddSingleton<IVinaCopilotTool, ContractListTemplatesTool>();

        services.AddVinaCorePlatform(opts =>
        {
            opts.ConnectionString = connectionString;
            opts.SystemCode = "MiniContract";
            opts.Persona = new VinaCopilotPersona(
                BotName: "ContractCopilot",
                SystemCode: "MiniContract",
                RoleTitle: "Trợ lý Pháp chế & Kinh doanh B2B",
                WelcomeMessage: "Xin chào! Tôi là ContractCopilot — trợ lý Hợp đồng Điện tử QContract Pro. Bạn có thể kiểm tra hợp đồng sắp hết hạn, theo dõi tiến độ ký số các bên, xem thư viện mẫu HĐDV hoặc tạo hợp đồng dịch vụ nháp (luôn qua Thẻ Xác Nhận).",
                SuggestedPrompts:
                [
                    "Xem danh sách mẫu HĐDV chuẩn và doanh nghiệp",
                    "Danh sách hợp đồng sắp hết hạn trong 90 ngày",
                    "Kiểm tra trạng thái ký các bên hợp đồng",
                    "Tạo hợp đồng dịch vụ nháp trị giá 50.000.000 đ"
                ],
                SystemInstruction: "Luôn trả lời chính xác dựa trên dữ liệu hợp đồng, luồng ký tuần tự/song song, cảnh báo gia hạn và mẫu HĐDV trong MiniContract.");
            opts.ResolveActor = ContractActorAuth.ResolveActor;
        });

        return services;
    }
}

internal static partial class ContractToolHelpers
{
    public static string GetString(IReadOnlyDictionary<string, object?> args, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null)
            {
                var s = val.ToString()?.Trim();
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        return string.Empty;
    }

    public static decimal ExtractAmount(string raw, decimal fallback = 50_000_000m)
    {
        if (string.IsNullOrWhiteSpace(raw)) return fallback;
        var m = AmountRegex().Match(raw);
        if (!m.Success) return fallback;
        var digits = m.Groups[1].Value.Replace(".", "").Replace(",", "");
        if (!decimal.TryParse(digits, NumberStyles.Number, CultureInfo.InvariantCulture, out var val) || val <= 0)
            return fallback;
        var unit = m.Groups[2].Value.ToLowerInvariant();
        if (unit.Contains("ty")) return val * 1_000_000_000m;
        if (unit.Contains("tr") || unit.Contains("trieu")) return val * 1_000_000m;
        return val < 10_000m ? val * 1_000_000m : val;
    }

    public static string? ExtractContractCode(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = ContractCodeRegex().Match(raw);
        return m.Success ? m.Value : null;
    }

    [GeneratedRegex(@"(\d[\d\.,]*)\s*(trieu|tr|ty|dong|vnd|d)?\b", RegexOptions.IgnoreCase)]
    private static partial Regex AmountRegex();

    [GeneratedRegex(@"\b(?:HD|HDDV|PL|CTR)[A-Z0-9_-]{2,20}\b", RegexOptions.IgnoreCase)]
    private static partial Regex ContractCodeRegex();
}

public sealed class ContractListExpiringTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "list_contracts_expiring";
    public string DisplayName => "Hợp đồng sắp hết hạn & Gia hạn";
    public string Description => "Liệt kê các hợp đồng sắp hết hạn trong vòng 90 ngày hoặc đã quá hạn kèm tổng giá trị rủi ro.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Pháp chế", "Kinh doanh B2B", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("horizonDays", "integer", "Số ngày rà soát sắp hết hạn (mặc định 90)", false),
        new("query", "string", "Từ khóa lọc hợp đồng (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["het han", "gia han", "sap het han", "expiring", "renewal", "90 ngay", "qua han"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var entSvc = scope.ServiceProvider.GetRequiredService<IContractEnterpriseService>();

        var horizon = 90;
        if (arguments.TryGetValue("horizonDays", out var hObj) && hObj is not null && int.TryParse(hObj.ToString(), out var parsed) && parsed > 0)
        {
            horizon = Math.Clamp(parsed, 7, 365);
        }

        var dash = await entSvc.GetRenewalExpiryDashboardAsync(horizon);
        var rows = dash.Alerts.Take(12).Select(a => (IReadOnlyList<string>)
        [
            a.Code,
            a.Title,
            a.EffDateEnd?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "—",
            a.DaysRemaining < 0 ? $"Quá hạn {-a.DaysRemaining}d" : $"{a.DaysRemaining} ngày",
            a.Bucket,
            $"{a.Value:N0} {a.CurrencyCode}"
        ]).ToList();

        return new CopilotToolResult(
            Summary: $"Rà soát kỳ {horizon} ngày: {dash.ExpiredCount} HĐ đã hết hạn, {dash.Within30DaysCount} HĐ hết hạn <=30 ngày, {dash.Within60DaysCount} HĐ <=60 ngày, {dash.Within90DaysCount} HĐ <=90 ngày (Tổng giá trị rủi ro: {dash.TotalAtRiskValue:N0} đ).",
            Table: rows.Count > 0
                ? new CopilotTableData($"Cảnh báo hết hạn hợp đồng ({horizon} ngày)", ["Mã HĐ", "Tên hợp đồng", "Ngày hết hạn", "Còn lại", "Nhóm", "Giá trị"], rows)
                : null,
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel BI Gia hạn", "xlsx", "/api/v1/export/governance-bi.xlsx"),
                new CopilotExportLink("In PDF BI Gia hạn", "pdf", "/api/v1/export/governance-bi.pdf")
            ]);
    }
}

public sealed class ContractCheckSigningStatusTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "check_signing_status";
    public string DisplayName => "Kiểm tra trạng thái ký các bên";
    public string Description => "Tra cứu tiến độ ký số CKS/OTP của Bên A, Bên B và trạng thái quy trình hợp đồng.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Pháp chế", "Kinh doanh B2B", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("code", "string", "Mã hoặc số hợp đồng cần kiểm tra (tùy chọn)", false),
        new("query", "string", "Từ khóa tìm hợp đồng", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["trang thai ky", "tien do ky", "cho ky", "cac ben", "signing status", "ky so", "party"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var code = ContractToolHelpers.GetString(arguments, "code");
        var query = ContractToolHelpers.GetString(arguments, "query");
        if (string.IsNullOrWhiteSpace(code))
        {
            code = ContractToolHelpers.ExtractContractCode(query) ?? string.Empty;
        }

        var q = db.Contracts.AsNoTracking()
            .Include(c => c.Parties)
            .OrderByDescending(c => c.Id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(code))
        {
            var cLower = code.ToLowerInvariant();
            q = q.Where(c => c.Code.ToLower().Contains(cLower)
                || (c.ContractNo != null && c.ContractNo.ToLower().Contains(cLower))
                || c.Title.ToLower().Contains(cLower));
        }

        var list = await q.AsNoTracking().Take(10).ToListAsync(ct);
        var rows = list.Select(c =>
        {
            var signedCount = c.Parties.Count(p => p.HasSigned);
            var totalParties = c.Parties.Count;
            var partySummary = string.Join(" | ", c.Parties.OrderBy(p => p.SignOrder).Select(p =>
                $"{p.Name} ({(p.HasSigned ? "Đã ký" : "Chờ ký")})"));
            return (IReadOnlyList<string>)
            [
                c.Code,
                c.Title,
                c.Status.ToString(),
                c.WorkflowStage ?? c.SigningMode ?? "SEQUENTIAL",
                $"{signedCount}/{totalParties}",
                string.IsNullOrEmpty(partySummary) ? "Chưa gán bên ký" : partySummary
            ];
        }).ToList();

        return new CopilotToolResult(
            Summary: list.Count > 0
                ? $"Kiểm tra trạng thái ký của {list.Count} hợp đồng: {list.Count(c => c.Status == ContractStatus.Completed)} hoàn tất, {list.Count(c => c.Status is ContractStatus.Sent or ContractStatus.PartiallySigned)} đang chờ ký, {list.Count(c => c.Status == ContractStatus.Draft)} nháp."
                : "Không tìm thấy hợp đồng khớp điều kiện tra cứu.",
            Table: rows.Count > 0
                ? new CopilotTableData("Tiến độ ký các bên hợp đồng", ["Mã HĐ", "Tên hợp đồng", "Trạng thái", "Quy trình", "Đã ký", "Chi tiết các bên"], rows)
                : null,
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Hợp đồng", "xlsx", "/api/v1/export/contracts.xlsx"),
                new CopilotExportLink("In PDF Hợp đồng", "pdf", "/api/v1/export/contracts.pdf")
            ],
            EntityCode: list.Count == 1 ? list[0].Code : null);
    }
}

public sealed class ContractCreateServiceDraftTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "create_service_contract_draft";
    public string DisplayName => "Tạo hợp đồng dịch vụ nháp";
    public string Description => "Khởi tạo dự thảo Hợp đồng Cung cấp Dịch vụ (Draft) kèm thông tin Bên A, Bên B và giá trị hợp đồng.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Kinh doanh B2B", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("customerName", "string", "Tên khách hàng / đối tác Bên B", false),
        new("query", "string", "Tiêu đề, giá trị hoặc mô tả hợp đồng dịch vụ", true)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["tao hop dong", "hop dong dich vu", "hddv", "soan hop dong", "du thao hop dong", "service contract", "lap hop dong"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var contractSvc = scope.ServiceProvider.GetRequiredService<IContractService>();

        var query = ContractToolHelpers.GetString(arguments, "query");
        var customerName = ContractToolHelpers.GetString(arguments, "customerName", "name");
        var value = ContractToolHelpers.ExtractAmount(query, 50_000_000m);

        Customer? matchedCust = null;
        if (!string.IsNullOrWhiteSpace(customerName))
        {
            var cnLower = customerName.ToLowerInvariant();
            matchedCust = await db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CustomerName.ToLower().Contains(cnLower), ct);
        }
        matchedCust ??= await db.Customers.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync(ct);

        var contractType = await db.ContractTypes.AsNoTracking().OrderBy(t => t.Id).FirstOrDefaultAsync(ct);
        var partnerName = !string.IsNullOrWhiteSpace(customerName)
            ? customerName
            : (matchedCust?.CustomerName ?? "Công ty Đối tác B2B");

        var c = new Contract
        {
            OrgId = tenant.OrgId,
            Title = $"Hợp đồng Dịch vụ B2B - {partnerName}",
            TypeId = contractType?.Id,
            TContractCode = "HDDV-STD",
            TContracName = "Mẫu Hợp đồng Dịch vụ Chuẩn 12 Điều",
            Value = value,
            CurrencyCode = "VND",
            CurrencyName = "Đồng Việt Nam",
            Body = $"Dự thảo Hợp đồng Cung cấp Dịch vụ khởi tạo từ ContractCopilot bởi {actor.FullName ?? actor.UserId}. Yêu cầu: {query}",
            Note = "Khởi tạo nháp qua ContractCopilot",
            CreatedBy = actor.UserId,
            EffDateStart = DateTime.Today,
            EffDateEnd = DateTime.Today.AddYears(1),
            SigningMode = "SEQUENTIAL"
        };

        var parties = new List<ContractParty>
        {
            new()
            {
                OrgId = tenant.OrgId,
                Name = "Công ty Cổ phần VinaCore Solutions",
                PartyCode = "PARTY_A",
                TaxCode = "0100112233",
                Email = actor.Email ?? "kinhdoanh@vinacore.vn",
                Role = PartyRole.PartyA,
                SignOrder = 1
            },
            new()
            {
                OrgId = tenant.OrgId,
                Name = partnerName,
                CustomerName = partnerName,
                PartyCode = "PARTY_B",
                TaxCode = matchedCust?.TaxCode ?? matchedCust?.MST ?? "0109998887",
                Email = matchedCust?.CustomerEmail ?? matchedCust?.ContactEmail ?? "doitac@b2b.vn",
                Phone = matchedCust?.CustomerMobilePhone ?? matchedCust?.CustomerPhoneNo ?? matchedCust?.ContactPhone,
                Role = PartyRole.PartyB,
                SignOrder = 2
            }
        };

        var id = await contractSvc.CreateAsync(c, parties);
        var created = await contractSvc.GetAsync(id);
        var code = created?.Code ?? c.Code;

        var rows = new List<IReadOnlyList<string>>
        {
            new[]
            {
                code,
                c.Title,
                partnerName,
                $"{c.Value:N0} VND",
                "Draft (Chờ trình ký)"
            }
        };

        return new CopilotToolResult(
            Summary: $"Đã khởi tạo hợp đồng dịch vụ nháp {code} với đối tác {partnerName} trị giá {c.Value:N0} VND.",
            Table: new CopilotTableData("Dự thảo Hợp đồng Dịch vụ vừa tạo", ["Mã HĐ", "Tiêu đề", "Bên B", "Giá trị", "Trạng thái"], rows),
            ExportLinks:
            [
                new CopilotExportLink("Tải HĐDV Chuẩn PDF", "pdf", $"/api/v1/contract-templates/hddv-standard/{id}.pdf"),
                new CopilotExportLink("Tải HĐDV Chuẩn DOCX", "xml", $"/api/v1/contract-templates/hddv-standard/{id}.docx")
            ],
            EntityCode: code);
    }
}

public sealed class ContractListTemplatesTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "list_contract_templates";
    public string DisplayName => "Danh mục mẫu hợp đồng HĐDV";
    public string Description => "Tra cứu các mẫu Hợp đồng Dịch vụ chuẩn (12 Điều, Doanh nghiệp 11 Điều) và kho mẫu TempContract.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Pháp chế", "Kinh doanh B2B", "Admin", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Từ khóa mẫu hợp đồng (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["mau hop dong", "hddv", "template", "mau hddv", "tempcontract", "chuan", "doanh nghiep"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var tempContracts = await db.TempContracts.AsNoTracking()
            .Where(t => t.FlagActive)
            .OrderBy(t => t.Id)
            .Take(8)
            .ToListAsync(ct);

        var firstContract = await db.Contracts.AsNoTracking().OrderByDescending(c => c.Id).FirstOrDefaultAsync(ct);
        var sampleId = firstContract?.Id ?? 1;

        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "hddv-standard", "Hợp đồng Cung cấp Dịch vụ Phần mềm (Chuẩn 12 Điều + PL01)", "PDF / DOCX", "Đang áp dụng" },
            new[] { "hddv-enterprise", "Hợp đồng Cung cấp Dịch vụ HĐĐT Doanh nghiệp (11 Điều + Bảng cước)", "PDF / DOCX", "Đang áp dụng" }
        };

        foreach (var t in tempContracts)
        {
            rows.Add([
                t.TContractCode,
                t.TContracName,
                t.ContractType ?? "HĐDV",
                t.FlagCheckOrderSign ? "Ký tuần tự" : "Ký song song"
            ]);
        }

        return new CopilotToolResult(
            Summary: $"Hệ thống có 2 mẫu Hợp đồng Dịch vụ pháp lý (PDF & Word .docx) và {tempContracts.Count} mẫu TempContract đang hoạt động.",
            Table: new CopilotTableData("Thư viện Mẫu Hợp đồng & HĐDV", ["Mã mẫu", "Tên mẫu hợp đồng", "Định dạng / Loại", "Quy tắc"], rows),
            ExportLinks:
            [
                new CopilotExportLink("Tải HĐDV Chuẩn PDF", "pdf", $"/api/v1/contract-templates/hddv-standard/{sampleId}.pdf"),
                new CopilotExportLink("Tải HĐDV Doanh nghiệp PDF", "pdf", $"/api/v1/contract-templates/hddv-enterprise/{sampleId}.pdf"),
                new CopilotExportLink("Xuất Excel Mẫu Import Bên ký", "xlsx", "/api/v1/contract-templates/party-import-template.xlsx")
            ]);
    }
}
