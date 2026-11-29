using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace HealthDemo;

public sealed class WarmupState
{
    private volatile bool _isReady;

    public bool IsReady => _isReady;

    public void MarkReady() => _isReady = true;
}

public sealed class WarmupService(WarmupState state, IOptions<WarmupOptions> options) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Stands in for loading caches, warming connection pools, running migrations...
        await Task.Delay(options.Value.Delay, stoppingToken);
        state.MarkReady();
    }
}

public sealed class WarmupHealthCheck(WarmupState state) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var result = state.IsReady
            ? HealthCheckResult.Healthy("Warmup finished")
            : HealthCheckResult.Unhealthy("Warmup still running");

        return Task.FromResult(result);
    }
}
