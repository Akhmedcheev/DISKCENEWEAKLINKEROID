using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace WeakestLink.Network;

public sealed class GameServer : IDisposable
{
    private const int DefaultPort = 8888;

    private readonly object _sync = new();
    private readonly List<ClientConnection> _clients = [];
    private readonly int _configuredPort;

    private CancellationTokenSource? _cts;
    private TcpListener? _listener;

    public int Port { get; private set; }

    public bool IsRunning => _listener is not null;

    public string StatusMessage { get; private set; } = "Остановлен";

    public event EventHandler? ClientsChanged;

    public GameServer(int configuredPort = DefaultPort)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(configuredPort);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(configuredPort, IPEndPoint.MaxPort);
        _configuredPort = configuredPort;
    }

    public void Start()
    {
        if (_listener is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();

        try
        {
            Port = BindToConfiguredPort();
            StatusMessage = $"Сервер запущен на {Port}";
            _ = AcceptLoopAsync(_cts.Token);
        }
        catch (SocketException exception)
        {
            _cts.Dispose();
            _cts = null;
            _listener = null;
            Port = 0;
            StatusMessage = $"Не удалось запустить сервер на порту {_configuredPort}.";

            throw new InvalidOperationException(
                $"Не удалось запустить TCP сервер на порту {_configuredPort}.",
                exception);
        }
    }

    public void Stop()
    {
        _cts?.Cancel();

        lock (_sync)
        {
            foreach (var client in _clients.ToList())
            {
                client.Dispose();
            }

            _clients.Clear();
        }

        _listener?.Stop();
        _listener = null;
        Port = 0;
        StatusMessage = "Остановлен";
        ClientsChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task BroadcastAsync(string message)
    {
        var payload = message.EndsWith('\n') ? message : $"{message}\n";
        List<ClientConnection> snapshot;

        lock (_sync)
        {
            snapshot = _clients.ToList();
        }

        foreach (var client in snapshot)
        {
            try
            {
                await client.Writer.WriteAsync(payload);
                await client.Writer.FlushAsync();
            }
            catch
            {
                RemoveClient(client);
            }
        }
    }

    public void Broadcast(string message)
    {
        _ = BroadcastAsync(message);
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        if (_listener is null)
        {
            return;
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken);
                var connection = new ClientConnection(
                    client,
                    new StreamWriter(client.GetStream(), Encoding.UTF8)
                    {
                        AutoFlush = true
                    });

                lock (_sync)
                {
                    _clients.Add(connection);
                }

                ClientsChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(500, cancellationToken);
            }
        }
    }

    private int BindToConfiguredPort()
    {
        _listener = new TcpListener(IPAddress.Any, _configuredPort);
        _listener.Start();
        return _configuredPort;
    }

    private void RemoveClient(ClientConnection connection)
    {
        lock (_sync)
        {
            _clients.Remove(connection);
        }

        connection.Dispose();
        ClientsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }

    private sealed record ClientConnection(TcpClient Client, StreamWriter Writer) : IDisposable
    {
        public void Dispose()
        {
            try
            {
                Writer.Dispose();
            }
            catch
            {
            }

            try
            {
                Client.Dispose();
            }
            catch
            {
            }
        }
    }
}
