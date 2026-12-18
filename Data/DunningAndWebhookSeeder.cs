using System.Data;
using Microsoft.EntityFrameworkCore;
using MiniContract.Models;
using MiniContract.Services;

namespace MiniContract.Data;

/// <summary>
/// Khởi tạo DDL (SQLite &amp; PostgreSQL) và dữ liệu mẫu cho Dunning/Overdue và Webhook/DLQ Inspector.
/// </summary>
public static class DunningAndWebhookSeeder
{
    private static readonly string[] SqliteDdl =
    [
        """
        CREATE TABLE IF NOT EXISTS "DunningSchedules" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_DunningSchedules" PRIMARY KEY AUTOINCREMENT,
            "OrgId" TEXT NOT NULL,
            "ScheduleCode" TEXT NOT NULL DEFAULT '',
            "Name" TEXT NOT NULL DEFAULT '',
            "PolicyCode" TEXT NOT NULL DEFAULT 'STANDARD',
            "CadenceDaysCsv" TEXT NOT NULL DEFAULT '3,7,14,30',
            "GracePeriodDays" INTEGER NOT NULL DEFAULT 3,
            "DailyLateFeePct" TEXT NOT NULL DEFAULT '0.05',
            "FlatLateFeeVnd" TEXT NOT NULL DEFAULT '0',
            "MaxLateFeePct" TEXT NOT NULL DEFAULT '8.0',
            "Channel" TEXT NOT NULL DEFAULT 'EMAIL',
            "SubjectTemplate" TEXT NOT NULL DEFAULT '',
            "BodyTemplate" TEXT NOT NULL DEFAULT '',
            "IsActive" INTEGER NOT NULL DEFAULT 1,
            "CreatedAtUtc" TEXT NOT NULL DEFAULT '',
            "UpdatedAtUtc" TEXT NOT NULL DEFAULT ''
        );
        """,
        """
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_DunningSchedules_OrgId_ScheduleCode"
        ON "DunningSchedules" ("OrgId", "ScheduleCode");
        """,
        """
        CREATE TABLE IF NOT EXISTS "DunningExecutionLogs" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_DunningExecutionLogs" PRIMARY KEY AUTOINCREMENT,
            "OrgId" TEXT NOT NULL,
            "ScheduleId" INTEGER NOT NULL DEFAULT 0,
            "ScheduleCode" TEXT NOT NULL DEFAULT '',
            "TargetType" TEXT NOT NULL DEFAULT 'INVOICE',
            "TargetId" INTEGER NOT NULL DEFAULT 0,
            "TargetCode" TEXT NOT NULL DEFAULT '',
            "CustomerName" TEXT NOT NULL DEFAULT '',
            "CustomerEmail" TEXT NOT NULL DEFAULT '',
            "DaysOverdue" INTEGER NOT NULL DEFAULT 0,
            "CadenceDay" INTEGER NOT NULL DEFAULT 0,
            "PrincipalVnd" TEXT NOT NULL DEFAULT '0',
            "LateFeeVnd" TEXT NOT NULL DEFAULT '0',
            "TotalDueVnd" TEXT NOT NULL DEFAULT '0',
            "Channel" TEXT NOT NULL DEFAULT 'EMAIL',
            "Status" TEXT NOT NULL DEFAULT 'Sent',
            "Message" TEXT NOT NULL DEFAULT '',
            "ExecutedAtUtc" TEXT NOT NULL DEFAULT ''
        );
        """,
        """
        CREATE INDEX IF NOT EXISTS "IX_DunningExecutionLogs_OrgId_ExecutedAtUtc"
        ON "DunningExecutionLogs" ("OrgId", "ExecutedAtUtc");
        """,
        """
        CREATE TABLE IF NOT EXISTS "DunningPauseStates" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_DunningPauseStates" PRIMARY KEY AUTOINCREMENT,
            "OrgId" TEXT NOT NULL,
            "TargetType" TEXT NOT NULL DEFAULT 'CONTRACT',
            "TargetId" INTEGER NOT NULL DEFAULT 0,
            "TargetCode" TEXT NOT NULL DEFAULT '',
            "IsPaused" INTEGER NOT NULL DEFAULT 1,
            "Reason" TEXT NULL,
            "PausedBy" TEXT NOT NULL DEFAULT 'system',
            "UpdatedAtUtc" TEXT NOT NULL DEFAULT ''
        );
        """,
        """
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_DunningPauseStates_OrgId_TargetType_TargetId"
        ON "DunningPauseStates" ("OrgId", "TargetType", "TargetId");
        """,
        """
        CREATE TABLE IF NOT EXISTS "WebhookEndpoints" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_WebhookEndpoints" PRIMARY KEY AUTOINCREMENT,
            "OrgId" TEXT NOT NULL,
            "EndpointCode" TEXT NOT NULL DEFAULT '',
            "Name" TEXT NOT NULL DEFAULT '',
            "TargetUrl" TEXT NOT NULL DEFAULT '',
            "SecretKey" TEXT NOT NULL DEFAULT '',
            "EventsCsv" TEXT NOT NULL DEFAULT '',
            "IsActive" INTEGER NOT NULL DEFAULT 1,
            "TimeoutSeconds" INTEGER NOT NULL DEFAULT 10,
            "MaxRetries" INTEGER NOT NULL DEFAULT 3,
            "CreatedAtUtc" TEXT NOT NULL DEFAULT '',
            "UpdatedAtUtc" TEXT NOT NULL DEFAULT ''
        );
        """,
        """
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_WebhookEndpoints_OrgId_EndpointCode"
        ON "WebhookEndpoints" ("OrgId", "EndpointCode");
        """,
        """
        CREATE TABLE IF NOT EXISTS "WebhookDeliveryAttempts" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_WebhookDeliveryAttempts" PRIMARY KEY AUTOINCREMENT,
            "OrgId" TEXT NOT NULL,
            "EndpointId" INTEGER NOT NULL DEFAULT 0,
            "EndpointCode" TEXT NOT NULL DEFAULT '',
            "TargetUrl" TEXT NOT NULL DEFAULT '',
            "EventType" TEXT NOT NULL DEFAULT '',
            "EventId" TEXT NOT NULL DEFAULT '',
            "PayloadJson" TEXT NOT NULL DEFAULT '{}',
            "HmacSignature" TEXT NOT NULL DEFAULT '',
            "AttemptNo" INTEGER NOT NULL DEFAULT 1,
            "HttpStatusCode" INTEGER NOT NULL DEFAULT 0,
            "Status" TEXT NOT NULL DEFAULT 'Delivered',
            "LatencyMs" INTEGER NOT NULL DEFAULT 0,
            "ResponseBody" TEXT NULL,
            "ErrorMessage" TEXT NULL,
            "AttemptedAtUtc" TEXT NOT NULL DEFAULT '',
            "NextRetryAtUtc" TEXT NULL
        );
        """,
        """
        CREATE INDEX IF NOT EXISTS "IX_WebhookDeliveryAttempts_OrgId_AttemptedAtUtc"
        ON "WebhookDeliveryAttempts" ("OrgId", "AttemptedAtUtc");
        """,
        """
        CREATE TABLE IF NOT EXISTS "WebhookDlqs" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_WebhookDlqs" PRIMARY KEY AUTOINCREMENT,
            "OrgId" TEXT NOT NULL,
            "DeliveryAttemptId" INTEGER NOT NULL DEFAULT 0,
            "EndpointId" INTEGER NOT NULL DEFAULT 0,
            "EndpointCode" TEXT NOT NULL DEFAULT '',
            "TargetUrl" TEXT NOT NULL DEFAULT '',
            "EventType" TEXT NOT NULL DEFAULT '',
            "EventId" TEXT NOT NULL DEFAULT '',
            "PayloadJson" TEXT NOT NULL DEFAULT '{}',
            "HmacSignature" TEXT NOT NULL DEFAULT '',
            "RetryCount" INTEGER NOT NULL DEFAULT 0,
            "LastHttpStatusCode" INTEGER NOT NULL DEFAULT 0,
            "FailureReason" TEXT NOT NULL DEFAULT '',
            "Status" TEXT NOT NULL DEFAULT 'DeadLetter',
            "QuarantinedAtUtc" TEXT NOT NULL DEFAULT '',
            "ReplayedAtUtc" TEXT NULL,
            "ReplayedBy" TEXT NULL
        );
        """,
        """
        CREATE INDEX IF NOT EXISTS "IX_WebhookDlqs_OrgId_Status_QuarantinedAtUtc"
        ON "WebhookDlqs" ("OrgId", "Status", "QuarantinedAtUtc");
        """
    ];

