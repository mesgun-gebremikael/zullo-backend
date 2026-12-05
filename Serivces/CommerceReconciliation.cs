using Microsoft.EntityFrameworkCore;
using Zullo.Api.Data;

namespace Zullo.Api.Services;

// Webhooks are primary. Include recently expired subscriptions so a missed renewal
// webhook does not prevent periodic recovery; no rights are granted beyond verified expiry.
public class CommerceReconciliation(IServiceScopeFactory scopes, IConfiguration config, ILogger<CommerceReconciliation> logger) : BackgroundService
{
    private const int BatchSize = 100;
    private int _nextOffset;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await ReconcileBatch(stoppingToken);
    }

    internal async Task ReconcileBatch(CancellationToken stoppingToken = default)
    {
        if (!config.GetValue<bool>("Commerce:Enabled")) return;
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var cutoff = DateTime.UtcNow.AddMinutes(-2);
            var subscriptionCutoff = DateTime.UtcNow.AddDays(-7);
            var eligible = db.CommerceAccounts.AsNoTracking()
                .Where(a => (a.PremiumUntilUtc > subscriptionCutoff || a.ActivityPrivacyUntilUtc > subscriptionCutoff) &&
                    (a.LastVerifiedUtc == null || a.LastVerifiedUtc < cutoff))
                .OrderBy(a => a.UserId).Select(a => a.UserId);
            // Rotate through eligible accounts, including failures. Always taking
            // the oldest100 lets a permanently failing group starve every renewal
            // behind it. Membership can shrink after successful checks, so wrap
            // when the saved position is past the current end of the eligible set.
            var users = await eligible.Skip(_nextOffset).Take(BatchSize).ToListAsync(stoppingToken);
            if (users.Count == 0 && _nextOffset != 0)
            {
                _nextOffset = 0;
                users = await eligible.Take(BatchSize).ToListAsync(stoppingToken);
            }
            _nextOffset = users.Count < BatchSize || _nextOffset > int.MaxValue - BatchSize
                ? 0 : _nextOffset + BatchSize;
            foreach (var user in users)
            {
                if (stoppingToken.IsCancellationRequested) break;
                try
                {
                    using var accountScope = scopes.CreateScope();
                    await accountScope.ServiceProvider.GetRequiredService<CommerceService>().State(user, force: true, stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                { logger.LogWarning(exception, "Subscription reconciliation will retry."); }
            }
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        { logger.LogWarning(exception, "Subscription reconciliation is temporarily unavailable and will retry."); }
    }
}
