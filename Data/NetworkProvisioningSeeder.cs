using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Khởi tạo lược đồ bảng ToolGenNetWork (SQLite + PostgreSQL qua ADO.NET DbCommand) và nạp dữ liệu mẫu Tenant Network idempotent.
/// </summary>
public static class NetworkProvisioningSeeder
{
    public static async Task MigrateAsync(AppDbContext db)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();

        string[] ddls;
        if (db.Database.IsSqlite())
        {
            ddls =
            [
                """
                CREATE TABLE IF NOT EXISTS "NetworkTenantProvisions" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_NetworkTenantProvisions" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "NetworkID" TEXT NOT NULL DEFAULT '',
                    "OrgIDSln" TEXT NOT NULL DEFAULT '',
                    "MST" TEXT NOT NULL DEFAULT '',
                    "TenantName" TEXT NOT NULL DEFAULT '',
                    "DealerCode" TEXT NULL,
                    "GovTaxID" TEXT NULL,
                    "ProvinceCode" TEXT NULL,
                    "BizFieldCode" TEXT NULL,
                    "BizSizeCode" TEXT NULL,
                    "AdminUserCode" TEXT NOT NULL DEFAULT 'ADMIN',
                    "AdminEmail" TEXT NULL,
                    "PackageCode" TEXT NOT NULL DEFAULT 'BUSINESS-5000',
                    "QuotaTotal" TEXT NOT NULL DEFAULT '5000',
                    "QuotaIssued" TEXT NOT NULL DEFAULT '5000',
                    "QuotaUsed" TEXT NOT NULL DEFAULT '0',
                    "QuotaRemain" TEXT NOT NULL DEFAULT '5000',
                    "TemplateBundleCode" TEXT NOT NULL DEFAULT 'BUNDLE-HDDV-ENT',
                    "SeqPrefix" TEXT NOT NULL DEFAULT 'VC-',
                    "SeqLength" INTEGER NOT NULL DEFAULT 4,
                    "SigningMode" TEXT NOT NULL DEFAULT 'SEQUENTIAL',
                    "DefaultSignType" TEXT NOT NULL DEFAULT 'USBTOKEN',
                    "ChannelContract" TEXT NOT NULL DEFAULT 'EMAIL',
                    "ChannelOTP" TEXT NOT NULL DEFAULT 'EMAIL',
                    "FlagCheckOTP" INTEGER NOT NULL DEFAULT 1,
                    "FlagRBACBootstrapped" INTEGER NOT NULL DEFAULT 1,
                    "FlagTemplatesSynced" INTEGER NOT NULL DEFAULT 1,
                    "ProvisionStatus" TEXT NOT NULL DEFAULT 'ACTIVE',
                    "WSUrlAddr" TEXT NULL,
                    "DBName" TEXT NULL,
                    "Remark" TEXT NULL,
                    "FlagActive" INTEGER NOT NULL DEFAULT 1,
                    "CreatedBy" TEXT NOT NULL DEFAULT 'system',
                    "CreatedAt" TEXT NOT NULL DEFAULT '',
                    "UpdatedAt" TEXT NULL,
                    "ProvisionedAt" TEXT NULL
                );
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NetworkTenantProvisions_OrgId_NetworkID\" ON \"NetworkTenantProvisions\" (\"OrgId\", \"NetworkID\");",
                """
                CREATE TABLE IF NOT EXISTS "NetworkProvisionEvents" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_NetworkProvisionEvents" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "NetworkProvisionId" INTEGER NOT NULL,
                    "NetworkID" TEXT NOT NULL DEFAULT '',
                    "StepCode" TEXT NOT NULL DEFAULT '',
                    "StepName" TEXT NOT NULL DEFAULT '',
                    "ControllerScope" TEXT NOT NULL DEFAULT '',
                    "Status" TEXT NOT NULL DEFAULT 'COMPLETED',
                    "Detail" TEXT NOT NULL DEFAULT '',
                    "Actor" TEXT NOT NULL DEFAULT 'system',
                    "ExecutedAtUtc" TEXT NOT NULL DEFAULT ''
                );
                """,
                "CREATE INDEX IF NOT EXISTS \"IX_NetworkProvisionEvents_OrgId_NetworkProvisionId\" ON \"NetworkProvisionEvents\" (\"OrgId\", \"NetworkProvisionId\");"
            ];
        }
        else if (db.Database.IsNpgsql())
        {
            ddls =
            [
                """
                CREATE TABLE IF NOT EXISTS minicontract."NetworkTenantProvisions" (
                    "Id" serial PRIMARY KEY,
                    "OrgId" uuid NOT NULL,
                    "NetworkID" text NOT NULL DEFAULT '',
                    "OrgIDSln" text NOT NULL DEFAULT '',
                    "MST" text NOT NULL DEFAULT '',
                    "TenantName" text NOT NULL DEFAULT '',
                    "DealerCode" text NULL,
                    "GovTaxID" text NULL,
                    "ProvinceCode" text NULL,
                    "BizFieldCode" text NULL,
                    "BizSizeCode" text NULL,
                    "AdminUserCode" text NOT NULL DEFAULT 'ADMIN',
                    "AdminEmail" text NULL,
                    "PackageCode" text NOT NULL DEFAULT 'BUSINESS-5000',
                    "QuotaTotal" numeric(18,2) NOT NULL DEFAULT 5000,
                    "QuotaIssued" numeric(18,2) NOT NULL DEFAULT 5000,
                    "QuotaUsed" numeric(18,2) NOT NULL DEFAULT 0,
                    "QuotaRemain" numeric(18,2) NOT NULL DEFAULT 5000,
                    "TemplateBundleCode" text NOT NULL DEFAULT 'BUNDLE-HDDV-ENT',
                    "SeqPrefix" text NOT NULL DEFAULT 'VC-',
                    "SeqLength" integer NOT NULL DEFAULT 4,
                    "SigningMode" text NOT NULL DEFAULT 'SEQUENTIAL',
                    "DefaultSignType" text NOT NULL DEFAULT 'USBTOKEN',
                    "ChannelContract" text NOT NULL DEFAULT 'EMAIL',
                    "ChannelOTP" text NOT NULL DEFAULT 'EMAIL',
                    "FlagCheckOTP" boolean NOT NULL DEFAULT true,
                    "FlagRBACBootstrapped" boolean NOT NULL DEFAULT true,
                    "FlagTemplatesSynced" boolean NOT NULL DEFAULT true,
                    "ProvisionStatus" text NOT NULL DEFAULT 'ACTIVE',
                    "WSUrlAddr" text NULL,
                    "DBName" text NULL,
                    "Remark" text NULL,
                    "FlagActive" boolean NOT NULL DEFAULT true,
                    "CreatedBy" text NOT NULL DEFAULT 'system',
                    "CreatedAt" timestamp NOT NULL DEFAULT now(),
                    "UpdatedAt" timestamp NULL,
                    "ProvisionedAt" timestamp NULL
                )
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NetworkTenantProvisions_OrgId_NetworkID\" ON minicontract.\"NetworkTenantProvisions\" (\"OrgId\", \"NetworkID\")",
                """
                CREATE TABLE IF NOT EXISTS minicontract."NetworkProvisionEvents" (
                    "Id" serial PRIMARY KEY,
                    "OrgId" uuid NOT NULL,
                    "NetworkProvisionId" integer NOT NULL,
                    "NetworkID" text NOT NULL DEFAULT '',
                    "StepCode" text NOT NULL DEFAULT '',
                    "StepName" text NOT NULL DEFAULT '',
                    "ControllerScope" text NOT NULL DEFAULT '',
                    "Status" text NOT NULL DEFAULT 'COMPLETED',
                    "Detail" text NOT NULL DEFAULT '',
                    "Actor" text NOT NULL DEFAULT 'system',
                    "ExecutedAtUtc" timestamp NOT NULL DEFAULT now()
                )
                """,
                "CREATE INDEX IF NOT EXISTS \"IX_NetworkProvisionEvents_OrgId_NetworkProvisionId\" ON minicontract.\"NetworkProvisionEvents\" (\"OrgId\", \"NetworkProvisionId\")"
            ];
        }
        else
        {
            return;
        }

        // Thực thi raw DDL trực tiếp qua ADO.NET DbCommand (tuân thủ quy chuẩn PostgreSQL migration).
        foreach (var sql in ddls)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateAsync(db);
        if (await db.NetworkTenantProvisions.AnyAsync()) return;

        var seeds = new (string NetId, string Sln, string Mst, string Name, string Dealer, string Prov, string Pkg, decimal Total, decimal Used, string Bundle, string Seq, string SignMode, string SignType, string Status)[]
        {
            ("NET-VC-001", "0001A", "0104614692", "Tổng Công ty Công nghệ VinaCore", "DL-HN01", "01", "ENTERPRISE-50000", 50000m, 14820m, "BUNDLE-HDDV-ENT", "VC-2026-", "SEQUENTIAL", "REMOTE", "ACTIVE"),
            ("NET-DD-002", "0002B", "0107604212", "Công ty TNHH Ô tô Thành Công Đông Đô", "DL-HN01", "01", "BUSINESS-5000", 5000m, 1250m, "BUNDLE-HDDV-ENT", "DD-2026-", "SEQUENTIAL", "USBTOKEN", "ACTIVE"),
            ("NET-MQ-003", "0003C", "03041256401", "Công ty Cổ phần Công nghệ Minh Quân", "DL-HN02", "01", "BUSINESS-5000", 5000m, 980m, "BUNDLE-HDDV-STD", "MQ-2026-", "PARALLEL", "SERVER", "ACTIVE"),
            ("NET-PN-004", "0004D", "0309887766", "Công ty TNHH Giải pháp Số Phương Nam", "DL-HCM01", "79", "ENTERPRISE-50000", 25000m, 8450m, "BUNDLE-HDDV-ENT", "PN-2026-", "SEQUENTIAL", "REMOTE", "ACTIVE"),
            ("NET-HP-005", "0005E", "0201122334", "Công ty CP Cảng & Logistics Hải Phòng", "DL-HP01", "31", "BUSINESS-5000", 5000m, 2110m, "BUNDLE-DAILY-DMS", "HP-2026-", "SEQUENTIAL", "USBTOKEN", "ACTIVE"),
            ("NET-DN-006", "0006F", "0401556677", "Tập đoàn Thương mại Miền Trung Đà Nẵng", "DL-DN01", "48", "BUSINESS-5000", 10000m, 3420m, "BUNDLE-HDDV-STD", "DN-2026-", "PARALLEL", "SERVER", "ACTIVE"),
            ("NET-NB-007", "0007G", "2700889900", "Công ty TNHH Thương mại Tràng An Ninh Bình", "DL-NB01", "37", "STARTER-1000", 1000m, 410m, "BUNDLE-HDDV-STD", "TA-2026-", "SEQUENTIAL", "USBTOKEN", "ACTIVE"),
            ("NET-LK-008", "0008H", "2801992233", "Công ty CP Phân phối Lam Kinh Thanh Hóa", "DL-TH01", "38", "STARTER-1000", 1000m, 120m, "BUNDLE-DAILY-DMS", "LK-2026-", "SEQUENTIAL", "USBTOKEN", "PROVISIONED"),
            ("NET-BD-009", "0009J", "3702445566", "Khu Công nghiệp Thông minh Bình Dương", "DL-HCM02", "74", "ENTERPRISE-50000", 30000m, 11200m, "BUNDLE-NDA-B2B", "BD-2026-", "SEQUENTIAL", "REMOTE", "ACTIVE"),
            ("NET-CT-010", "0010K", "1801334455", "Công ty CP Nông sản Cửu Long Cần Thơ", "DL-CT01", "92", "BUSINESS-5000", 5000m, 640m, "BUNDLE-HDDV-STD", "CT-2026-", "PARALLEL", "USBTOKEN", "ACTIVE"),
            ("NET-QN-011", "0011L", "5701667788", "Công ty TNHH Vận tải Biển Hạ Long", "DL-HP01", "22", "BUSINESS-5000", 5000m, 0m, "BUNDLE-HDDV-ENT", "HL-2026-", "SEQUENTIAL", "SERVER", "QUEUED"),
            ("NET-TN-012", "0012M", "4601778899", "Nhà máy Linh kiện Điện tử Thái Nguyên", "DL-HN02", "19", "ENTERPRISE-50000", 20000m, 4700m, "BUNDLE-NDA-B2B", "TN-2026-", "SEQUENTIAL", "REMOTE", "ACTIVE"),
            ("NET-SL-013", "0013N", "5500554433", "Công ty TNHH MTV Thương mại Sơn La", "DL-HN01", "14", "STARTER-1000", 1000m, 890m, "BUNDLE-HDDV-STD", "SL-2026-", "SEQUENTIAL", "USBTOKEN", "ACTIVE"),
            ("NET-LC-014", "0014P", "5300221199", "Công ty CP Khoáng sản & Hóa chất Lào Cai", "DL-HN01", "10", "STARTER-1000", 1000m, 230m, "BUNDLE-HDDV-STD", "LC-2026-", "PARALLEL", "USBTOKEN", "PROVISIONED"),
            ("NET-NA-015", "0015Q", "2901887711", "Công ty CP Dược phẩm Nghệ An", "DL-TH01", "40", "BUSINESS-5000", 5000m, 1540m, "BUNDLE-HDDV-ENT", "NA-2026-", "SEQUENTIAL", "REMOTE", "ACTIVE"),
            ("NET-VT-016", "0016R", "3502114477", "Công ty TNHH Dịch vụ Dầu khí Vũng Tàu", "DL-HCM01", "77", "ENTERPRISE-50000", 15000m, 950m, "BUNDLE-HDDV-ENT", "VT-2026-", "SEQUENTIAL", "SERVER", "SUSPENDED")
        };

        var now = DateTime.UtcNow;
        var list = new List<NetworkTenantProvision>(seeds.Length);
        for (var i = 0; i < seeds.Length; i++)
        {
            var s = seeds[i];
            var isDone = s.Status is "ACTIVE" or "PROVISIONED" or "SUSPENDED";
            var item = new NetworkTenantProvision
            {
                NetworkID = s.NetId,
                OrgIDSln = s.Sln,
                MST = s.Mst,
                TenantName = s.Name,
                DealerCode = s.Dealer,
                GovTaxID = $"CQT-{s.Prov}00",
                ProvinceCode = s.Prov,
                BizFieldCode = "CNTT-DV",
                BizSizeCode = s.Pkg.StartsWith("ENTERPRISE") ? "LARGE" : "SME",
                AdminUserCode = $"ADMIN_{s.NetId[^3..]}",
                AdminEmail = $"admin.{s.Sln.ToLowerInvariant()}@vinacore.vn",
                PackageCode = s.Pkg,
                QuotaTotal = s.Total,
                QuotaIssued = s.Total,
                QuotaUsed = s.Used,
                QuotaRemain = Math.Max(0, s.Total - s.Used),
                TemplateBundleCode = s.Bundle,
                SeqPrefix = s.Seq,
                SeqLength = 4,
                SigningMode = s.SignMode,
                DefaultSignType = s.SignType,
                ChannelContract = "EMAIL",
                ChannelOTP = "EMAIL",
                FlagCheckOTP = true,
                FlagRBACBootstrapped = isDone,
                FlagTemplatesSynced = isDone,
                ProvisionStatus = s.Status,
                WSUrlAddr = $"https://tenant-{s.NetId.ToLowerInvariant()}.qcontract.vinacore.vn",
                DBName = $"QContract_{s.NetId.Replace('-', '_')}",
                Remark = "Khởi tạo chuẩn ToolGenNetWork (27-controller parity)",
                FlagActive = s.Status != "SUSPENDED",
                CreatedBy = "seed",
                CreatedAt = now.AddDays(-(seeds.Length - i)),
                UpdatedAt = now.AddHours(-i),
                ProvisionedAt = isDone ? now.AddDays(-(seeds.Length - i)).AddMinutes(3) : null,
                Events =
                [
                    new NetworkProvisionEvent
                    {
                        NetworkID = s.NetId,
                        StepCode = "STEP-01-TENANT",
                        StepName = "Khởi tạo Tenant Network & MST (Mst_NNT / MstSv_OrgInNetwork)",
                        ControllerScope = "MstNNTController, MasterServerController, OSInosController",
                        Status = "COMPLETED",
                        Detail = $"Đã đăng ký OrgIDSln={s.Sln}, MST={s.Mst}, DB=QContract_{s.NetId.Replace('-', '_')}",
                        Actor = "seed",
                        ExecutedAtUtc = now.AddDays(-(seeds.Length - i))
                    },
                    new NetworkProvisionEvent
                    {
                        NetworkID = s.NetId,
                        StepCode = "STEP-02-QUOTA",
                        StepName = "Cấp phát hạn mức Hợp đồng (Invoice_license)",
                        ControllerScope = "InvoicelicenseController, ReportController, ReportServerController",
                        Status = "COMPLETED",
                        Detail = $"Gói {s.Pkg}: Cấp {s.Total:N0} HĐ · Đã dùng {s.Used:N0} · Còn lại {Math.Max(0, s.Total - s.Used):N0}",
                        Actor = "seed",
                        ExecutedAtUtc = now.AddDays(-(seeds.Length - i)).AddMinutes(1)
                    },
                    new NetworkProvisionEvent
                    {
                        NetworkID = s.NetId,
                        StepCode = "STEP-03-TEMPLATES",
                        StepName = "Phân phối Gói Mẫu & Bộ đếm Số HĐ (TempGroup / Seq)",
                        ControllerScope = "InvoiceTempGroupController, InvoiceTempInvoiceController, SeqController",
                        Status = isDone ? "COMPLETED" : "PENDING",
                        Detail = $"Gói mẫu {s.Bundle} · Tiền tố {s.Seq} (độ dài {4})",
                        Actor = "seed",
                        ExecutedAtUtc = now.AddDays(-(seeds.Length - i)).AddMinutes(2)
                    },
                    new NetworkProvisionEvent
                    {
                        NetworkID = s.NetId,
                        StepCode = "STEP-04-WORKFLOW",
                        StepName = "Bootstrap Luồng ký số & Phân quyền RBAC (Sys_Group / Sys_Access)",
                        ControllerScope = "SysGroupController, SysUserController, SysAccessController, EmailController",
                        Status = isDone ? "COMPLETED" : "PENDING",
                        Detail = $"Luồng {s.SignMode} · CKS {s.SignType} · Kênh EMAIL/OTP",
                        Actor = "seed",
                        ExecutedAtUtc = now.AddDays(-(seeds.Length - i)).AddMinutes(3)
                    }
                ]
            };
            list.Add(item);
        }

        db.NetworkTenantProvisions.AddRange(list);
        await db.SaveChangesAsync();
    }
}
