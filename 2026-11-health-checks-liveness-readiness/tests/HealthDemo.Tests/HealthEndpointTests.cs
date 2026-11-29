using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HealthDemo.Tests;

public class HealthEndpointTests
{
    private static WebApplicationFactory<Program> CreateFactory(
        int redisPort, bool warmedUp, TimeSpan? degradedAfter = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.Configure<RedisOptions>(options =>
                {
                    options.Host = "127.0.0.1";
                    options.Port = redisPort;
                    options.Timeout = TimeSpan.FromSeconds(3);
                    if (degradedAfter is { } threshold)
                    {
                        options.DegradedAfter = threshold;
                    }
                });

                // Keep the background warmup from finishing on its own during the test.
                services.Configure<WarmupOptions>(options => options.Delay = TimeSpan.FromHours(1));

                var state = new WarmupState();
                if (warmedUp)
                {
                    state.MarkReady();
                }

                services.AddSingleton(state);
            }));
    }

    private static int GetClosedPort()
    {
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("status").GetString();
    }

    [Fact]
    public async Task Live_ReturnsOk_EvenWhenRedisIsDown()
    {
        using var factory = CreateFactory(GetClosedPort(), warmedUp: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Ready_ReturnsOk_WhenRedisAnswersAndWarmupFinished()
    {
        using var redis = new FakeRedisServer();
        using var factory = CreateFactory(redis.Port, warmedUp: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task Ready_ReturnsServiceUnavailable_WhenRedisIsDown()
    {
        using var factory = CreateFactory(GetClosedPort(), warmedUp: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task Ready_ReturnsServiceUnavailable_WhileWarmupIsRunning()
    {
        using var redis = new FakeRedisServer();
        using var factory = CreateFactory(redis.Port, warmedUp: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Ready_ReportsDegraded_ButStillReturnsOk_WhenRedisIsSlow()
    {
        using var redis = new FakeRedisServer(delay: TimeSpan.FromMilliseconds(300));
        using var factory = CreateFactory(redis.Port, warmedUp: true, degradedAfter: TimeSpan.FromMilliseconds(50));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Degraded", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task Ready_DoesNotLeakExceptionDetails()
    {
        using var factory = CreateFactory(GetClosedPort(), warmedUp: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("SocketException", body);
        Assert.DoesNotContain("127.0.0.1", body);
    }
}