    private static readonly string[] PostgresDdl =
    [
        "CREATE TABLE IF NOT EXISTS minicontract.\"DunningSchedules\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ScheduleCode\" text NOT NULL DEFAULT '', \"Name\" text NOT NULL DEFAULT '', \"PolicyCode\" text NOT NULL DEFAULT 'STANDARD', \"CadenceDaysCsv\" text NOT NULL DEFAULT '3,7,14,30', \"GracePeriodDays\" integer NOT NULL DEFAULT 3, \"DailyLateFeePct\" numeric(8,4) NOT NULL DEFAULT 0.05, \"FlatLateFeeVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"MaxLateFeePct\" numeric(6,2) NOT NULL DEFAULT 8.0, \"Channel\" text NOT NULL DEFAULT 'EMAIL', \"SubjectTemplate\" text NOT NULL DEFAULT '', \"BodyTemplate\" text NOT NULL DEFAULT '', \"IsActive\" boolean NOT NULL DEFAULT true, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now(), \"UpdatedAtUtc\" timestamp NOT NULL DEFAULT now())",
        "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DunningSchedules_OrgId_ScheduleCode\" ON minicontract.\"DunningSchedules\" (\"OrgId\", \"ScheduleCode\")",
        "CREATE TABLE IF NOT EXISTS minicontract.\"DunningExecutionLogs\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ScheduleId\" bigint NOT NULL DEFAULT 0, \"ScheduleCode\" text NOT NULL DEFAULT '', \"TargetType\" text NOT NULL DEFAULT 'INVOICE', \"TargetId\" bigint NOT NULL DEFAULT 0, \"TargetCode\" text NOT NULL DEFAULT '', \"CustomerName\" text NOT NULL DEFAULT '', \"CustomerEmail\" text NOT NULL DEFAULT '', \"DaysOverdue\" integer NOT NULL DEFAULT 0, \"CadenceDay\" integer NOT NULL DEFAULT 0, \"PrincipalVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"LateFeeVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalDueVnd\" numeric(18,2) NOT NULL DEFAULT 0, \"Channel\" text NOT NULL DEFAULT 'EMAIL', \"Status\" text NOT NULL DEFAULT 'Sent', \"Message\" text NOT NULL DEFAULT '', \"ExecutedAtUtc\" timestamp NOT NULL DEFAULT now())",
        "CREATE INDEX IF NOT EXISTS \"IX_DunningExecutionLogs_OrgId_ExecutedAtUtc\" ON minicontract.\"DunningExecutionLogs\" (\"OrgId\", \"ExecutedAtUtc\")",
        "CREATE TABLE IF NOT EXISTS minicontract.\"DunningPauseStates\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TargetType\" text NOT NULL DEFAULT 'CONTRACT', \"TargetId\" bigint NOT NULL DEFAULT 0, \"TargetCode\" text NOT NULL DEFAULT '', \"IsPaused\" boolean NOT NULL DEFAULT true, \"Reason\" text NULL, \"PausedBy\" text NOT NULL DEFAULT 'system', \"UpdatedAtUtc\" timestamp NOT NULL DEFAULT now())",
        "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_DunningPauseStates_OrgId_TargetType_TargetId\" ON minicontract.\"DunningPauseStates\" (\"OrgId\", \"TargetType\", \"TargetId\")",
        "CREATE TABLE IF NOT EXISTS minicontract.\"WebhookEndpoints\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"EndpointCode\" text NOT NULL DEFAULT '', \"Name\" text NOT NULL DEFAULT '', \"TargetUrl\" text NOT NULL DEFAULT '', \"SecretKey\" text NOT NULL DEFAULT '', \"EventsCsv\" text NOT NULL DEFAULT '', \"IsActive\" boolean NOT NULL DEFAULT true, \"TimeoutSeconds\" integer NOT NULL DEFAULT 10, \"MaxRetries\" integer NOT NULL DEFAULT 3, \"CreatedAtUtc\" timestamp NOT NULL DEFAULT now(), \"UpdatedAtUtc\" timestamp NOT NULL DEFAULT now())",
        "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WebhookEndpoints_OrgId_EndpointCode\" ON minicontract.\"WebhookEndpoints\" (\"OrgId\", \"EndpointCode\")",
        "CREATE TABLE IF NOT EXISTS minicontract.\"WebhookDeliveryAttempts\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"EndpointId\" bigint NOT NULL DEFAULT 0, \"EndpointCode\" text NOT NULL DEFAULT '', \"TargetUrl\" text NOT NULL DEFAULT '', \"EventType\" text NOT NULL DEFAULT '', \"EventId\" text NOT NULL DEFAULT '', \"PayloadJson\" text NOT NULL DEFAULT '{}', \"HmacSignature\" text NOT NULL DEFAULT '', \"AttemptNo\" integer NOT NULL DEFAULT 1, \"HttpStatusCode\" integer NOT NULL DEFAULT 0, \"Status\" text NOT NULL DEFAULT 'Delivered', \"LatencyMs\" bigint NOT NULL DEFAULT 0, \"ResponseBody\" text NULL, \"ErrorMessage\" text NULL, \"AttemptedAtUtc\" timestamp NOT NULL DEFAULT now(), \"NextRetryAtUtc\" timestamp NULL)",
        "CREATE INDEX IF NOT EXISTS \"IX_WebhookDeliveryAttempts_OrgId_AttemptedAtUtc\" ON minicontract.\"WebhookDeliveryAttempts\" (\"OrgId\", \"AttemptedAtUtc\")",
        "CREATE TABLE IF NOT EXISTS minicontract.\"WebhookDlqs\" (\"Id\" bigserial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DeliveryAttemptId\" bigint NOT NULL DEFAULT 0, \"EndpointId\" bigint NOT NULL DEFAULT 0, \"EndpointCode\" text NOT NULL DEFAULT '', \"TargetUrl\" text NOT NULL DEFAULT '', \"EventType\" text NOT NULL DEFAULT '', \"EventId\" text NOT NULL DEFAULT '', \"PayloadJson\" text NOT NULL DEFAULT '{}', \"HmacSignature\" text NOT NULL DEFAULT '', \"RetryCount\" integer NOT NULL DEFAULT 0, \"LastHttpStatusCode\" integer NOT NULL DEFAULT 0, \"FailureReason\" text NOT NULL DEFAULT '', \"Status\" text NOT NULL DEFAULT 'DeadLetter', \"QuarantinedAtUtc\" timestamp NOT NULL DEFAULT now(), \"ReplayedAtUtc\" timestamp NULL, \"ReplayedBy\" text NULL)",
        "CREATE INDEX IF NOT EXISTS \"IX_WebhookDlqs_OrgId_Status_QuarantinedAtUtc\" ON minicontract.\"WebhookDlqs\" (\"OrgId\", \"Status\", \"QuarantinedAtUtc\")"
    ];

