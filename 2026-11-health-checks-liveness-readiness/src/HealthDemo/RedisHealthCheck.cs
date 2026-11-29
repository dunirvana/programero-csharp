using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace HealthDemo;

public sealed class RedisHealthCheck(IOptions<RedisOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var stopwatch = Stopwatch.StartNew();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.Timeout);

        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(settings.Host, settings.Port, timeout.Token);

            var stream = client.GetStream();
            await stream.WriteAsync("PING\r\n"u8.ToArray(), timeout.Token);

            var buffer = new byte[16];
            var read = await stream.ReadAsync(buffer, timeout.Token);
            var reply = Encoding.ASCII.GetString(buffer, 0, read);

            if (!reply.StartsWith("+PONG", StringComparison.Ordinal))
            {
                return HealthCheckResult.Unhealthy("Unexpected reply from Redis");
            }

            stopwatch.Stop();

            return stopwatch.Elapsed > settings.DegradedAfter
                ? HealthCheckResult.Degraded($"Redis answered in {stopwatch.ElapsedMilliseconds} ms")
                : HealthCheckResult.Healthy($"Redis answered in {stopwatch.ElapsedMilliseconds} ms");
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy("Redis is unreachable", exception);
        }
    }
}
