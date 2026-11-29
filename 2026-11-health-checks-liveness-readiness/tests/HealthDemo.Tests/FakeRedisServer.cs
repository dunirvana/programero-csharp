using System.Net;
using System.Net.Sockets;
using System.Text;

namespace HealthDemo.Tests;

/// <summary>Minimal TCP server that answers any command with a fixed reply.</summary>
public sealed class FakeRedisServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _cancellation = new();
    private readonly string _reply;
    private readonly TimeSpan _delay;

    public FakeRedisServer(string reply = "+PONG\r\n", TimeSpan? delay = null)
    {
        _reply = reply;
        _delay = delay ?? TimeSpan.Zero;
        _listener.Start();
        _ = Task.Run(AcceptLoopAsync);
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!_cancellation.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                _ = HandleAsync(client);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or SocketException)
        {
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        try
        {
            using (client)
            {
                var stream = client.GetStream();
                var buffer = new byte[64];
                await stream.ReadAsync(buffer, _cancellation.Token);
                await Task.Delay(_delay, _cancellation.Token);
                await stream.WriteAsync(Encoding.ASCII.GetBytes(_reply), _cancellation.Token);
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or ObjectDisposedException)
        {
        }
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _listener.Stop();
        _cancellation.Dispose();
    }
}
