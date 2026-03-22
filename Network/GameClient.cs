using System.IO;
using System.Net.Sockets;
using System.Text;

namespace WeakestLink.Network;

public sealed class GameClient : IDisposable
{
    private readonly object _writerLock = new();
    private CancellationTokenSource? _cts;
    private Task? _backgroundTask;
    private StreamWriter? _writer;
    private bool _manualDisconnect;

    public string Host { get; private set; } = "127.0.0.1";

    public int Port { get; private set; } = 8888;

    public bool IsConnected { get; private set; }

    public event EventHandler<MessageReceivedEventArgs>? MessageReceived;

    public event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;

    public Task StartAsync(string host, int port, CancellationToken cancellationToken = default)
    {
        Host = host;
        Port = port;
        _manualDisconnect = false;
        _cts?.Cancel();
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _backgroundTask = Task.Run(() => RunLoopAsync(_cts.Token), _cts.Token);
        return Task.CompletedTask;
    }

    public async Task SendAsync(string message)
    {
        StreamWriter? writer;
        lock (_writerLock)
        {
            writer = _writer;
        }

        if (writer is null)
        {
            return;
        }

        var payload = message.EndsWith('\n') ? message : $"{message}\n";

        try
        {
            await writer.WriteAsync(payload);
            await writer.FlushAsync();
        }
        catch
        {
            // Connection lost — RunLoopAsync will handle reconnection.
        }
    }

    public void Stop()
    {
        _manualDisconnect = true;
        _cts?.Cancel();
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && !_manualDisconnect)
        {
            TcpClient? client = null;

            try
            {
                client = new TcpClient();
                await client.ConnectAsync(Host, Port, cancellationToken);
                SetConnectionState(true);

                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.UTF8);
                var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = false };

                lock (_writerLock)
                {
                    _writer = writer;
                }

                try
                {
                    while (!cancellationToken.IsCancellationRequested && !_manualDisconnect)
                    {
                        var line = await reader.ReadLineAsync(cancellationToken);
                        if (line is null)
                        {
                            break;
                        }

                        MessageReceived?.Invoke(this, new MessageReceivedEventArgs
                        {
                            Message = line
                        });
                    }
                }
                finally
                {
                    lock (_writerLock)
                    {
                        _writer = null;
                    }

                    writer.Dispose();
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                lock (_writerLock)
                {
                    _writer = null;
                }

                await Task.Delay(1000, cancellationToken);
            }
            finally
            {
                client?.Dispose();
                SetConnectionState(false);
            }
        }
    }

    private void SetConnectionState(bool isConnected)
    {
        if (IsConnected == isConnected)
        {
            return;
        }

        IsConnected = isConnected;
        ConnectionStateChanged?.Invoke(this, new ConnectionStateChangedEventArgs
        {
            IsConnected = isConnected,
            Endpoint = $"{Host}:{Port}"
        });
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}
