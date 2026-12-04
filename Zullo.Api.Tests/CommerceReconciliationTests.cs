using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Zullo.Api.Data;
using Zullo.Api.Models;
using Zullo.Api.Services;

namespace Zullo.Api.Tests;

public class CommerceReconciliationTests
{
    private sealed class Provider : ICommerceVerifier
    {
        public bool Enabled => true;
        public readonly HashSet<Guid> Failing = new();
        public readonly List<Guid> Calls = new();
        public Task<VerifiedCommerce> Fetch(Guid user, CancellationToken cancellation = default)
        {
            Calls.Add(user);
            if (Failing.Contains(user)) throw new HttpRequestException("provider unavailable for this account");
            return Task.FromResult(new VerifiedCommerce(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                DateTime.UtcNow.AddDays(10), DateTime.UtcNow.AddDays(-1), new()));
        }
    }

    [Fact]
    public async Task FailingFullBatchCannotStarveOtherRenewalsAndStillGetsRetried()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var provider = new Provider();
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
        services.AddScoped<CommerceService>();
        services.AddSingleton<ICommerceVerifier>(provider);
        await using var host = services.BuildServiceProvider();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Commerce:Enabled"] = "true" }).Build();
        var worker = new CommerceReconciliation(host.GetRequiredService<IServiceScopeFactory>(), config,
            NullLogger<CommerceReconciliation>.Instance);
        await using (var scope = host.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            for (var index = 1; index <= 101; index++)
            {
                var id = Guid.Parse($"00000000-0000-0000-0000-{index:D12}");
                db.Users.Add(new User { Id = id });
                db.CommerceAccounts.Add(new CommerceAccount { UserId = id,
                    PremiumUntilUtc = DateTime.UtcNow.AddDays(-1) });
            }
            await db.SaveChangesAsync();
            provider.Failing.UnionWith(await db.CommerceAccounts.OrderBy(a => a.UserId).Take(100).Select(a => a.UserId).ToListAsync());
        }
        await worker.ReconcileBatch();
        Assert.Equal(100, provider.Calls.Count);
        Assert.All(provider.Calls, id => Assert.Contains(id, provider.Failing));
        await worker.ReconcileBatch();
        var healthy = Assert.Single(provider.Calls, id => !provider.Failing.Contains(id));
        await using (var scope = host.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var account = await db.CommerceAccounts.SingleAsync(a => a.UserId == healthy);
            Assert.NotNull(account.LastVerifiedUtc);
            Assert.True(account.PremiumUntilUtc > DateTime.UtcNow);
            Assert.All(await db.CommerceAccounts.Where(a => a.UserId != healthy).ToListAsync(), account =>
            {
                Assert.Null(account.LastVerifiedUtc);
                Assert.True(account.PremiumUntilUtc < DateTime.UtcNow);
            });
        }
        await worker.ReconcileBatch();
        Assert.Equal(201, provider.Calls.Count);
        Assert.Equal(100, provider.Calls.Skip(101).Count(id => provider.Failing.Contains(id)));
        config["Commerce:Enabled"] = "false";
        await worker.ReconcileBatch();
        Assert.Equal(201, provider.Calls.Count);
    }
}
