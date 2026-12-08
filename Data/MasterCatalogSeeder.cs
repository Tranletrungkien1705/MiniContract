using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

/// <summary>
/// Migration &amp; Seed idempotent cho danh mục Master mở rộng (SQLite + PostgreSQL).
/// </summary>
public static class MasterCatalogSeeder
{
    public static async Task MigrateAsync(AppDbContext db)
    {
        if (db.Database.IsSqlite())
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
            var ddls = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS "MasterChannelItems" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_MasterChannelItems" PRIMARY KEY AUTOINCREMENT,
                    "OrgId" TEXT NOT NULL,
                    "ChannelCode" TEXT NOT NULL DEFAULT '',
                    "ChannelType" TEXT NOT NULL DEFAULT 'EMAIL',
                    "ChannelName" TEXT NOT NULL DEFAULT '',
                    "ProviderName" TEXT NULL,
                    "AccountOrSender" TEXT NULL,
                    "FormCodeContract" TEXT NULL,
                    "FormCodeOTP" TEXT NULL,
                    "FormCodeAccessKey" TEXT NULL,
                    "AppIdOrApiKey" TEXT NULL,
                    "OaIdOrBrandName" TEXT NULL,
                    "EndpointUrl" TEXT NULL,
                    "FlagConnect" INTEGER NOT NULL DEFAULT 1,
                    "FlagDefault" INTEGER NOT NULL DEFAULT 0,
                    "FlagActive" INTEGER NOT NULL DEFAULT 1,
                    "Remark" TEXT NULL,
                    "CreatedAt" TEXT NOT NULL DEFAULT '',
                    "UpdatedAt" TEXT NULL,
                    "LUBy" TEXT NULL
                );
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MasterChannelItems_OrgId_ChannelCode\" ON \"MasterChannelItems\" (\"OrgId\", \"ChannelCode\");"
            };
            foreach (var sql in ddls)
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync();
            }
            return;
        }

        if (db.Database.IsNpgsql())
        {
            var pgDdls = new[]
            {
                """
                CREATE TABLE IF NOT EXISTS minicontract."MasterChannelItems" (
                    "Id" serial PRIMARY KEY,
                    "OrgId" uuid NOT NULL,
                    "ChannelCode" text NOT NULL DEFAULT '',
                    "ChannelType" text NOT NULL DEFAULT 'EMAIL',
                    "ChannelName" text NOT NULL DEFAULT '',
                    "ProviderName" text NULL,
                    "AccountOrSender" text NULL,
                    "FormCodeContract" text NULL,
                    "FormCodeOTP" text NULL,
                    "FormCodeAccessKey" text NULL,
                    "AppIdOrApiKey" text NULL,
                    "OaIdOrBrandName" text NULL,
                    "EndpointUrl" text NULL,
                    "FlagConnect" boolean NOT NULL DEFAULT true,
                    "FlagDefault" boolean NOT NULL DEFAULT false,
                    "FlagActive" boolean NOT NULL DEFAULT true,
                    "Remark" text NULL,
                    "CreatedAt" timestamp NOT NULL DEFAULT now(),
                    "UpdatedAt" timestamp NULL,
                    "LUBy" text NULL
                )
                """,
                "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MasterChannelItems_OrgId_ChannelCode\" ON minicontract.\"MasterChannelItems\" (\"OrgId\", \"ChannelCode\")"
            };
            foreach (var sql in pgDdls)
            {
                try { await db.Database.ExecuteSqlRawAsync(sql); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("MasterCatalog PG DDL: " + ex.Message); }
            }
        }
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        await MigrateAsync(db);
        if (await db.MasterChannelItems.AnyAsync()) return;

        var now = DateTime.UtcNow;
        db.MasterChannelItems.AddRange(
            new MasterChannelItem
            {
                ChannelCode = "CH-EMAIL-DEFAULT",
                ChannelType = "EMAIL",
                ChannelName = "Kênh Email SMTP Doanh nghiệp (Chính)",
                ProviderName = "Amazon SES / SMTP",
                AccountOrSender = "contract@minicontract.vn",
                FormCodeContract = "SUB-EMAIL-HD",
                FormCodeOTP = "SUB-EMAIL-OTP",
                FormCodeAccessKey = "SUB-EMAIL-HD",
                AppIdOrApiKey = "SES-KEY-PROD-01",
                OaIdOrBrandName = "MiniContract eSign",
                EndpointUrl = "https://mail-api.minicontract.vn/v1/send",
                FlagConnect = true,
                FlagDefault = true,
                FlagActive = true,
                Remark = "Kênh mặc định gửi hợp đồng và OTP qua Email",
                CreatedAt = now,
                UpdatedAt = now,
                LUBy = "seed"
            },
            new MasterChannelItem
            {
                ChannelCode = "CH-EMAIL-BACKUP",
                ChannelType = "EMAIL",
                ChannelName = "Kênh Email Dự phòng (Thông báo kết thúc HĐ)",
                ProviderName = "SendGrid Relay",
                AccountOrSender = "noreply@minicontract.vn",
                FormCodeContract = "SUB-EMAIL-HD",
                FormCodeOTP = "SUB-EMAIL-OTP",
                FormCodeAccessKey = "SUB-EMAIL-HD",
                AppIdOrApiKey = "SG-KEY-BACKUP-02",
                OaIdOrBrandName = "QContract Notification",
                EndpointUrl = "https://api.sendgrid.com/v3/mail/send",
                FlagConnect = true,
                FlagDefault = false,
                FlagActive = true,
                Remark = "Kênh dự phòng khi kênh Email chính quá tải",
                CreatedAt = now,
                UpdatedAt = now,
                LUBy = "seed"
            },
            new MasterChannelItem
            {
                ChannelCode = "CH-SMS-VIETTEL",
                ChannelType = "SMS",
                ChannelName = "Kênh SMS Brandname Viettel (OTP & Ký HĐ)",
                ProviderName = "Viettel SMS Brandname",
                AccountOrSender = "QCONTRACT",
                FormCodeContract = "SUB-SMS-HD",
                FormCodeOTP = "SUB-SMS-OTP",
                FormCodeAccessKey = "SUB-SMS-HD",
                AppIdOrApiKey = "VT-SMS-01",
                OaIdOrBrandName = "QCONTRACT",
                EndpointUrl = "https://sms-gw.viettel.vn/api/send",
                FlagConnect = true,
                FlagDefault = true,
                FlagActive = true,
                Remark = "Gửi SMS OTP và link ký hợp đồng qua đầu số Viettel",
                CreatedAt = now,
                UpdatedAt = now,
                LUBy = "seed"
            },
            new MasterChannelItem
            {
                ChannelCode = "CH-SMS-VNPT",
                ChannelType = "SMS",
                ChannelName = "Kênh SMS Brandname VNPT",
                ProviderName = "VNPT eSMS",
                AccountOrSender = "MINICONTRACT",
                FormCodeContract = "SUB-SMS-HD",
                FormCodeOTP = "SUB-SMS-OTP",
                FormCodeAccessKey = "SUB-SMS-HD",
                AppIdOrApiKey = "VNPT-SMS-02",
                OaIdOrBrandName = "MINICONTRACT",
                EndpointUrl = "https://esms.vnpt.vn/api/v2/send",
                FlagConnect = true,
                FlagDefault = false,
                FlagActive = true,
                Remark = "Kênh SMS dự phòng nhà mạng VNPT",
                CreatedAt = now,
                UpdatedAt = now,
                LUBy = "seed"
            },
            new MasterChannelItem
            {
                ChannelCode = "CH-ZALO-OA-MAIN",
                ChannelType = "ZALO",
                ChannelName = "Zalo OA Chính thức — QContract eSign",
                ProviderName = "Zalo Official Account",
                AccountOrSender = "ZaloOA-QContract",
                FormCodeContract = "SUB-ZALO-MSG",
                FormCodeOTP = "SUB-ZALO-ZNS-OTP",
                FormCodeAccessKey = "SUB-ZALO-ZNS-HD",
                AppIdOrApiKey = "429108551920441",
                OaIdOrBrandName = "284910293847110",
                EndpointUrl = "https://openapi.zalo.me/v3.0/oa/message/cs",
                FlagConnect = true,
                FlagDefault = true,
                FlagActive = true,
                Remark = "Kết nối Zalo OA gửi tin nhắn tương tác hợp đồng",
                CreatedAt = now,
                UpdatedAt = now,
                LUBy = "seed"
            },
            new MasterChannelItem
            {
                ChannelCode = "CH-ZALO-ZNS-OTP",
                ChannelType = "ZALO",
                ChannelName = "Zalo ZNS Template OTP & Thông báo ký",
                ProviderName = "Zalo Notification Service (ZNS)",
                AccountOrSender = "ZNS-Gateway",
                FormCodeContract = "SUB-ZALO-ZNS-HD",
                FormCodeOTP = "SUB-ZALO-ZNS-OTP",
                FormCodeAccessKey = "SUB-ZALO-ZNS-HD",
                AppIdOrApiKey = "429108551920441",
                OaIdOrBrandName = "284910293847110",
                EndpointUrl = "https://business.openapi.zalo.me/message/template",
                FlagConnect = true,
                FlagDefault = false,
                FlagActive = true,
                Remark = "Gửi thông báo ZNS theo SĐT đối tác khi chưa quan tâm OA",
                CreatedAt = now,
                UpdatedAt = now,
                LUBy = "seed"
            }
        );
        await db.SaveChangesAsync();
    }
}
