using Microsoft.EntityFrameworkCore;
using MiniContract.Data;

namespace MiniContract.Services;

/// <summary>
/// BackgroundService tự động gia hạn &amp; phát hành Hóa đơn ĐT TT78 cho các lịch thu cước định kỳ đến hạn.
/// </summary>
public sealed class AutoRenewalWorker(
    IServiceProvider services,
    IHostEnvironment env,
    ILogger<AutoRenewalWorker> logger) : BackgroundService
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
                await ExecuteCycleAsync(services, null, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "[AutoRenewalWorker] Cycle failed cleanly.");
            }

            await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
        }
    }

    public static async Task<SubscriptionRunDueResult> ExecuteCycleAsync(
        IServiceProvider services,
        DateTime? asOfUtc = null,
        CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        // Hai tiến trình cùng chạy lúc deploy: tiến trình sau đợi rồi mới xét, để không làm trùng.
        await using var one = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString()!, "minicontract-renewal", ct);
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenant.OrgId = TenantContext.DefaultOrgId;
        var billingSvc = scope.ServiceProvider.GetRequiredService<ISubscriptionBillingService>();
        return await billingSvc.RunDueCyclesAsync(asOfUtc, ct);
    }
}
