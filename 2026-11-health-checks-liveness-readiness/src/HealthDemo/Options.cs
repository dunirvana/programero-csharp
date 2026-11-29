namespace HealthDemo;

public sealed class RedisOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 6379;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(2);
    public TimeSpan DegradedAfter { get; set; } = TimeSpan.FromMilliseconds(500);
}

public sealed class WarmupOptions
{
    public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(5);
}