    public static async Task EnsureTablesAsync(AppDbContext db)
    {
        if (db.Database.IsSqlite())
        {
            var conn = db.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();
            foreach (var s in SqliteDdl)
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = s;
                await cmd.ExecuteNonQueryAsync();
            }
            return;
        }

        if (db.Database.IsNpgsql())
        {
            foreach (var s in PostgresDdl)
            {
                try
                {
                    await db.Database.ExecuteSqlRawAsync(s);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("MiniContract Dunning/Webhook PG DDL: " + ex.Message);
                }
            }
        }
    }

    public static async Task SeedAsync(AppDbContext db)
    {
        var now = DateTime.UtcNow;

        if (!await db.DunningSchedules.AnyAsync())
        {
            var s1 = new DunningSchedule
            {
                ScheduleCode = "DUN-B2B-STD",
                Name = "Nhắc nợ Chuẩn B2B (+3/+7/+14/+30 ngày)",
                PolicyCode = "STANDARD",
                CadenceDaysCsv = "3,7,14,30",
                GracePeriodDays = 3,
                DailyLateFeePct = 0.05m,
                FlatLateFeeVnd = 0m,
                MaxLateFeePct = 8.0m,
                Channel = "EMAIL",
                SubjectTemplate = "[VinaCore] Nhắc thanh toán quá hạn {{TargetCode}}",
                BodyTemplate = "Khoản thanh toán {{TargetCode}} của {{CustomerName}} đã quá hạn {{DaysOverdue}} ngày. Tổng phải thu: {{TotalDueVnd}}.",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-20),
                UpdatedAtUtc = now.AddDays(-5)
            };
            var s2 = new DunningSchedule
            {
                ScheduleCode = "DUN-ENT-GRACE",
                Name = "Nhắc nợ Khách hàng Enterprise (Ân hạn 7 ngày)",
                PolicyCode = "ENTERPRISE_GRACE",
                CadenceDaysCsv = "7,15,30,45",
                GracePeriodDays = 7,
                DailyLateFeePct = 0.03m,
                FlatLateFeeVnd = 0m,
                MaxLateFeePct = 5.0m,
                Channel = "MULTI",
                SubjectTemplate = "[Enterprise] Thông báo đối soát công nợ {{TargetCode}}",
                BodyTemplate = "Kính gửi {{CustomerName}}, kỳ công nợ {{TargetCode}} quá hạn {{DaysOverdue}} ngày (đã qua 7 ngày ân hạn).",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-18),
                UpdatedAtUtc = now.AddDays(-3)
            };
            var s3 = new DunningSchedule
            {
                ScheduleCode = "DUN-STRICT-01",
                Name = "Nhắc nợ Nhanh SaaS (+1/+3/+7/+14 ngày)",
                PolicyCode = "STRICT",
                CadenceDaysCsv = "1,3,7,14",
                GracePeriodDays = 1,
                DailyLateFeePct = 0.08m,
                FlatLateFeeVnd = 100_000m,
                MaxLateFeePct = 10.0m,
                Channel = "ZALO",
                SubjectTemplate = "[Khẩn] Gia hạn cước quá hạn {{TargetCode}}",
                BodyTemplate = "Lịch/HĐ {{TargetCode}} quá hạn {{DaysOverdue}} ngày, phí chậm trả: {{LateFeeVnd}}.",
                IsActive = false,
                CreatedAtUtc = now.AddDays(-10),
                UpdatedAtUtc = now.AddDays(-2)
            };
            db.DunningSchedules.AddRange(s1, s2, s3);
            await db.SaveChangesAsync();

            var firstContract = await db.Contracts.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync();
            var firstInvoice = await db.SubscriptionInvoiceRuns.AsNoTracking().OrderBy(r => r.Id).FirstOrDefaultAsync();

            if (firstInvoice != null)
            {
                db.DunningExecutionLogs.Add(new DunningExecutionLog
                {
                    ScheduleId = s1.Id,
                    ScheduleCode = s1.ScheduleCode,
                    TargetType = "INVOICE",
                    TargetId = firstInvoice.Id,
                    TargetCode = firstInvoice.InvoiceNo,
                    CustomerName = "Công ty TNHH Đại lý Thăng Long",
                    CustomerEmail = "ketoan@thanglong.vn",
                    DaysOverdue = 12,
                    CadenceDay = 7,
                    PrincipalVnd = firstInvoice.TotalAmountVnd,
                    LateFeeVnd = 59_400m,
                    TotalDueVnd = firstInvoice.TotalAmountVnd + 59_400m,
                    Channel = "EMAIL",
                    Status = "Sent",
                    Message = "Đã gửi email nhắc nợ lần #2 (mốc +7 ngày quá hạn).",
                    ExecutedAtUtc = now.AddDays(-2)
                });
            }

            if (firstContract != null)
            {
                db.DunningExecutionLogs.Add(new DunningExecutionLog
                {
                    ScheduleId = s2.Id,
                    ScheduleCode = s2.ScheduleCode,
                    TargetType = "CONTRACT",
                    TargetId = firstContract.Id,
                    TargetCode = firstContract.DisplayNo,
                    CustomerName = "Công ty Cổ phần Logistics Bắc Hà",
                    CustomerEmail = "finance@bacha.vn",
                    DaysOverdue = 18,
                    CadenceDay = 14,
                    PrincipalVnd = firstContract.ValRemain > 0 ? firstContract.ValRemain : firstContract.Value,
                    LateFeeVnd = 165_000m,
                    TotalDueVnd = (firstContract.ValRemain > 0 ? firstContract.ValRemain : firstContract.Value) + 165_000m,
                    Channel = "MULTI",
                    Status = "Sent",
                    Message = "Đã gửi nhắc nợ đa kênh Email + Zalo ZNS mốc +14 ngày.",
                    ExecutedAtUtc = now.AddDays(-1)
                });
            }

            await db.SaveChangesAsync();
        }

        if (!await db.WebhookEndpoints.AnyAsync())
        {
            var ep1 = new WebhookEndpoint
            {
                EndpointCode = "WH-ERP-SAP",
                Name = "Hệ thống ERP Kế toán (SAP / MISA)",
                TargetUrl = "https://erp-hooks.vinacore.example.com/v1/contracts-events",
                SecretKey = "whsec_demo_erp_hmac_2026_key",
                EventsCsv = "contract.signed,invoice.issued,dunning.overdue",
                IsActive = true,
                TimeoutSeconds = 10,
                MaxRetries = 3,
                CreatedAtUtc = now.AddDays(-30),
                UpdatedAtUtc = now.AddDays(-2)
            };
            var ep2 = new WebhookEndpoint
            {
                EndpointCode = "WH-CRM-ZALO",
                Name = "Cổng CRM & Thông báo Khách hàng",
                TargetUrl = "https://crm-gateway.vinacore.example.com/hooks/esign",
                SecretKey = "whsec_demo_crm_hmac_2026_key",
                EventsCsv = "contract.sent,contract.signed,envelope.reminded",
                IsActive = true,
                TimeoutSeconds = 8,
                MaxRetries = 3,
                CreatedAtUtc = now.AddDays(-25),
                UpdatedAtUtc = now.AddDays(-1)
            };
            db.WebhookEndpoints.AddRange(ep1, ep2);
            await db.SaveChangesAsync();

            var payloadOk = "{\"event\":\"contract.signed\",\"contractCode\":\"HD2605-0001\",\"amountVnd\":120000000,\"signedAtUtc\":\"2026-12-16T09:15:00Z\"}";
            var payloadFail1 = "{\"event\":\"invoice.issued\",\"invoiceNo\":\"1C26TVC-000101\",\"subscriptionCode\":\"SUB-2026-001\",\"totalAmountVnd\":13200000}";
            var payloadFail2 = "{\"event\":\"dunning.overdue\",\"targetCode\":\"HD2605-0002\",\"daysOverdue\":14,\"lateFeeVnd\":280000,\"totalDueVnd\":36280000}";

            var attOk = new WebhookDeliveryAttempt
            {
                EndpointId = ep1.Id,
                EndpointCode = ep1.EndpointCode,
                TargetUrl = ep1.TargetUrl,
                EventType = "contract.signed",
                EventId = "evt_2026_1001",
                PayloadJson = payloadOk,
                HmacSignature = HmacSignatureHelper.ComputeSignature(ep1.SecretKey, payloadOk, "1765876500"),
                AttemptNo = 1,
                HttpStatusCode = 200,
                Status = "Delivered",
                LatencyMs = 142,
                ResponseBody = "{\"accepted\":true}",
                AttemptedAtUtc = now.AddHours(-18)
            };
            var attFail1 = new WebhookDeliveryAttempt
            {
                EndpointId = ep1.Id,
                EndpointCode = ep1.EndpointCode,
                TargetUrl = ep1.TargetUrl,
                EventType = "invoice.issued",
                EventId = "evt_2026_1002",
                PayloadJson = payloadFail1,
                HmacSignature = HmacSignatureHelper.ComputeSignature(ep1.SecretKey, payloadFail1, "1765910000"),
                AttemptNo = 3,
                HttpStatusCode = 502,
                Status = "DeadLetter",
                LatencyMs = 3012,
                ResponseBody = "502 Bad Gateway - Upstream ERP timeout",
                ErrorMessage = "HTTP 502 sau 3 lần thử lại",
                AttemptedAtUtc = now.AddHours(-6)
            };
            var attFail2 = new WebhookDeliveryAttempt
            {
                EndpointId = ep2.Id,
                EndpointCode = ep2.EndpointCode,
                TargetUrl = ep2.TargetUrl,
                EventType = "dunning.overdue",
                EventId = "evt_2026_1003",
                PayloadJson = payloadFail2,
                HmacSignature = HmacSignatureHelper.ComputeSignature(ep2.SecretKey, payloadFail2, "1765920000"),
                AttemptNo = 3,
                HttpStatusCode = 429,
                Status = "DeadLetter",
                LatencyMs = 890,
                ResponseBody = "{\"error\":\"Rate limit exceeded\"}",
                ErrorMessage = "HTTP 429 Too Many Requests",
                AttemptedAtUtc = now.AddHours(-2)
            };
            db.WebhookDeliveryAttempts.AddRange(attOk, attFail1, attFail2);
            await db.SaveChangesAsync();

            db.WebhookDlqs.AddRange(
                new WebhookDlq
                {
                    DeliveryAttemptId = attFail1.Id,
                    EndpointId = ep1.Id,
                    EndpointCode = ep1.EndpointCode,
                    TargetUrl = ep1.TargetUrl,
                    EventType = attFail1.EventType,
                    EventId = attFail1.EventId,
                    PayloadJson = attFail1.PayloadJson,
                    HmacSignature = attFail1.HmacSignature,
                    RetryCount = 3,
                    LastHttpStatusCode = 502,
                    FailureReason = attFail1.ErrorMessage ?? "HTTP 502",
                    Status = "DeadLetter",
                    QuarantinedAtUtc = now.AddHours(-6)
                },
                new WebhookDlq
                {
                    DeliveryAttemptId = attFail2.Id,
                    EndpointId = ep2.Id,
                    EndpointCode = ep2.EndpointCode,
                    TargetUrl = ep2.TargetUrl,
                    EventType = attFail2.EventType,
                    EventId = attFail2.EventId,
                    PayloadJson = attFail2.PayloadJson,
                    HmacSignature = attFail2.HmacSignature,
                    RetryCount = 3,
                    LastHttpStatusCode = 429,
                    FailureReason = attFail2.ErrorMessage ?? "HTTP 429",
                    Status = "DeadLetter",
                    QuarantinedAtUtc = now.AddHours(-2)
                });
            await db.SaveChangesAsync();
        }
    }
}
