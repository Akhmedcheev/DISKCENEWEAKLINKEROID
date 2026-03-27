using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace WeakestLink.Network;

/// <summary>
/// HTTP-сервер для удалённого управления игрой с планшета / телефона.
/// Отдаёт touch panel HTML и JSON-состояние игры, а также пробрасывает команды в OperatorPanel.
/// </summary>
public sealed class WebRemoteController : IDisposable
{
    private static readonly JsonSerializerOptions WebJsonOptions = new(JsonSerializerDefaults.Web);
    private const string AuthCookieName = "wl_auth";
    private const string VoterCookieName = "wl_voter";

    private readonly int _port;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;

    public bool IsRunning => _listener?.IsListening == true;

    public int Port => _port;

    public string StatusMessage { get; private set; } = "Остановлен";

    public bool IsLocalhostOnly { get; private set; }

    public Func<WebRemoteStateSnapshot?>? StateProvider { get; set; }

    public Func<string?, WebRemoteVoteSnapshot?>? VoteStateProvider { get; set; }

    public string Pin { get; set; } = "0000";

    /// <summary>
    /// Fires when a remote command is received.
    /// The string argument is the normalized command name used by OperatorPanel.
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

            response.Headers.Add("Access-Control-Allow-Origin", "*");
            response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            response.Headers.Add("Access-Control-Allow-Headers", "Content-Type");

            if (request.HttpMethod == "OPTIONS")
            {
                response.StatusCode = 204;
                response.Close();
                return;
            }

            if (RequiresAuthentication(path) && !IsAuthenticated(request))
            {
                RedirectToLogin(request, response);
                return;
            }

            switch (path)
            {
                case "":
                case "index.html":
                    ServeControlPage(response);
                    return;

                case "login":
                    HandleLoginRequest(request, response);
                    return;

                case "vote":
                case "vote.html":
                    ServeVotePage(response);
                    return;

                case "status":
                    SendJson(response, """{"status":"ok"}""");
                    return;

                case "test":
                    SendText(response, "OK");
                    return;

                case "api/state":
                    SendJson(response, BuildStateJson());
                    return;

                case "api/vote-state":
                    SendJson(response, BuildVoteStateJson(request));
                    return;

                case "api/register-voter":
                    HandleRegisterVoter(request, response);
                    return;

                case "api/cast-vote":
                    HandleCastVote(request, response);
                    return;

                case "api/command":
                case "cmd":
                    var command = ExtractCommand(request);
                    if (string.IsNullOrWhiteSpace(command))
                    {
                        SendJson(response, """{"error":"missing command"}""", 400);
                        return;
                    }

                    Log($"Web Remote команда: {command}");
                    CommandReceived?.Invoke(this, command);
                    SendJson(response, JsonSerializer.Serialize(new { executed = command }, WebJsonOptions));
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

    private string BuildStateJson()
    {
        var snapshot = StateProvider?.Invoke() ?? new WebRemoteStateSnapshot();
        return JsonSerializer.Serialize(snapshot, WebJsonOptions);
    }

    private string BuildVoteStateJson(HttpListenerRequest request)
    {
        var snapshot = GetVoteStateSnapshot(GetVoterFromRequest(request));
        return JsonSerializer.Serialize(snapshot, WebJsonOptions);
    }

    private WebRemoteVoteSnapshot GetVoteStateSnapshot(string? voterName)
    {
        return VoteStateProvider?.Invoke(voterName) ?? new WebRemoteVoteSnapshot();
    }

    private void HandleLoginRequest(HttpListenerRequest request, HttpListenerResponse response)
    {
        var returnUrl = DecodeQueryValue(request.QueryString["returnUrl"]);
        if (!IsSafeReturnUrl(returnUrl))
        {
            returnUrl = "/";
        }

        if (request.HttpMethod.Equals("POST", StringComparison.OrdinalIgnoreCase))
        {
            var formValues = ReadFormValues(request);
            var pin = formValues.TryGetValue("pin", out var pinValue)
                ? pinValue
                : string.Empty;
            if (formValues.TryGetValue("returnUrl", out var postedReturnUrl) && IsSafeReturnUrl(postedReturnUrl))
            {
                returnUrl = postedReturnUrl;
            }

            if (string.Equals(pin, Pin, StringComparison.Ordinal))
            {
                response.SetCookie(new Cookie(AuthCookieName, Uri.EscapeDataString(Pin), "/")
                {
                    HttpOnly = true,
                    Expires = DateTime.UtcNow.AddDays(14)
                });
                response.Redirect(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
                response.Close();
                return;
            }

            ServeLoginPage(response, "Неверный PIN-код", returnUrl);
            return;
        }

        ServeLoginPage(response, string.Empty, returnUrl);
    }

    private void HandleRegisterVoter(HttpListenerRequest request, HttpListenerResponse response)
    {
        var name = DecodeQueryValue(request.QueryString["name"]);
        var state = GetVoteStateSnapshot(null);

        if (string.IsNullOrWhiteSpace(name))
        {
            SendJson(response, """{"error":"missing voter name"}""", 400);
            return;
        }

        if (!state.ActivePlayers.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            SendJson(response, JsonSerializer.Serialize(new
            {
                error = "unknown voter",
                requested = name,
                activePlayers = state.ActivePlayers
            }, WebJsonOptions), 400);
            return;
        }

        SetVoterCookie(response, name);
        var registeredState = GetVoteStateSnapshot(name);
        SendJson(response, JsonSerializer.Serialize(registeredState, WebJsonOptions));
    }

    private void HandleCastVote(HttpListenerRequest request, HttpListenerResponse response)
    {
        var voter = GetVoterFromRequest(request);
        if (string.IsNullOrWhiteSpace(voter))
        {
            SendJson(response, """{"error":"missing voter cookie"}""", 401);
            return;
        }

        var state = GetVoteStateSnapshot(voter);
        if (!state.IsRegistered)
        {
            SendJson(response, """{"error":"voter is not registered"}""", 401);
            return;
        }

        if (!state.CanVote)
        {
            SendJson(response, JsonSerializer.Serialize(new
            {
                error = "voting is closed",
                gameState = state.GameState,
                votesAccepted = state.VotesAccepted
            }, WebJsonOptions), 409);
            return;
        }

        var target = DecodeQueryValue(request.QueryString["target"]);
        if (string.IsNullOrWhiteSpace(target))
        {
            SendJson(response, """{"error":"missing target"}""", 400);
            return;
        }

        if (!state.Candidates.Contains(target, StringComparer.OrdinalIgnoreCase))
        {
            SendJson(response, JsonSerializer.Serialize(new
            {
                error = "invalid target",
                target,
                candidates = state.Candidates
            }, WebJsonOptions), 400);
            return;
        }

        var command = $"playervote:{voter}:{target}";
        Log($"Web Remote голос: {voter} -> {target}");
        CommandReceived?.Invoke(this, command);
        var updatedState = GetVoteStateSnapshot(voter);
        SendJson(response, JsonSerializer.Serialize(updatedState, WebJsonOptions));
    }

    private static string ExtractCommand(HttpListenerRequest request)
    {
        var action = request.QueryString["action"] ?? request.QueryString["command"];
        if (!string.IsNullOrWhiteSpace(action))
        {
            return NormalizeCommand(action);
        }

        if (!request.HasEntityBody)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
        var body = reader.ReadToEnd().Trim();
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        if (body.StartsWith('{'))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.TryGetProperty("command", out var commandProperty) &&
                    commandProperty.ValueKind == JsonValueKind.String)
                {
                    return NormalizeCommand(commandProperty.GetString());
                }

                if (document.RootElement.TryGetProperty("action", out var actionProperty) &&
                    actionProperty.ValueKind == JsonValueKind.String)
                {
                    return NormalizeCommand(actionProperty.GetString());
                }
            }
            catch
            {
            }
        }

