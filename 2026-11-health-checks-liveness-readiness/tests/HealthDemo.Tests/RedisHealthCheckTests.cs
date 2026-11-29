using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Xunit;

namespace HealthDemo.Tests;

public class RedisHealthCheckTests
{
    private static RedisHealthCheck CreateCheck(int port) =>
        new(Options.Create(new RedisOptions { Host = "127.0.0.1", Port = port }));

    [Fact]
    public async Task ReturnsUnhealthy_WhenReplyIsNotPong()
    {
        using var redis = new FakeRedisServer(reply: "-ERR unknown command\r\n");

        var result = await CreateCheck(redis.Port).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    [Fact]
    public async Task ReturnsHealthy_WhenRedisAnswersPong()
    {
        using var redis = new FakeRedisServer();

        var result = await CreateCheck(redis.Port).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }
}
