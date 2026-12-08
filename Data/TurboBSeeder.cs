using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Migration &amp; Seed idempotent cho các bảng Turbo-B Wave 1 (SQLite + PostgreSQL).
/// Khắc phục bẫy #28: EnsureCreated() bỏ qua khi DB đã tồn tại từ Wave trước.
/// </summary>
public static class TurboBSeeder
{
    private static readonly (string Name, string SqliteType, string PgType)[] FinishedReasonExtraCols =
    [
        ("NetworkID", "TEXT", "text"),
        ("LogLUDTimeUTC", "TEXT", "timestamp"),
        ("LogLUBy", "TEXT", "text"),
    ];

    public static async Task MigrateAsync(AppDbContext db)
    {
        await MigrateSqliteAsync(db);
        await MigratePostgresAsync(db);
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateAsync(db);

        // 1. Tham số mẫu gửi hợp đồng (Mst_ParamContractSubmissForm)
        if (!await db.ParamContractSubmissForms.AnyAsync())
        {
            db.ParamContractSubmissForms.AddRange(
                new ParamContractSubmissForm { ParamContractCode = "NNTFULLNAME", ParamContractName = "NNTFullName", ParamContractType = "TEXT", ParamContractDes = "Tên đơn vị phát hành hợp đồng", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "CONTRACTNAME", ParamContractName = "ContractName", ParamContractType = "TEXT", ParamContractDes = "Tên hợp đồng", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "CONTRACTNO", ParamContractName = "ContractNo", ParamContractType = "TEXT", ParamContractDes = "Số hợp đồng", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "CONTRACTCODE", ParamContractName = "ContractCode", ParamContractType = "TEXT", ParamContractDes = "Mã hợp đồng / Ngày lập", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "CUSTOMERNAME", ParamContractName = "CustomerName", ParamContractType = "TEXT", ParamContractDes = "Tên đối tác / Khách hàng", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "ACCESSKEY", ParamContractName = "AccessKey", ParamContractType = "TEXT", ParamContractDes = "Mã truy cập ký hợp đồng", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "OTPCODE", ParamContractName = "OTPCode", ParamContractType = "TEXT", ParamContractDes = "Mã xác thực OTP", FlagActive = true },
                new ParamContractSubmissForm { ParamContractCode = "SIGNURL", ParamContractName = "SignUrl", ParamContractType = "TEXT", ParamContractDes = "Đường dẫn ký hợp đồng điện tử", FlagActive = true }
            );
            await db.SaveChangesAsync();
        }

        // 2. Mẫu nội dung gửi (Mst_SubmissionForm + Mst_SubmissionFormMessage + Mst_SubmissionFormZNS)
        if (!await db.SubmissionForms.AnyAsync())
        {
            var sfEmailHd = new SubmissionForm
            {
                SubFormCode = "SUB-EMAIL-HD",
                SubFormName = "Mẫu Email gửi ký HĐ/TL chuẩn",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "EMAIL",
                BulletinType = "CONTRACT",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                Messages =
                [
                    new SubmissionFormMessage
                    {
                        SubFormCode = "SUB-EMAIL-HD",
                        SubTitle = "${NNTFullName} gửi ${ContractName}, số ${ContractNo}",
                        Message = "<p>Kính gửi <strong>${CustomerName}</strong>,</p><p>${NNTFullName} trân trọng gửi quý đối tác hợp đồng <b>${ContractName}</b> (Số: ${ContractNo}).</p><p>Vui lòng truy cập: ${SignUrl} (Mã truy cập: ${AccessKey}).</p>",
                        FlagActive = true,
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    }
                ]
            };

            var sfEmailOtp = new SubmissionForm
            {
                SubFormCode = "SUB-EMAIL-OTP",
                SubFormName = "Mẫu Email gửi mã OTP ký hợp đồng",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "EMAIL",
                BulletinType = "OTP",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                Messages =
                [
                    new SubmissionFormMessage
                    {
                        SubFormCode = "SUB-EMAIL-OTP",
                        SubTitle = "[QContract] Mã OTP xác thực ký hợp đồng ${ContractNo}",
                        Message = "<p>Mã xác thực OTP của quý khách cho hợp đồng ${ContractNo} là: <b>${OTPCode}</b>.</p>",
                        FlagActive = true,
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    }
                ]
            };

            var sfSmsHd = new SubmissionForm
            {
                SubFormCode = "SUB-SMS-HD",
                SubFormName = "Mẫu SMS thông báo ký HĐ/TL",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "SMS",
                BulletinType = "CONTRACT",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                Messages =
                [
                    new SubmissionFormMessage
                    {
                        SubFormCode = "SUB-SMS-HD",
                        Message = "${NNTFullName} gui HD so ${ContractNo}. Truy cap ${SignUrl} (Ma: ${AccessKey}).",
                        FlagActive = true,
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    }
                ]
            };

            var sfSmsOtp = new SubmissionForm
            {
                SubFormCode = "SUB-SMS-OTP",
                SubFormName = "Mẫu SMS gửi OTP ký số",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "SMS",
                BulletinType = "OTP",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                Messages =
                [
                    new SubmissionFormMessage
                    {
                        SubFormCode = "SUB-SMS-OTP",
                        Message = "Ma OTP ky HD ${ContractNo} la ${OTPCode}. Hieu luc 5 phut.",
                        FlagActive = true,
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    }
                ]
            };

            var sfZaloMsg = new SubmissionForm
            {
                SubFormCode = "SUB-ZALO-MSG",
                SubFormName = "Mẫu Zalo gửi ký HĐ qua ZaloUserID",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "ZALO",
                BulletinType = "CONTRACT",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                Messages =
                [
                    new SubmissionFormMessage
                    {
                        SubFormCode = "SUB-ZALO-MSG",
                        Message = "${NNTFullName} gửi hợp đồng ${ContractName} số ${ContractNo}. Nhấn để xem và ký: ${SignUrl}",
                        FlagActive = true,
                        LogLUDTimeUTC = DateTime.UtcNow,
                        LogLUBy = "seed"
                    }
                ]
            };

            var sfZaloZnsHd = new SubmissionForm
            {
                SubFormCode = "SUB-ZALO-ZNS-HD",
                SubFormName = "Mẫu ZNS gửi ký HĐ qua SĐT",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "ZALO",
                BulletinType = "CONTRACT",
                IDZNS = "ZNS-HD-001",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                ZnsParams =
                [
                    new SubmissionFormZns { SubFormCode = "SUB-ZALO-ZNS-HD", ParamContractCodeZNS = "customer_name", SourceDataType = "SYS", ParamContractCode = "CUSTOMERNAME", ParamContractName = "CustomerName", ParamContractType = "TEXT", FlagActive = true },
                    new SubmissionFormZns { SubFormCode = "SUB-ZALO-ZNS-HD", ParamContractCodeZNS = "contract_no", SourceDataType = "SYS", ParamContractCode = "CONTRACTNO", ParamContractName = "ContractNo", ParamContractType = "TEXT", FlagActive = true },
                    new SubmissionFormZns { SubFormCode = "SUB-ZALO-ZNS-HD", ParamContractCodeZNS = "hotline", SourceDataType = "INPUT", ParamValue = "1900-636-000", FlagActive = true }
                ]
            };

            var sfZaloZnsOtp = new SubmissionForm
            {
                SubFormCode = "SUB-ZALO-ZNS-OTP",
                SubFormName = "Mẫu ZNS gửi OTP qua SĐT",
                OrgID = TenantContext.DefaultOrgId.ToString(),
                ChannelType = "ZALO",
                BulletinType = "OTP",
                IDZNS = "ZNS-OTP-001",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed",
                ZnsParams =
                [
                    new SubmissionFormZns { SubFormCode = "SUB-ZALO-ZNS-OTP", ParamContractCodeZNS = "otp", SourceDataType = "SYS", ParamContractCode = "OTPCODE", ParamContractName = "OTPCode", ParamContractType = "TEXT", FlagActive = true }
                ]
            };

            db.SubmissionForms.AddRange(sfEmailHd, sfEmailOtp, sfSmsHd, sfSmsOtp, sfZaloMsg, sfZaloZnsHd, sfZaloZnsOtp);
            await db.SaveChangesAsync();
        }

        // 3. Cấu hình kênh gửi (Mst_Channel / Email / SMS / Zalo)
        if (!await db.ChannelConfigs.AnyAsync())
        {
            db.ChannelConfigs.Add(new ChannelConfig
            {
                OrgID = TenantContext.DefaultOrgId.ToString(),
                NetworkID = "HTC-NET",
                ChannelTypeContract = "EMAIL",
                ChannelTypeOTP = "EMAIL",
                ChannelTypeAccessKey = "EMAIL",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
        if (!await db.ChannelEmailConfigs.AnyAsync())
        {
            db.ChannelEmailConfigs.Add(new ChannelEmailConfig
            {
                OrgID = TenantContext.DefaultOrgId.ToString(),
                SubFormCodeEmailContract = "SUB-EMAIL-HD",
                SubFormCodeEmailOTP = "SUB-EMAIL-OTP",
                SubFormCodeEmailAccessKey = "SUB-EMAIL-HD",
                MailFrom = "noreply@qcontract.vn",
                DisplayNameMailFrom = "QContract eSign (HTC)",
                APIsSendMail = "https://mail.minicontract.vn/api/send",
                SolutionCodeSendMail = "QCONTRACT",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
        if (!await db.ChannelSmsConfigs.AnyAsync())
        {
            db.ChannelSmsConfigs.Add(new ChannelSmsConfig
            {
                OrgID = TenantContext.DefaultOrgId.ToString(),
                SubFormCodeContractSMS = "SUB-SMS-HD",
                SubFormCodeSMSOTP = "SUB-SMS-OTP",
                SubFormCodeSMSAccessKey = "SUB-SMS-HD",
                SMSBrandName = "QCONTRACT",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
        if (!await db.ChannelZaloConfigs.AnyAsync())
        {
            db.ChannelZaloConfigs.Add(new ChannelZaloConfig
            {
                OrgID = TenantContext.DefaultOrgId.ToString(),
                SubFormCodeContractZaloUserId = "SUB-ZALO-MSG",
                SubFormCodeContractPhone = "SUB-ZALO-ZNS-HD",
                SubFormCodeOTP = "SUB-ZALO-ZNS-OTP",
                SubFormCodeAccessKeyZaloUserId = "SUB-ZALO-MSG",
                SubFormCodeAccessKeyPhone = "SUB-ZALO-ZNS-HD",
                AppID = "ZALO-APP-DEMO",
                ZaloOAID = "284910384910",
                FlagIsConnect = true,
                moa_OAID = "284910384910",
                moa_OAName = "HTC QContract Official",
                moa_OAAvatar = "",
                FlagActive = true,
                LogLUDTimeUTC = DateTime.UtcNow,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        // 4. Nhóm cấu hình hiển thị số thập phân (Mst_ColumnConfigGroup)
        if (!await db.ColumnConfigGroups.AnyAsync())
        {
            db.ColumnConfigGroups.AddRange(
                new ColumnConfigGroup { ColumnConfigGrpCode = "QTY", OrgID = TenantContext.DefaultOrgId.ToString(), NetworkID = "HTC-NET", ColumnGrpName = "Số lượng", ColumnGrpFormat = 2, ColumnGrpDesc = "Định dạng hiển thị số lượng hàng hóa", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new ColumnConfigGroup { ColumnConfigGrpCode = "PRICE", OrgID = TenantContext.DefaultOrgId.ToString(), NetworkID = "HTC-NET", ColumnGrpName = "Đơn giá", ColumnGrpFormat = 0, ColumnGrpDesc = "Định dạng đơn giá VNĐ", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new ColumnConfigGroup { ColumnConfigGrpCode = "AMOUNT", OrgID = TenantContext.DefaultOrgId.ToString(), NetworkID = "HTC-NET", ColumnGrpName = "Thành tiền", ColumnGrpFormat = 0, ColumnGrpDesc = "Định dạng thành tiền tổng hợp", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new ColumnConfigGroup { ColumnConfigGrpCode = "EXRATE", OrgID = TenantContext.DefaultOrgId.ToString(), NetworkID = "HTC-NET", ColumnGrpName = "Tỷ giá ngoại tệ", ColumnGrpFormat = 4, ColumnGrpDesc = "Số chữ số thập phân cho tỷ giá", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        // 5. Phân quyền Sys_Object / Sys_ObjectFunction / Sys_Group / Sys_Access
        if (!await db.SysObjects.AnyAsync())
        {
            db.SysObjects.AddRange(
                new SysObject { ObjectCode = "MENU_QL_HOP_DONG", ObjectName = "Quản lý hợp đồng điện tử", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "MENU_MNG_MST_CHANNEL", ObjectName = "Cấu hình kênh gửi", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "MENU_QL_MAU_ND_GUI", ObjectName = "Quản lý mẫu nội dung gửi", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "MENU_QL_LY_DO_CDHD", ObjectName = "Quản lý lý do chấm dứt HĐ", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "MENU_QL_CAU_HINH_HIEN_THI_SO_THAP_PHAN", ObjectName = "Cấu hình hiển thị số thập phân", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "MENU_QL_NHOM_NGUOI_DUNG", ObjectName = "Quản lý nhóm người dùng", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = true },
                new SysObject { ObjectCode = "BTN_CONTRACT_CREATE", ObjectName = "Tạo mới hợp đồng", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_CONTRACT_SIGN", ObjectName = "Ký số hợp đồng", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_UPDATE_MST_CHANNEL", ObjectName = "Lưu cấu hình kênh gửi", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_SUBMISSION_FORM_SAVE", ObjectName = "Lưu mẫu nội dung gửi", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_MST_FINISHEDCONTRACTREASON_CREATE", ObjectName = "Tạo mới lý do kết thúc HĐ", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_MST_FINISHEDCONTRACTREASON_UPDATE", ObjectName = "Sửa lý do kết thúc HĐ", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_QL_CAU_HINH_HIEN_THI_SO_THAP_PHAN_SUA", ObjectName = "Sửa cấu hình số thập phân", ServiceCode = "QCONTRACT", ObjectType = "FUNC", FlagActive = true },
                new SysObject { ObjectCode = "BTN_QL_NHOM_ND_GAN_MENU_BUTTON_VAO_NHOM", ObjectName = "Gán Menu/Button vào nhóm", ServiceCode = "QCONTRACT", ObjectType = "BUTTON", FlagExecModal = true, FlagActive = true }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysObjectFunctions.AnyAsync())
        {
            db.SysObjectFunctions.AddRange(
                new SysObjectFunction { MenuObjectCode = "MENU_QL_HOP_DONG", FunctionObjectCode = "BTN_CONTRACT_CREATE" },
                new SysObjectFunction { MenuObjectCode = "MENU_QL_HOP_DONG", FunctionObjectCode = "BTN_CONTRACT_SIGN" },
                new SysObjectFunction { MenuObjectCode = "MENU_MNG_MST_CHANNEL", FunctionObjectCode = "BTN_UPDATE_MST_CHANNEL" },
                new SysObjectFunction { MenuObjectCode = "MENU_QL_MAU_ND_GUI", FunctionObjectCode = "BTN_SUBMISSION_FORM_SAVE" },
                new SysObjectFunction { MenuObjectCode = "MENU_QL_LY_DO_CDHD", FunctionObjectCode = "BTN_MST_FINISHEDCONTRACTREASON_CREATE" },
                new SysObjectFunction { MenuObjectCode = "MENU_QL_LY_DO_CDHD", FunctionObjectCode = "BTN_MST_FINISHEDCONTRACTREASON_UPDATE" },
                new SysObjectFunction { MenuObjectCode = "MENU_QL_CAU_HINH_HIEN_THI_SO_THAP_PHAN", FunctionObjectCode = "BTN_QL_CAU_HINH_HIEN_THI_SO_THAP_PHAN_SUA" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysGroups.AnyAsync())
        {
            db.SysGroups.AddRange(
                new SysGroup { GroupCode = "GRP_ADMIN", GroupName = "Quản trị hệ thống", MST = "0100112233", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new SysGroup { GroupCode = "GRP_LEGAL", GroupName = "Pháp chế & Soạn thảo HĐ", MST = "0100112233", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" },
                new SysGroup { GroupCode = "GRP_SIGNER", GroupName = "Ban Giám đốc ký số", MST = "0100112233", FlagActive = true, LogLUDTimeUTC = DateTime.UtcNow, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysAccesses.AnyAsync())
        {
            db.SysAccesses.AddRange(
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "MENU_QL_HOP_DONG", so_ObjectCode = "MENU_QL_HOP_DONG", so_ObjectName = "Quản lý hợp đồng điện tử", so_ObjectType = "MENU", so_FlagActive = true },
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "BTN_CONTRACT_CREATE", so_ObjectCode = "BTN_CONTRACT_CREATE", so_ObjectName = "Tạo mới hợp đồng", so_ObjectType = "FUNC", so_FlagActive = true },
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "BTN_CONTRACT_SIGN", so_ObjectCode = "BTN_CONTRACT_SIGN", so_ObjectName = "Ký số hợp đồng", so_ObjectType = "FUNC", so_FlagActive = true },
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "MENU_MNG_MST_CHANNEL", so_ObjectCode = "MENU_MNG_MST_CHANNEL", so_ObjectName = "Cấu hình kênh gửi", so_ObjectType = "MENU", so_FlagActive = true },
                new SysAccess { GroupCode = "GRP_LEGAL", ObjectCode = "MENU_QL_HOP_DONG", so_ObjectCode = "MENU_QL_HOP_DONG", so_ObjectName = "Quản lý hợp đồng điện tử", so_ObjectType = "MENU", so_FlagActive = true },
                new SysAccess { GroupCode = "GRP_LEGAL", ObjectCode = "BTN_CONTRACT_CREATE", so_ObjectCode = "BTN_CONTRACT_CREATE", so_ObjectName = "Tạo mới hợp đồng", so_ObjectType = "FUNC", so_FlagActive = true }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();

        var ddls = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "ChannelConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ChannelConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "NetworkID" TEXT NULL,
                "ChannelTypeContract" TEXT NULL,
                "ChannelTypeOTP" TEXT NULL,
                "ChannelTypeAccessKey" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ChannelEmailConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ChannelEmailConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "SubFormCodeEmailContract" TEXT NULL,
                "SubFormCodeEmailOTP" TEXT NULL,
                "SubFormCodeEmailAccessKey" TEXT NULL,
                "MailFrom" TEXT NULL,
                "APIsSendMail" TEXT NULL,
                "ApiKeySendMail" TEXT NULL,
                "SolutionCodeSendMail" TEXT NULL,
                "DisplayNameMailFrom" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ChannelSmsConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ChannelSmsConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "SubFormCodeContractSMS" TEXT NULL,
                "SubFormCodeSMSOTP" TEXT NULL,
                "SubFormCodeSMSAccessKey" TEXT NULL,
                "SMSBrandName" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ChannelZaloConfigs" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ChannelZaloConfigs" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SourceOrgID" TEXT NULL,
                "SubFormCodeContractZaloUserId" TEXT NULL,
                "SubFormCodeContractPhone" TEXT NULL,
                "SubFormCodeOTP" TEXT NULL,
                "SubFormCodeAccessKeyZaloUserId" TEXT NULL,
                "SubFormCodeAccessKeyPhone" TEXT NULL,
                "AppID" TEXT NULL,
                "ZaloOAID" TEXT NULL,
                "RefreshToken" TEXT NULL,
                "AccessToken" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL,
                "FlagIsCustomApp" INTEGER NOT NULL DEFAULT 0,
                "FlagIsConnect" INTEGER NOT NULL DEFAULT 0,
                "AccessCode" TEXT NULL,
                "AppSecret" TEXT NULL,
                "AccessCodeVerify" TEXT NULL,
                "moa_OAID" TEXT NULL,
                "moa_OAName" TEXT NULL,
                "moa_OAAvatar" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ColumnConfigGroups" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ColumnConfigGroups" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ColumnConfigGrpCode" TEXT NOT NULL DEFAULT '',
                "SourceOrgID" TEXT NULL,
                "NetworkID" TEXT NULL,
                "ColumnGrpName" TEXT NOT NULL DEFAULT '',
                "ColumnGrpFormat" INTEGER NOT NULL DEFAULT 0,
                "ColumnGrpDesc" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ColumnConfigGroups_OrgId_ColumnConfigGrpCode\" ON \"ColumnConfigGroups\" (\"OrgId\", \"ColumnConfigGrpCode\");",
            """
            CREATE TABLE IF NOT EXISTS "SubmissionForms" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SubmissionForms" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SubFormCode" TEXT NOT NULL DEFAULT '',
                "SubFormName" TEXT NOT NULL DEFAULT '',
                "SourceOrgID" TEXT NULL,
                "ChannelType" TEXT NOT NULL DEFAULT 'EMAIL',
                "BulletinType" TEXT NOT NULL DEFAULT 'CONTRACT',
                "IDZNS" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SubmissionForms_OrgId_SubFormCode\" ON \"SubmissionForms\" (\"OrgId\", \"SubFormCode\");",
            """
            CREATE TABLE IF NOT EXISTS "SubmissionFormMessages" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SubmissionFormMessages" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SubmissionFormId" INTEGER NOT NULL,
                "SubFormCode" TEXT NOT NULL DEFAULT '',
                "Message" TEXT NULL,
                "SubTitle" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "SubmissionFormZnsItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SubmissionFormZnsItems" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "SubmissionFormId" INTEGER NOT NULL,
                "SubFormCode" TEXT NOT NULL DEFAULT '',
                "ParamContractCodeZNS" TEXT NOT NULL DEFAULT '',
                "SourceDataType" TEXT NULL,
                "ParamContractCode" TEXT NULL,
                "ParamValue" TEXT NULL,
                "ParamContractName" TEXT NULL,
                "ParamContractType" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            """
            CREATE TABLE IF NOT EXISTS "ParamContractSubmissForms" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ParamContractSubmissForms" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ParamContractCode" TEXT NOT NULL DEFAULT '',
                "ParamContractName" TEXT NOT NULL DEFAULT '',
                "ParamContractType" TEXT NULL,
                "ParamContractDes" TEXT NULL,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ParamContractSubmissForms_OrgId_ParamContractCode\" ON \"ParamContractSubmissForms\" (\"OrgId\", \"ParamContractCode\");",
            """
            CREATE TABLE IF NOT EXISTS "SysObjects" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysObjects" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ObjectCode" TEXT NOT NULL DEFAULT '',
                "ObjectName" TEXT NOT NULL DEFAULT '',
                "ServiceCode" TEXT NULL,
                "ObjectType" TEXT NOT NULL DEFAULT 'MENU',
                "FlagExecModal" INTEGER NOT NULL DEFAULT 0,
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjects_OrgId_ObjectCode\" ON \"SysObjects\" (\"OrgId\", \"ObjectCode\");",
            """
            CREATE TABLE IF NOT EXISTS "SysObjectFunctions" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysObjectFunctions" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "MenuObjectCode" TEXT NOT NULL DEFAULT '',
                "FunctionObjectCode" TEXT NOT NULL DEFAULT '',
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjectFunctions_OrgId_MenuObjectCode_FunctionObjectCode\" ON \"SysObjectFunctions\" (\"OrgId\", \"MenuObjectCode\", \"FunctionObjectCode\");",
            """
            CREATE TABLE IF NOT EXISTS "SysGroups" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysGroups" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "GroupCode" TEXT NOT NULL DEFAULT '',
                "GroupName" TEXT NOT NULL DEFAULT '',
                "FlagActive" INTEGER NOT NULL DEFAULT 1,
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL,
                "MST" TEXT NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysGroups_OrgId_GroupCode\" ON \"SysGroups\" (\"OrgId\", \"GroupCode\");",
            """
            CREATE TABLE IF NOT EXISTS "SysAccesses" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_SysAccesses" PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "GroupCode" TEXT NOT NULL DEFAULT '',
                "ObjectCode" TEXT NOT NULL DEFAULT '',
                "LogLUDTimeUTC" TEXT NULL,
                "LogLUBy" TEXT NULL,
                "so_ObjectCode" TEXT NULL,
                "so_ObjectName" TEXT NULL,
                "so_ServiceCode" TEXT NULL,
                "so_ObjectType" TEXT NULL,
                "so_FlagExecModal" INTEGER NULL,
                "so_FlagActive" INTEGER NULL
            );
            """,
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysAccesses_OrgId_GroupCode_ObjectCode\" ON \"SysAccesses\" (\"OrgId\", \"GroupCode\", \"ObjectCode\");"
        };

        foreach (var ddl in ddls)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = ddl;
            await cmd.ExecuteNonQueryAsync();
        }

        // Bổ sung 3 cột mới trên FinishedContractReasons nếu DB cũ đã tồn tại
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(\"FinishedContractReasons\");";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) existing.Add(reader.GetString(1));
        }
        if (existing.Count > 0)
        {
            foreach (var (name, sqliteType, _) in FinishedReasonExtraCols)
            {
                if (existing.Contains(name)) continue;
                await using var alter = conn.CreateCommand();
                alter.CommandText = $"ALTER TABLE \"FinishedContractReasons\" ADD COLUMN \"{name}\" {sqliteType};";
                await alter.ExecuteNonQueryAsync();
            }
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minicontract.\"ChannelConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"NetworkID\" text NULL, \"ChannelTypeContract\" text NULL, \"ChannelTypeOTP\" text NULL, \"ChannelTypeAccessKey\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ChannelEmailConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"SubFormCodeEmailContract\" text NULL, \"SubFormCodeEmailOTP\" text NULL, \"SubFormCodeEmailAccessKey\" text NULL, \"MailFrom\" text NULL, \"APIsSendMail\" text NULL, \"ApiKeySendMail\" text NULL, \"SolutionCodeSendMail\" text NULL, \"DisplayNameMailFrom\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ChannelSmsConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"SubFormCodeContractSMS\" text NULL, \"SubFormCodeSMSOTP\" text NULL, \"SubFormCodeSMSAccessKey\" text NULL, \"SMSBrandName\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ChannelZaloConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SourceOrgID\" text NULL, \"SubFormCodeContractZaloUserId\" text NULL, \"SubFormCodeContractPhone\" text NULL, \"SubFormCodeOTP\" text NULL, \"SubFormCodeAccessKeyZaloUserId\" text NULL, \"SubFormCodeAccessKeyPhone\" text NULL, \"AppID\" text NULL, \"ZaloOAID\" text NULL, \"RefreshToken\" text NULL, \"AccessToken\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL, \"FlagIsCustomApp\" boolean NOT NULL DEFAULT false, \"FlagIsConnect\" boolean NOT NULL DEFAULT false, \"AccessCode\" text NULL, \"AppSecret\" text NULL, \"AccessCodeVerify\" text NULL, \"moa_OAID\" text NULL, \"moa_OAName\" text NULL, \"moa_OAAvatar\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ColumnConfigGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ColumnConfigGrpCode\" text NOT NULL DEFAULT '', \"SourceOrgID\" text NULL, \"NetworkID\" text NULL, \"ColumnGrpName\" text NOT NULL DEFAULT '', \"ColumnGrpFormat\" integer NOT NULL DEFAULT 0, \"ColumnGrpDesc\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ColumnConfigGroups_OrgId_ColumnConfigGrpCode\" ON minicontract.\"ColumnConfigGroups\" (\"OrgId\", \"ColumnConfigGrpCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SubmissionForms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SubFormCode\" text NOT NULL DEFAULT '', \"SubFormName\" text NOT NULL DEFAULT '', \"SourceOrgID\" text NULL, \"ChannelType\" text NOT NULL DEFAULT 'EMAIL', \"BulletinType\" text NOT NULL DEFAULT 'CONTRACT', \"IDZNS\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SubmissionForms_OrgId_SubFormCode\" ON minicontract.\"SubmissionForms\" (\"OrgId\", \"SubFormCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SubmissionFormMessages\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SubmissionFormId\" integer NOT NULL, \"SubFormCode\" text NOT NULL DEFAULT '', \"Message\" text NULL, \"SubTitle\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SubmissionFormZnsItems\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SubmissionFormId\" integer NOT NULL, \"SubFormCode\" text NOT NULL DEFAULT '', \"ParamContractCodeZNS\" text NOT NULL DEFAULT '', \"SourceDataType\" text NULL, \"ParamContractCode\" text NULL, \"ParamValue\" text NULL, \"ParamContractName\" text NULL, \"ParamContractType\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minicontract.\"ParamContractSubmissForms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ParamContractCode\" text NOT NULL DEFAULT '', \"ParamContractName\" text NOT NULL DEFAULT '', \"ParamContractType\" text NULL, \"ParamContractDes\" text NULL, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_ParamContractSubmissForms_OrgId_ParamContractCode\" ON minicontract.\"ParamContractSubmissForms\" (\"OrgId\", \"ParamContractCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysObjects\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ObjectCode\" text NOT NULL DEFAULT '', \"ObjectName\" text NOT NULL DEFAULT '', \"ServiceCode\" text NULL, \"ObjectType\" text NOT NULL DEFAULT 'MENU', \"FlagExecModal\" boolean NOT NULL DEFAULT false, \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjects_OrgId_ObjectCode\" ON minicontract.\"SysObjects\" (\"OrgId\", \"ObjectCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysObjectFunctions\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MenuObjectCode\" text NOT NULL DEFAULT '', \"FunctionObjectCode\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjectFunctions_OrgId_MenuObjectCode_FunctionObjectCode\" ON minicontract.\"SysObjectFunctions\" (\"OrgId\", \"MenuObjectCode\", \"FunctionObjectCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GroupCode\" text NOT NULL DEFAULT '', \"GroupName\" text NOT NULL DEFAULT '', \"FlagActive\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL, \"MST\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysGroups_OrgId_GroupCode\" ON minicontract.\"SysGroups\" (\"OrgId\", \"GroupCode\")",
            "CREATE TABLE IF NOT EXISTS minicontract.\"SysAccesses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GroupCode\" text NOT NULL DEFAULT '', \"ObjectCode\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" timestamp NULL, \"LogLUBy\" text NULL, \"so_ObjectCode\" text NULL, \"so_ObjectName\" text NULL, \"so_ServiceCode\" text NULL, \"so_ObjectType\" text NULL, \"so_FlagExecModal\" boolean NULL, \"so_FlagActive\" boolean NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysAccesses_OrgId_GroupCode_ObjectCode\" ON minicontract.\"SysAccesses\" (\"OrgId\", \"GroupCode\", \"ObjectCode\")",
        };
        var tables = new[]
        {
            "ChannelConfigs", "ChannelEmailConfigs", "ChannelSmsConfigs", "ChannelZaloConfigs",
            "ColumnConfigGroups", "SubmissionForms", "SubmissionFormMessages", "SubmissionFormZnsItems",
            "ParamContractSubmissForms", "SysObjects", "SysObjectFunctions", "SysGroups", "SysAccesses"
        };
        foreach (var t in tables)
            sql.Add($"ALTER TABLE minicontract.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var (name, _, pgType) in FinishedReasonExtraCols)
            sql.Add($"ALTER TABLE minicontract.\"FinishedContractReasons\" ADD COLUMN IF NOT EXISTS \"{name}\" {pgType}");
        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("TB DDL: " + ex.Message); }
    }
}
