using Microsoft.EntityFrameworkCore;
using MiniContract.Data;

namespace MiniContract.Services;

/// <summary>
/// BackgroundService tự động quét công nợ hợp đồng &amp; hóa đơn quá hạn định kỳ để nhắc nợ theo lịch DunningSchedule.
/// </summary>
public sealed class OverdueReminderWorker(
    IServiceProvider services,
    IHostEnvironment env,
    ILogger<OverdueReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (env.IsEnvironment("Testing"))
            return;

        await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken); // chờ tạo bảng và nạp dữ liệu xong

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExecuteSweepAsync(services, null, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "[OverdueReminderWorker] Cycle failed cleanly.");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    public static async Task<DunningPreviewResponse?> ExecuteSweepAsync(
        IServiceProvider services,
        DateTime? asOfUtc = null,
        CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        // Hai tiến trình cùng chạy lúc deploy: tiến trình sau phải đợi để thấy các lần nhắc của tiến trình trước.
        await using var one = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString()!, "minicontract-dunning", ct);
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenant.OrgId = TenantContext.DefaultOrgId;
        var dunningSvc = scope.ServiceProvider.GetRequiredService<IDunningService>();
        var (_, _, data) = await dunningSvc.RunPreviewAsync(
            new RunDunningPreviewRequest(AsOfUtc: asOfUtc, Commit: true, IncludeAllOverdue: false, SkipAlreadySent: true),
            "OverdueReminderWorker",
            ct);
        return data;
    }
}