        return NormalizeCommand(body);
    }

    private static string NormalizeCommand(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return string.Empty;
        }

        var decoded = Uri.UnescapeDataString(command.Trim());
        var separatorIndex = decoded.IndexOf(':');
        var verb = separatorIndex >= 0
            ? decoded[..separatorIndex]
            : decoded;
        var payload = separatorIndex >= 0
            ? decoded[separatorIndex..]
            : string.Empty;

        var normalized = verb
            .Trim()
            .ToLowerInvariant()
            .Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal);

        var normalizedVerb = normalized switch
        {
            "start" or "startround" or "startclock" => "start",
            "ready" => "ready",
            "correct" => "correct",
            "wrong" => "wrong",
            "pass" => "pass",
            "bank" => "bank",
            "next" => "next",
            "endround" => "endround",
            "startvoting" or "votestart" => "votestart",
            "endvoting" or "voteend" => "voteend",
            "reveal" => "reveal",
            "verdict" => "verdict",
            "eliminate" => "eliminate",
            "eliminateplayer" => "eliminateplayer",
            "playervote" => "playervote",
            "nextround" => "nextround",
            "startduel" => "startduel",
            "stopaudio" => "stopaudio",
            "panic" => "panic",
            _ => normalized
        };

        return normalizedVerb + payload;
    }

    private static string DecodeQueryValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : Uri.UnescapeDataString(value).Trim();
    }

    private bool IsAuthenticated(HttpListenerRequest request)
    {
        var cookieValue = request.Cookies[AuthCookieName]?.Value;
        if (string.IsNullOrWhiteSpace(cookieValue))
        {
            return false;
        }

        return string.Equals(Uri.UnescapeDataString(cookieValue), Pin, StringComparison.Ordinal);
    }

    private static bool RequiresAuthentication(string path)
    {
        return path switch
        {
            "login" or
            "test" or
            "status" or
            "vote" or
            "vote.html" or
            "api/vote-state" or
            "api/register-voter" or
            "api/cast-vote" => false,
            _ => true
        };
    }

    private static void RedirectToLogin(HttpListenerRequest request, HttpListenerResponse response)
    {
        var returnUrl = request.Url?.AbsolutePath ?? "/";
        if (!string.IsNullOrWhiteSpace(request.Url?.Query))
        {
            returnUrl += request.Url.Query;
        }

        response.Redirect($"/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        response.Close();
    }

    private static bool IsSafeReturnUrl(string? returnUrl)
    {
        return string.IsNullOrWhiteSpace(returnUrl) ||
               (returnUrl.StartsWith("/", StringComparison.Ordinal) &&
                !returnUrl.StartsWith("//", StringComparison.Ordinal));
    }

    private static Dictionary<string, string> ReadFormValues(HttpListenerRequest request)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!request.HasEntityBody)
        {
            return values;
        }

        using var reader = new StreamReader(request.InputStream, request.ContentEncoding ?? Encoding.UTF8);
        var body = reader.ReadToEnd();
        if (string.IsNullOrWhiteSpace(body))
        {
            return values;
        }

        foreach (var part in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separatorIndex = part.IndexOf('=');
            var key = separatorIndex >= 0 ? part[..separatorIndex] : part;
            var value = separatorIndex >= 0 ? part[(separatorIndex + 1)..] : string.Empty;
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            values[Uri.UnescapeDataString(key)] = Uri.UnescapeDataString(value.Replace("+", " ", StringComparison.Ordinal));
        }

        return values;
    }

    private static string GetVoterFromRequest(HttpListenerRequest request)
    {
        var value = request.Cookies[VoterCookieName]?.Value;
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : Uri.UnescapeDataString(value).Trim();
    }

    private static void SetVoterCookie(HttpListenerResponse response, string voterName)
    {
        response.SetCookie(new Cookie(VoterCookieName, Uri.EscapeDataString(voterName), "/")
        {
            HttpOnly = false,
            Expires = DateTime.UtcNow.AddDays(14)
        });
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

    private static void SendText(HttpListenerResponse response, string text, int statusCode = 200)
    {
        response.StatusCode = statusCode;
        response.ContentType = "text/plain; charset=utf-8";
        var buffer = Encoding.UTF8.GetBytes(text);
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
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover" />
            <title>Слабое звено — Touch Panel</title>
            <style>
            :root{
              --bg:#050510;
              --panel:#0d0d1f;
              --panel-2:#12162a;
              --border:#1a1a2e;
              --text:#f2f5ff;
              --muted:#98a4c7;
              --live:#0f6a4b;
              --vote:#53308f;
              --ready:#0e4e76;
              --final:#6d2b32;
              --warn:#f2b544;
              --danger:#ff6e78;
              --accent:#6db7ff;
            }
            *{box-sizing:border-box}
            html,body{margin:0;padding:0;background:var(--bg);color:var(--text);font-family:Segoe UI,system-ui,sans-serif;overflow:hidden}
            body{min-height:100dvh;padding:16px 16px calc(16px + env(safe-area-inset-bottom));display:flex;flex-direction:column;gap:14px}
            .shell{display:flex;flex-direction:column;gap:14px;min-height:0;flex:1}
            .panel{background:linear-gradient(180deg,var(--panel),#090c18);border:1px solid var(--border);border-radius:22px;padding:16px}
            .hud{display:grid;grid-template-columns:1fr auto;gap:12px;align-items:center}
            .title{font-size:24px;font-weight:800;letter-spacing:.04em}
            .subtitle{margin-top:6px;color:var(--muted);font-size:13px}
            .pills{display:flex;flex-wrap:wrap;gap:8px;justify-content:flex-end}
            .pill,.badge{padding:10px 14px;border-radius:999px;border:1px solid var(--border);background:rgba(255,255,255,.03);font-weight:700}
            .badge.live{background:rgba(16,106,75,.25);border-color:#20916d}
            .badge.vote{background:rgba(83,48,143,.35);border-color:#8d65d7}
            .badge.ready{background:rgba(14,78,118,.3);border-color:#3f92c9}
            .badge.final{background:rgba(109,43,50,.35);border-color:#ca6772}
            .badge.idle{background:rgba(255,255,255,.04)}
            .content{display:flex;flex-direction:column;gap:14px;min-height:0;flex:1}
            .section{display:none;flex-direction:column;gap:14px;min-height:0}
            .section.active{display:flex}
            .grid-2{display:grid;grid-template-columns:1fr 1fr;gap:12px}
            .metric{background:var(--panel-2);border:1px solid var(--border);border-radius:18px;padding:14px}
            .metric .label{font-size:12px;color:var(--muted);text-transform:uppercase;letter-spacing:.08em}
            .metric .value{margin-top:8px;font-size:24px;font-weight:800}
            .timer{font-size:56px;font-weight:900;text-align:center}
            .timer.danger{color:var(--danger)}
            .question{font-size:22px;font-weight:700;line-height:1.3}
            .answer{font-size:18px;color:#ffd56e}
            .players{display:flex;flex-wrap:wrap;gap:8px}
            .player-pill{padding:8px 12px;border-radius:999px;background:#151b2b;border:1px solid #22304a;color:var(--muted)}
            .controls{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px}
            .controls.triple{grid-template-columns:repeat(3,minmax(0,1fr))}
            .controls.quad{grid-template-columns:repeat(4,minmax(0,1fr))}
            button{border:1px solid var(--border);border-radius:18px;background:#161c30;color:var(--text);font-size:19px;font-weight:800;padding:28px 18px;cursor:pointer}
            button.primary{background:#17315f;border-color:#3772d6}
            button.success{background:#154c36;border-color:#27966b}
            button.warning{background:#5b3a12;border-color:#c38a35}
            button.danger{background:#5d1f29;border-color:#d15f6b}
            button.ghost{background:#121727}
            button.phase-active{background:#17315f;border-color:#3772d6}
            button.phase-done{background:#154c36;border-color:#27966b}
            button.vote-option{padding:18px 14px;font-size:16px;background:#121727}
            button.vote-option.selected{background:linear-gradient(180deg,#8800aa,#550077);border-color:#cc88ff}
            .service{display:grid;grid-template-columns:1fr 1fr;gap:12px}
            .statusline{color:var(--muted);font-size:13px;text-align:center}
            .mono{font-family:Consolas,monospace;white-space:pre-wrap}
            .stack{display:flex;flex-direction:column;gap:12px}
            .vote-players-card{display:none;flex-direction:column;gap:12px;margin-top:12px;padding-top:12px;border-top:1px solid var(--border)}
            .vote-players-card.active{display:flex}
            .vote-grid{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:8px}
            .vote-selected{font-size:14px;color:#d7c3ff;text-align:center}
            @media (max-width: 900px){
              body{padding:12px}
              .hud{grid-template-columns:1fr}
              .pills{justify-content:flex-start}
              .grid-2,.controls,.controls.triple,.controls.quad,.service,.vote-grid{grid-template-columns:1fr}
              .timer{font-size:48px}
            }
            </style>
            </head>
            <body>
            <div class="shell">
              <div class="panel hud">
                <div>
                  <div class="title">СЛАБОЕ ЗВЕНО — TOUCH PANEL</div>
                  <div class="subtitle" id="subtitle">Сенсорный пульт синхронизируется с игрой каждые 800 мс.</div>
                </div>
                <div class="pills">
                  <div class="pill" id="pillRound">R0</div>
                  <div class="pill" id="pillBank">Банк 0</div>
                  <div class="pill" id="pillTotal">Итого 0</div>
                  <div class="badge idle" id="stateBadge">IDLE</div>
                </div>
              </div>

              <div class="content">
                <div class="section active" id="secIdle">
                  <div class="panel stack">
                    <div class="question" id="idleTitle">Ожидание команды</div>
                    <div class="statusline" id="idleState">Пульт готов к работе.</div>
                    <div class="players" id="idlePlayers"></div>
                  </div>
                  <div class="panel">
                    <div class="controls">
                      <button class="primary" onclick="sendCommand('READY')">READY</button>
                      <button class="ghost" onclick="sendCommand('START_VOTING')">ГОЛОСОВАНИЕ</button>
                    </div>
                  </div>
                </div>

                <div class="section" id="secReady">
                  <div class="panel stack">
                    <div class="timer" id="readyTimer">0:00</div>
                    <div class="statusline">Раунд подготовлен. Можно запускать таймер.</div>
                  </div>
                  <div class="panel">
                    <button class="success" onclick="sendCommand('START_ROUND')">START O'CLOCK</button>
                  </div>
                </div>

                <div class="section" id="secPlaying">
                  <div class="panel stack">
                    <div class="grid-2">
                      <div class="metric">
                        <div class="label">Текущий игрок</div>
                        <div class="value" id="playPlayer">—</div>
                      </div>
                      <div class="metric">
                        <div class="label">Таймер</div>
                        <div class="value timer" id="playTimer">0:00</div>
                      </div>
                    </div>
                    <div class="question" id="playQuestion">Вопрос появится здесь</div>
                    <div class="answer" id="playAnswer">—</div>
                  </div>
                  <div class="panel">
                    <div class="controls triple">
                      <button class="warning" onclick="sendCommand('BANK')">БАНК</button>
                      <button class="success" onclick="sendCommand('CORRECT')">ВЕРНО</button>
                      <button class="danger" onclick="sendCommand('WRONG')">НЕВЕРНО</button>
                    </div>
                    <div class="controls" style="margin-top:12px">
                      <button class="ghost" onclick="sendCommand('PASS')">ПАСС</button>
                      <button class="ghost" onclick="sendCommand('NEXT')">СЛЕД. ВОПРОС</button>
                    </div>
                  </div>
                </div>

                <div class="section" id="secVoting">
                  <div class="panel stack">
                    <div class="grid-2">
                      <div class="metric">
                        <div class="label">Фаза</div>
                        <div class="value" id="votePhase">Голосование</div>
                      </div>
                      <div class="metric" style="display:none">
                        <div class="label">Таймер</div>
                        <div class="value timer" id="voteTimer">0:45</div>
                      </div>
                    </div>
                    <div class="question" id="voteTally">Ожидание голосов.</div>
                    <div class="statusline" id="voteTie">Без ничьей.</div>
                  </div>
                  <div class="panel">
                    <div class="controls quad">
                      <button id="btnStartVotePhase" class="ghost" onclick="sendCommand('START_VOTING')">1. VOTE</button>
                      <button id="btnEndVotePhase" class="ghost" onclick="sendCommand('END_VOTING')">2. END</button>
                      <button id="btnRevealPhase" class="ghost" onclick="sendCommand('REVEAL')">3. REVEAL</button>
                      <button id="btnVerdictPhase" class="ghost" onclick="sendCommand('VERDICT')">4. VERDICT</button>
                    </div>
                    <div class="vote-players-card" id="votePlayersCard">
                      <div class="statusline">Выбор кандидата на выбывание для комбобокса оператора.</div>
                      <div class="vote-grid" id="votePlayerGrid"></div>
                      <div class="vote-selected" id="voteSelected">Кандидат не выбран.</div>
                      <div class="controls" style="margin-top:4px">
                        <button id="btnSelectElimination" class="warning" style="display:none" onclick="confirmEliminationSelection()">ВЫБРАТЬ КАНДИДАТА</button>
                        <button class="danger" onclick="sendCommand('ELIMINATE')">ФАКТ. ВЫБЫВАНИЕ</button>
                      </div>
                    </div>
                    <div class="controls" style="margin-top:12px">
                      <button class="ghost" onclick="sendCommand('NEXT_ROUND')">СЛЕДУЮЩИЙ РАУНД</button>
                    </div>
                  </div>
                </div>

                <div class="section" id="secFinal">
                  <div class="panel stack">
                    <div class="grid-2">
                      <div class="metric">
                        <div class="label">Финалист 1</div>
                        <div class="value" id="finalist1">—</div>
                      </div>
                      <div class="metric">
                        <div class="label">Финалист 2</div>
                        <div class="value" id="finalist2">—</div>
                      </div>
                    </div>
                    <div class="question" id="finalQuestion">Вопрос появится здесь</div>
                    <div class="answer" id="finalAnswer">—</div>
                  </div>
                  <div class="panel">
                    <div class="controls">
                      <button class="success" onclick="sendCommand('CORRECT')">ВЕРНО</button>
                      <button class="danger" onclick="sendCommand('WRONG')">НЕВЕРНО</button>
                    </div>
                    <div class="controls" style="margin-top:12px">
                      <button class="ghost" onclick="sendCommand('START_DUEL')">СЛЕД. ВОПРОС</button>
                    </div>
                  </div>
                </div>
              </div>

              <div class="panel">
                <div class="service">
                  <button class="ghost" onclick="sendCommand('STOP_AUDIO')">СТОП АУДИО</button>
                  <button class="danger" onclick="panicCommand()">ПАНИКА</button>
                </div>
                <div class="statusline" id="statusLine" style="margin-top:12px">Ожидание состояния…</div>
              </div>
            </div>

            <script>
            const els = {
              pillRound: document.getElementById('pillRound'),
              pillBank: document.getElementById('pillBank'),
              pillTotal: document.getElementById('pillTotal'),
              stateBadge: document.getElementById('stateBadge'),
              subtitle: document.getElementById('subtitle'),
              statusLine: document.getElementById('statusLine'),
              idleTitle: document.getElementById('idleTitle'),
              idleState: document.getElementById('idleState'),
              idlePlayers: document.getElementById('idlePlayers'),
              readyTimer: document.getElementById('readyTimer'),
              playPlayer: document.getElementById('playPlayer'),
              playTimer: document.getElementById('playTimer'),
              playQuestion: document.getElementById('playQuestion'),
              playAnswer: document.getElementById('playAnswer'),
              votePhase: document.getElementById('votePhase'),
              voteTimer: document.getElementById('voteTimer'),
              voteTally: document.getElementById('voteTally'),
              voteTie: document.getElementById('voteTie'),
              votePlayersCard: document.getElementById('votePlayersCard'),
              votePlayerGrid: document.getElementById('votePlayerGrid'),
              voteSelected: document.getElementById('voteSelected'),
              btnSelectElimination: document.getElementById('btnSelectElimination'),
              btnStartVotePhase: document.getElementById('btnStartVotePhase'),
              btnEndVotePhase: document.getElementById('btnEndVotePhase'),
              btnRevealPhase: document.getElementById('btnRevealPhase'),
              btnVerdictPhase: document.getElementById('btnVerdictPhase'),
              finalist1: document.getElementById('finalist1'),
              finalist2: document.getElementById('finalist2'),
              finalQuestion: document.getElementById('finalQuestion'),
              finalAnswer: document.getElementById('finalAnswer')
            };

            const sections = {
              idle: document.getElementById('secIdle'),
              ready: document.getElementById('secReady'),
              playing: document.getElementById('secPlaying'),
              voting: document.getElementById('secVoting'),
              final: document.getElementById('secFinal')
            };

            let lastState = null;
            let eliminationTarget = '';

            function showSection(name) {
              Object.entries(sections).forEach(([key, element]) => {
                element.classList.toggle('active', key === name);
              });
            }

            function setPlayers(players) {
              els.idlePlayers.replaceChildren();
              (players || []).forEach(player => {
                const pill = document.createElement('div');
                pill.className = 'player-pill';
                pill.textContent = player;
                els.idlePlayers.appendChild(pill);
              });
            }

            function updateVotePhaseButtons(state) {
              const phaseIndex = state.gameState === 'Elimination'
                ? 3
                : state.gameState === 'Discussion'
                  ? 3
                  : state.gameState === 'Reveal'
                    ? 2
                    : state.votesAccepted
                      ? 1
                      : 0;

              [
                els.btnStartVotePhase,
                els.btnEndVotePhase,
                els.btnRevealPhase,
                els.btnVerdictPhase
              ].forEach((button, index) => {
                button.classList.remove('phase-active', 'phase-done');
                if (index < phaseIndex) {
                  button.classList.add('phase-done');
                } else if (index === phaseIndex) {
                  button.classList.add('phase-active');
                }
              });
            }

            function renderVotePlayers(state) {
              const canSelectCandidate = ['Discussion', 'Reveal', 'Elimination'].includes(state.gameState || '');
              els.votePlayersCard.classList.toggle('active', canSelectCandidate);
              if (!canSelectCandidate) {
                eliminationTarget = '';
                els.votePlayerGrid.replaceChildren();
                els.voteSelected.textContent = 'Кандидат не выбран.';
                els.btnSelectElimination.style.display = 'none';
                return;
              }

              const activeTarget = eliminationTarget || state.selectedEliminationPlayer || '';
              if (!eliminationTarget && activeTarget) {
                eliminationTarget = activeTarget;
              }

              els.votePlayerGrid.replaceChildren();
              (state.activePlayers || []).forEach(player => {
                const button = document.createElement('button');
                button.className = 'vote-option' + (player === activeTarget ? ' selected' : '');
                button.textContent = player;
                button.dataset.name = player;
                button.onclick = () => {
                  eliminationTarget = player;
                  renderVotePlayers(state);
                };
                els.votePlayerGrid.appendChild(button);
              });

              els.voteSelected.textContent = activeTarget
                ? 'Выбран кандидат: ' + activeTarget
                : 'Кандидат не выбран.';
              els.btnSelectElimination.style.display = activeTarget ? 'block' : 'none';
            }

            function updateBadge(state) {
              const label = state.isFinalDuel
                ? 'ФИНАЛ'
                : state.isVoting
                  ? 'ГОЛОС.'
                  : state.isPlaying
                    ? 'PLAYING'
                    : state.isRoundReady
                      ? 'READY'
                      : state.gameState || 'IDLE';
              const mode = state.isFinalDuel
                ? 'final'
                : state.isVoting
                  ? 'vote'
                  : state.isPlaying
                    ? 'live'
                    : state.isRoundReady
                      ? 'ready'
                      : 'idle';

              els.stateBadge.textContent = label;
              els.stateBadge.className = 'badge ' + mode;
            }

            function render(state) {
              lastState = state;
              els.pillRound.textContent = 'R' + (state.round || 0);
              els.pillBank.textContent = 'Банк ' + (state.bank || '0');
              els.pillTotal.textContent = 'Итого ' + (state.totalBank || '0');
              els.subtitle.textContent = state.currentPlayer
                ? 'Текущий игрок: ' + state.currentPlayer
                : 'Сенсорный пульт синхронизируется с игрой каждые 800 мс.';
              updateBadge(state);

              els.idleTitle.textContent = state.isPreGame
                ? 'Пре-игра'
                : state.isRoundReady
                  ? 'Раунд готов'
                  : 'Ожидание команды';
              els.idleState.textContent = state.gameState || 'Idle';
              setPlayers(state.activePlayers);

              els.readyTimer.textContent = state.timer || '0:00';

              els.playPlayer.textContent = state.currentPlayer || '—';
              els.playTimer.textContent = state.timer || '0:00';
              els.playTimer.className = 'value timer' + ((state.timer || '').endsWith(':10') || (state.timer || '').endsWith(':09') || (state.timer || '').endsWith(':08') || (state.timer || '').endsWith(':07') || (state.timer || '').endsWith(':06') || (state.timer || '').endsWith(':05') || (state.timer || '').endsWith(':04') || (state.timer || '').endsWith(':03') || (state.timer || '').endsWith(':02') || (state.timer || '').endsWith(':01') || (state.timer || '').endsWith(':00') ? ' danger' : '');
              els.playQuestion.textContent = state.question || 'Вопрос появится здесь';
              els.playAnswer.textContent = state.answer || '—';

              els.votePhase.textContent = state.votingStage || state.gameState || 'Голосование';
              els.voteTimer.textContent = state.timer || '0:45';
              els.voteTally.textContent = state.votingTally || 'Ожидание голосов.';
              els.voteTie.textContent = state.votingTie || 'Без ничьей.';
              updateVotePhaseButtons(state);
              renderVotePlayers(state);

              els.finalist1.textContent = state.finalist1 || '—';
              els.finalist2.textContent = state.finalist2 || '—';
              els.finalQuestion.textContent = state.question || 'Вопрос появится здесь';
              els.finalAnswer.textContent = state.answer || '—';

              if (state.isFinalDuel) {
                showSection('final');
              } else if (state.isVoting) {
                showSection('voting');
              } else if (state.isPlaying) {
                showSection('playing');
              } else if (state.isRoundReady) {
                showSection('ready');
              } else {
                showSection('idle');
              }
            }

            async function refreshState() {
              try {
                const response = await fetch('/api/state', { cache: 'no-store' });
                const state = await response.json();
                render(state);
              } catch (error) {
                els.statusLine.textContent = 'Ошибка чтения состояния: ' + error.message;
              }
            }

            async function sendCommand(command) {
              els.statusLine.textContent = 'Отправлено: ' + command;
              try {
                await fetch('/api/command', {
                  method: 'POST',
                  headers: { 'Content-Type': 'application/json' },
                  body: JSON.stringify({ command })
                });
                await refreshState();
              } catch (error) {
                els.statusLine.textContent = 'Ошибка: ' + error.message;
              }
            }

            function confirmEliminationSelection() {
              if (!eliminationTarget) {
                return;
              }

              if (confirm('Выбрать кандидата на выбывание: ' + eliminationTarget + '?')) {
                sendCommand('ELIMINATE_PLAYER:' + eliminationTarget);
              }
            }

            function panicCommand() {
              if (confirm('Остановить игру и звук аварийной командой?')) {
                sendCommand('PANIC');
              }
            }

            refreshState();
            setInterval(refreshState, 800);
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

    private static void ServeVotePage(HttpListenerResponse response)
    {
        const string html = """
            <!DOCTYPE html>
            <html lang="ru">
            <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover" />
            <title>Слабое звено — Голосование</title>
            <style>
            :root{
              --bg:#050510;
              --panel:#0d0d1f;
              --panel-2:#12162a;
              --border:#1a1a2e;
              --text:#f2f5ff;
              --muted:#98a4c7;
              --accent:#6db7ff;
              --accent-2:#c983ff;
              --success:#2bd18b;
              --warning:#f2b544;
            }
            *{box-sizing:border-box}
            html,body{margin:0;padding:0;background:var(--bg);color:var(--text);font-family:Segoe UI,system-ui,sans-serif}
            body{min-height:100dvh;padding:18px 16px calc(18px + env(safe-area-inset-bottom));display:flex;flex-direction:column;gap:14px}
            .panel{background:linear-gradient(180deg,var(--panel),#090c18);border:1px solid var(--border);border-radius:24px;padding:18px}
            .stack{display:flex;flex-direction:column;gap:12px}
            .title{font-size:24px;font-weight:900;letter-spacing:.04em}
            .subtitle,.muted,.status{color:var(--muted)}
            .hud{display:grid;grid-template-columns:1fr auto;gap:12px;align-items:start}
            .badge{padding:10px 14px;border-radius:999px;border:1px solid var(--border);background:rgba(255,255,255,.04);font-weight:800}
            .voter{background:rgba(109,183,255,.12);border-color:#3772d6}
            .progress{background:rgba(201,131,255,.12);border-color:#8d65d7}
            .cards{display:flex;flex-direction:column;gap:14px}
            .card{display:none}
            .card.active{display:block}
            .name-grid{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:10px}
            .name-btn{border:1px solid var(--border);border-radius:18px;background:#151b2b;color:var(--text);font-size:17px;font-weight:800;padding:18px 14px;cursor:pointer}
            .name-btn.selected{background:linear-gradient(180deg,#8800aa,#550077);border-color:#cc88ff}
            .hero{font-size:28px;font-weight:900;line-height:1.15}
            .caption{font-size:15px;line-height:1.45}
            .vote-pill{display:inline-flex;align-self:flex-start;padding:8px 12px;border-radius:999px;border:1px solid #3a4d71;background:#121a29;color:#c9d8ff;font-weight:800}
            .choice{font-size:36px;font-weight:900;color:#fff}
            .choice.muted{font-size:24px}
            .cta{border:1px solid var(--border);border-radius:18px;background:#161c30;color:var(--text);font-size:16px;font-weight:800;padding:16px 14px;cursor:pointer}
            .cta.alt{background:#121727}
            .cta.success{background:#154c36;border-color:#27966b}
            .footer{margin-top:auto}
            @media (max-width: 720px){
              .hud{grid-template-columns:1fr}
              .name-grid{grid-template-columns:1fr}
              .choice{font-size:32px}
            }
            </style>
            </head>
            <body>
              <div class="panel stack">
                <div class="hud">
                  <div class="stack" style="gap:8px">
                    <div class="title">ГОЛОСОВАНИЕ ИГРОКА</div>
                    <div class="subtitle" id="stageLabel">Ожидание</div>
                    <div class="hero" id="headerText">Пульт голосования</div>
                    <div class="caption muted" id="subtitleText">Ожидание состояния игры.</div>
                  </div>
                  <div class="stack">
                    <div class="badge voter" id="voterBadge">Гость</div>
                    <div class="badge progress" id="progressBadge">0/0 проголосовали</div>
                  </div>
                </div>
                <div class="status" id="statusLine">Страница синхронизируется каждые 800 мс.</div>
              </div>

              <div class="cards">
                <div class="panel card" id="registerCard">
                  <div class="stack">
                    <div class="vote-pill">ШАГ 1</div>
                    <div class="hero">Выберите своё имя</div>
                    <div class="caption muted">Регистрация нужна один раз на устройстве. После этого вы увидите личный экран голосования.</div>
                    <div class="name-grid" id="registerGrid"></div>
                  </div>
                </div>

                <div class="panel card" id="waitingCard">
                  <div class="stack">
                    <div class="vote-pill">ОЖИДАНИЕ</div>
                    <div class="hero">Голосование ещё не открыто</div>
                    <div class="caption muted" id="waitingText">Когда оператор начнёт голосование, экран переключится автоматически.</div>
                  </div>
                </div>

                <div class="panel card" id="voteCard">
                  <div class="stack">
                    <div class="vote-pill">СДЕЛАЙТЕ ВЫБОР</div>
                    <div class="caption muted">Нельзя голосовать за самого себя. Голос можно поменять, пока оператор не зафиксировал результаты.</div>
                    <div class="name-grid" id="voteGrid"></div>
                  </div>
                </div>

                <div class="panel card" id="acceptedCard">
                  <div class="stack">
                    <div class="vote-pill">ГОЛОС ПРИНЯТ</div>
                    <div class="hero">Ваш голос сохранён</div>
                    <div class="choice" id="acceptedChoice">—</div>
                    <div class="caption muted">Ждите вскрытия табличек. Пока оператор не закрыл голосование, вы можете изменить выбор.</div>
                    <button class="cta alt" onclick="reopenVote()">ИЗМЕНИТЬ ГОЛОС</button>
                  </div>
                </div>

                <div class="panel card" id="revealCard">
                  <div class="stack">
                    <div class="vote-pill">МОЙ ГОЛОС</div>
                    <div class="hero">Табличка раскрыта</div>
                    <div class="choice" id="revealChoice">—</div>
                    <div class="caption muted">Этот выбор уже участвует в вердикте и показан как ваша табличка голосования.</div>
                  </div>
                </div>
              </div>

              <div class="panel footer">
                <div class="caption muted">Если имя выбрано неверно, очистите cookie `wl_voter` или откройте страницу в приватной вкладке.</div>
              </div>

            <script>
            const els = {
              stageLabel: document.getElementById('stageLabel'),
              headerText: document.getElementById('headerText'),
              subtitleText: document.getElementById('subtitleText'),
              voterBadge: document.getElementById('voterBadge'),
              progressBadge: document.getElementById('progressBadge'),
              statusLine: document.getElementById('statusLine'),
              waitingText: document.getElementById('waitingText'),
              registerCard: document.getElementById('registerCard'),
              waitingCard: document.getElementById('waitingCard'),
              voteCard: document.getElementById('voteCard'),
              acceptedCard: document.getElementById('acceptedCard'),
              revealCard: document.getElementById('revealCard'),
              registerGrid: document.getElementById('registerGrid'),
              voteGrid: document.getElementById('voteGrid'),
              acceptedChoice: document.getElementById('acceptedChoice'),
              revealChoice: document.getElementById('revealChoice')
            };

            let lastState = null;
            let editMode = false;

            function setActiveCard(activeCard) {
              [els.registerCard, els.waitingCard, els.voteCard, els.acceptedCard, els.revealCard]
                .forEach(card => card.classList.toggle('active', card === activeCard));
            }

            function renderNameButtons(items, container, handler, selectedName) {
              container.replaceChildren();
              (items || []).forEach(name => {
                const button = document.createElement('button');
                button.className = 'name-btn' + (name === selectedName ? ' selected' : '');
                button.textContent = name;
                button.onclick = () => handler(name);
                container.appendChild(button);
              });
            }

            function render(state) {
              lastState = state;
              els.stageLabel.textContent = state.stageLabel || state.gameState || 'Ожидание';
              els.headerText.textContent = state.header || 'Пульт голосования';
              els.subtitleText.textContent = state.subtitle || 'Ожидание состояния игры.';
              els.voterBadge.textContent = state.isRegistered ? ('Игрок: ' + state.voterName) : 'Гость';
              els.progressBadge.textContent = state.progressText || '0/0 проголосовали';
              els.statusLine.textContent = state.statusText || 'Страница синхронизируется каждые 800 мс.';
              els.waitingText.textContent = state.subtitle || 'Когда оператор начнёт голосование, экран переключится автоматически.';
              els.acceptedChoice.textContent = state.selectedTarget || '—';
              els.revealChoice.textContent = state.selectedTarget || '—';

              renderNameButtons(state.activePlayers, els.registerGrid, registerVoter, state.voterName);
              renderNameButtons(state.candidates, els.voteGrid, castVote, state.selectedTarget);

              if (!state.isRegistered) {
                editMode = false;
                setActiveCard(els.registerCard);
                return;
              }

              if (state.showVoteCard && state.selectedTarget) {
                editMode = false;
                setActiveCard(els.revealCard);
                return;
              }

              if (state.canVote && (!state.voteSubmitted || editMode)) {
                setActiveCard(els.voteCard);
                return;
              }

              if (state.voteSubmitted) {
                setActiveCard(els.acceptedCard);
                return;
              }

              editMode = false;
              setActiveCard(els.waitingCard);
            }

            async function refreshVoteState() {
              try {
                const response = await fetch('/api/vote-state', { cache: 'no-store' });
                const state = await response.json();
                render(state);
              } catch (error) {
                els.statusLine.textContent = 'Ошибка чтения состояния: ' + error.message;
              }
            }

            async function registerVoter(name) {
              els.statusLine.textContent = 'Регистрация: ' + name;
              try {
                const response = await fetch('/api/register-voter?name=' + encodeURIComponent(name), { cache: 'no-store' });
                const state = await response.json();
                editMode = false;
                render(state);
              } catch (error) {
                els.statusLine.textContent = 'Ошибка регистрации: ' + error.message;
              }
            }

            async function castVote(target) {
              if (!confirm('Отдать голос против игрока "' + target + '"?')) {
                return;
              }

              els.statusLine.textContent = 'Голос отправляется: ' + target;
              try {
                const response = await fetch('/api/cast-vote?target=' + encodeURIComponent(target), { cache: 'no-store' });
                const state = await response.json();
                editMode = false;
                render(state);
              } catch (error) {
                els.statusLine.textContent = 'Ошибка отправки голоса: ' + error.message;
              }
            }

            function reopenVote() {
              editMode = true;
              if (lastState) {
                render(lastState);
              }
            }

            refreshVoteState();
            setInterval(refreshVoteState, 800);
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

    private static void ServeLoginPage(HttpListenerResponse response, string errorMessage, string returnUrl)
    {
        var safeError = WebUtility.HtmlEncode(errorMessage ?? string.Empty);
        var safeReturnUrl = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
        var errorBlock = string.IsNullOrWhiteSpace(safeError)
            ? string.Empty
            : $"<div class=\"error\">{safeError}</div>";

        var html = $$"""
            <!DOCTYPE html>
            <html lang="ru">
            <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover" />
            <title>Слабое Звено — Вход в пульт</title>
            <style>
            :root{
              --bg:#050510;
              --panel:#0d0d1f;
              --border:#1a1a2e;
              --text:#f2f5ff;
              --muted:#98a4c7;
              --gold:#f2b544;
              --danger:#ff7b86;
            }
            *{box-sizing:border-box}
            html,body{margin:0;padding:0;background:radial-gradient(circle at top,#132033 0,#050510 62%);color:var(--text);font-family:Segoe UI,system-ui,sans-serif}
            body{min-height:100dvh;display:grid;place-items:center;padding:18px}
            .card{width:min(420px,100%);background:linear-gradient(180deg,var(--panel),#090c18);border:1px solid var(--border);border-radius:26px;padding:28px}
            .title{font-size:30px;font-weight:900;letter-spacing:.04em}
            .subtitle{margin-top:10px;color:var(--muted);line-height:1.45}
            .label{display:block;margin-top:18px;margin-bottom:8px;color:var(--gold);font-size:12px;font-weight:800;letter-spacing:.08em}
            .input{width:100%;border:1px solid #2a3550;border-radius:18px;background:#111829;color:var(--text);padding:16px 18px;font-size:24px;font-weight:900;letter-spacing:.18em;text-align:center}
            .button{width:100%;margin-top:18px;border:1px solid #9b7d2e;border-radius:18px;background:linear-gradient(180deg,#5d4414,#3b2c0f);color:#fff7df;padding:16px;font-size:16px;font-weight:900;cursor:pointer}
            .error{margin-top:16px;padding:12px 14px;border-radius:16px;border:1px solid #7b2d37;background:rgba(123,45,55,.2);color:var(--danger);font-weight:700}
            </style>
            </head>
            <body>
              <div class="card">
                <div class="title">СЛАБОЕ ЗВЕНО</div>
                <div class="subtitle">Введите PIN-код для доступа к операторскому веб-пульту.</div>
                {{errorBlock}}
                <form method="post" action="/login">
                  <input type="hidden" name="returnUrl" value="{{safeReturnUrl}}" />
                  <label class="label" for="pinInput">PIN-КОД</label>
                  <input id="pinInput" class="input" type="password" name="pin" inputmode="numeric" maxlength="8" autofocus />
                  <button class="button" type="submit">ВОЙТИ</button>
                </form>
              </div>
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
