using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace WeakestLink.Network;

/// <summary>
/// HTTP-сервер для удалённого управления игрой с планшета / телефона.
/// Дублирует ключевые действия пульта оператора через простые HTTP-запросы.
/// </summary>
public sealed class WebRemoteController : IDisposable
{
    private readonly int _port;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;

    public bool IsRunning => _listener?.IsListening == true;

    public int Port => _port;

    public string StatusMessage { get; private set; } = "Остановлен";

    public bool IsLocalhostOnly { get; private set; }

    /// <summary>
    /// Fires when a remote command is received.
    /// The string argument is the command name (e.g. "correct", "wrong", "bank", "start", "endround").
    /// </summary>
    public event EventHandler<string>? CommandReceived;

    public event EventHandler<string>? LogEmitted;

    public WebRemoteController(int port = 9000)
    {
        _port = port;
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
            StartListener(includeAllInterfaces: true);
            _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token));
        }
        catch (Exception ex)
        {
            DisposeListener();
            _cts?.Dispose();
            _cts = null;
            IsLocalhostOnly = false;
            StatusMessage = $"ошибка запуска: {ex.Message}";
            Log($"Ошибка запуска Web Remote: {ex.Message}");
        }
    }

    public void Stop()
    {
        _cts?.Cancel();

        try
        {
            DisposeListener();
        }
        catch
        {
        }

        _listener = null;
        IsLocalhostOnly = false;
        StatusMessage = "остановлен";
        Log("Web Remote остановлен.");
    }

    public string GetDisplayUrl()
    {
        if (!IsRunning)
        {
            return string.Empty;
        }

        var host = IsLocalhostOnly
            ? "localhost"
            : TryGetLanIpv4Address() ?? "localhost";

        return $"http://{host}:{_port}/";
    }

    private async Task ListenLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && _listener?.IsListening == true)
        {
            try
            {
                var context = await _listener.GetContextAsync().WaitAsync(cancellationToken);
                _ = Task.Run(() => HandleRequest(context), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                Log($"Web Remote ошибка: {ex.Message}");
            }
        }
    }

    private void StartListener(bool includeAllInterfaces)
    {
        try
        {
            _listener = CreateListener(includeAllInterfaces);
            _listener.Start();
            IsLocalhostOnly = !includeAllInterfaces;
        }
        catch (Exception ex) when (includeAllInterfaces && IsAccessDenied(ex))
        {
            DisposeListener();
            Log("Web Remote: нет прав на сетевой префикс, запускаю режим localhost-only.");
            _listener = CreateListener(includeAllInterfaces: false);
            _listener.Start();
            IsLocalhostOnly = true;
        }

        StatusMessage = GetDisplayUrl();
        if (IsLocalhostOnly)
        {
            StatusMessage += " (только localhost)";
        }

        Log($"Web Remote запущен: {StatusMessage}");
    }

    private HttpListener CreateListener(bool includeAllInterfaces)
    {
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{_port}/");
        listener.Prefixes.Add($"http://127.0.0.1:{_port}/");

        if (includeAllInterfaces)
        {
            listener.Prefixes.Add($"http://+:{_port}/");
        }

        return listener;
    }

    private void DisposeListener()
    {
        try
        {
            _listener?.Stop();
            _listener?.Close();
        }
        catch
        {
        }

        _listener = null;
    }

    private void HandleRequest(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;

        try
        {
            var path = request.Url?.AbsolutePath.TrimStart('/').ToLowerInvariant() ?? string.Empty;

            // CORS headers for browser-based remotes
            response.Headers.Add("Access-Control-Allow-Origin", "*");
            response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");

            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = 204;
                response.Close();
                return;
            }

            switch (path)
            {
                case "":
                case "index.html":
                    ServeControlPage(response);
                    return;

                case "status":
                    SendJson(response, """{"status":"ok"}""");
                    return;

                case "cmd":
                    var command = ExtractCommand(request);
                    if (string.IsNullOrWhiteSpace(command))
                    {
                        SendJson(response, """{"error":"missing command"}""", 400);
                        return;
                    }

                    Log($"Web Remote команда: {command}");
                    CommandReceived?.Invoke(this, command);
                    SendJson(response, $"{{\"executed\":\"{command}\"}}");
                    return;

                default:
                    SendJson(response, """{"error":"not found"}""", 404);
                    return;
            }
        }
        catch (Exception ex)
        {
            Log($"Web Remote ошибка обработки: {ex.Message}");
            try
            {
                response.StatusCode = 500;
                response.Close();
            }
            catch
            {
            }
        }
    }

    private static string ExtractCommand(HttpListenerRequest request)
    {
        // GET /cmd?action=correct  or  POST /cmd with body "correct"
        var action = request.QueryString["action"];
        if (!string.IsNullOrWhiteSpace(action))
        {
            return action.Trim().ToLowerInvariant();
        }

        if (request.HasEntityBody)
        {
            using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
            var body = reader.ReadToEnd().Trim();

            // Support JSON: {"action":"correct"}
            if (body.StartsWith('{'))
            {
                var match = System.Text.RegularExpressions.Regex.Match(body, "\"action\"\\s*:\\s*\"([^\"]+)\"");
                if (match.Success)
                {
                    return match.Groups[1].Value.ToLowerInvariant();
                }
            }

            return body.ToLowerInvariant();
        }

        return string.Empty;
    }

    private static void SendJson(HttpListenerResponse response, string json, int statusCode = 200)
    {
        response.StatusCode = statusCode;
        response.ContentType = "application/json; charset=utf-8";
        var buffer = Encoding.UTF8.GetBytes(json);
        response.ContentLength64 = buffer.Length;
        response.OutputStream.Write(buffer, 0, buffer.Length);
        response.Close();
    }

    private static void ServeControlPage(HttpListenerResponse response)
    {
        const string html = """
            <!DOCTYPE html>
            <html lang="ru">
            <head>
            <meta charset="utf-8"/>
            <meta name="viewport" content="width=device-width,initial-scale=1"/>
            <title>Слабое звено — Пульт</title>
            <style>
            *{box-sizing:border-box;margin:0;padding:0}
            body{font-family:system-ui,sans-serif;background:#0D0F13;color:#E8EAED;
                 display:flex;flex-direction:column;align-items:center;padding:16px;gap:12px}
            h1{font-size:1.2em;color:#0A84FF;margin-bottom:8px}
            .row{display:flex;gap:8px;flex-wrap:wrap;justify-content:center}
            button{font-size:1.1em;padding:14px 24px;border:1px solid #252A36;border-radius:12px;
                   background:#16191F;color:#E8EAED;cursor:pointer;min-width:100px;
                   transition:background .15s}
            button:active{background:#252A36}
            .green{background:#1B5E20;border-color:#2E7D32}
            .red{background:#7F1D1D;border-color:#B71C1C}
            .blue{background:#0D47A1;border-color:#1565C0}
            .orange{background:#E65100;border-color:#F57C00}
            .status{font-size:.85em;color:#9AA0A6;margin-top:8px}
            </style>
            </head>
            <body>
            <h1>СЛАБОЕ ЗВЕНО — ПУЛЬТ</h1>
            <div class="row">
              <button class="blue" onclick="cmd('ready')">READY</button>
              <button class="blue" onclick="cmd('start')">START</button>
              <button onclick="cmd('endround')">END ROUND</button>
            </div>
            <div class="row">
              <button class="green" onclick="cmd('correct')">ВЕРНО</button>
              <button class="red" onclick="cmd('wrong')">НЕВЕРНО</button>
              <button class="orange" onclick="cmd('bank')">БАНК</button>
            </div>
            <div class="row">
              <button onclick="cmd('votestart')">VOTE START</button>
              <button onclick="cmd('reveal')">REVEAL</button>
              <button onclick="cmd('eliminate')">ELIMINATE</button>
              <button onclick="cmd('nextround')">NEXT ROUND</button>
            </div>
            <div class="status" id="st">—</div>
            <script>
            async function cmd(action){
              document.getElementById('st').textContent='Отправлено: '+action;
              try{
                await fetch('/cmd?action='+encodeURIComponent(action),{method:'POST'});
              }catch(e){
                document.getElementById('st').textContent='Ошибка: '+e.message;
              }
            }
            </script>
            </body>
            </html>
            """;

        response.StatusCode = 200;
        response.ContentType = "text/html; charset=utf-8";
        var buffer = Encoding.UTF8.GetBytes(html);
        response.ContentLength64 = buffer.Length;
        response.OutputStream.Write(buffer, 0, buffer.Length);
        response.Close();
    }

    private void Log(string message)
    {
        LogEmitted?.Invoke(this, message);

        try
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "web_remote_status.txt");
            File.AppendAllText(logPath, $"[{DateTime.Now:HH:mm:ss}] {message}\n");
        }
        catch
        {
        }
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }

    private static bool IsAccessDenied(Exception exception)
    {
        if (exception is HttpListenerException httpException && httpException.NativeErrorCode == 5)
        {
            return true;
        }

        return exception.Message.Contains("Access is denied", StringComparison.OrdinalIgnoreCase) ||
               exception.Message.Contains("Отказано в доступе", StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryGetLanIpv4Address()
    {
        try
        {
            foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (networkInterface.OperationalStatus != OperationalStatus.Up ||
                    networkInterface.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                {
                    continue;
                }

                foreach (var address in networkInterface.GetIPProperties().UnicastAddresses)
                {
                    if (address.Address.AddressFamily != AddressFamily.InterNetwork ||
                        IPAddress.IsLoopback(address.Address))
                    {
                        continue;
                    }

                    var addressText = address.Address.ToString();
                    if (!addressText.StartsWith("169.254.", StringComparison.Ordinal))
                    {
                        return addressText;
                    }
                }
            }
        }
        catch
        {
        }

        return null;
    }
}
