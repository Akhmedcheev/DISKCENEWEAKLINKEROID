using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Net.Sockets;
using WeakestLink.Network;

namespace WeakestLink.Tests;

public sealed class WebRemoteControllerTests
{
    [Fact]
    public async Task Start_ExposesDisplayUrl_AndServesStatusEndpoint()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port);
        using var client = new HttpClient();

        controller.Start();

        Assert.True(controller.IsRunning);
        Assert.Contains($":{port}/", controller.GetDisplayUrl());
        Assert.StartsWith("http://", controller.GetDisplayUrl(), StringComparison.Ordinal);

        var response = await client.GetStringAsync($"http://127.0.0.1:{port}/status");

        Assert.Equal("""{"status":"ok"}""", response);
    }

    [Fact]
    public async Task ApiState_ReturnsProvidedSnapshot()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port)
        {
            StateProvider = () => new WebRemoteStateSnapshot
            {
                GameState = "Voting",
                Question = "Кто слабое звено?",
                Answer = "Елена",
                Timer = "0:32",
                Bank = "12 000",
                TotalBank = "48 000",
                Round = 3,
                CurrentPlayer = "Максим",
                ActivePlayers = ["Максим", "Елена"],
                ChainIndex = 4,
                IsVoting = true,
                VotingStage = "ШАГ 3/4",
                VotingTally = "ВЫБЫВАЕТ Елена (3 голоса).",
                VotingTie = string.Empty,
                QuestionCount = 17
            }
        };
        using var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false
        };
        using var client = new HttpClient(handler);

        controller.Start();
        await LoginAsync(client, port, controller.Pin);

        var response = await client.GetStringAsync($"http://127.0.0.1:{port}/api/state");
        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;

        Assert.Equal("Voting", root.GetProperty("gameState").GetString());
        Assert.Equal("Кто слабое звено?", root.GetProperty("question").GetString());
        Assert.Equal("ШАГ 3/4", root.GetProperty("votingStage").GetString());
        Assert.Equal(17, root.GetProperty("questionCount").GetInt32());
    }

    [Fact]
    public async Task ApiCommand_NormalizesAndRaisesCommand()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port);
        using var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false
        };
        using var client = new HttpClient(handler);
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        controller.CommandReceived += (_, command) => completion.TrySetResult(command);
        controller.Start();
        await LoginAsync(client, port, controller.Pin);

        using var content = new StringContent("""{"command":"START_VOTING"}""", Encoding.UTF8, "application/json");
        await client.PostAsync($"http://127.0.0.1:{port}/api/command", content);

        var received = await completion.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal("votestart", received);
    }

    [Fact]
    public async Task ApiCommand_PreservesPayload_ForEliminationSelection()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port);
        using var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false
        };
        using var client = new HttpClient(handler);
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        controller.CommandReceived += (_, command) => completion.TrySetResult(command);
        controller.Start();
        await LoginAsync(client, port, controller.Pin);

        await client.GetStringAsync($"http://127.0.0.1:{port}/api/command?action={Uri.EscapeDataString("ELIMINATE_PLAYER:Иван Петров")}");

        var received = await completion.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal("eliminateplayer:Иван Петров", received);
    }

    [Fact]
    public async Task VoteEndpoints_RegisterVoter_AndCastVote_WithCookieState()
    {
        var port = GetFreePort();
        var activePlayers = new[] { "Иван", "Ольга", "Павел" };
        var votes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var receivedCommands = new List<string>();

        using var controller = new WebRemoteController(port)
        {
            VoteStateProvider = voterName =>
            {
                var normalizedVoter = activePlayers.FirstOrDefault(name =>
                    name.Equals(voterName ?? string.Empty, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
                var selectedTarget = !string.IsNullOrWhiteSpace(normalizedVoter) &&
                                     votes.TryGetValue(normalizedVoter, out var target)
                    ? target
                    : string.Empty;

                return new WebRemoteVoteSnapshot
                {
                    GameState = "Voting",
                    StageLabel = "ИДЁТ ГОЛОСОВАНИЕ",
                    Header = "Кого считаете слабым звеном?",
                    Subtitle = "Выберите одного из остальных игроков.",
                    StatusText = "Тестовое состояние",
                    ProgressText = $"{votes.Count}/{activePlayers.Length} проголосовали",
                    VoterName = normalizedVoter,
                    SelectedTarget = selectedTarget,
                    IsRegistered = !string.IsNullOrWhiteSpace(normalizedVoter),
                    CanRegister = true,
                    CanVote = !string.IsNullOrWhiteSpace(normalizedVoter),
                    VoteSubmitted = !string.IsNullOrWhiteSpace(selectedTarget),
                    VotesAccepted = false,
                    ShowVoteCard = false,
                    VotesSubmittedCount = votes.Count,
                    ExpectedVotesCount = activePlayers.Length,
                    ActivePlayers = activePlayers,
                    Candidates = string.IsNullOrWhiteSpace(normalizedVoter)
                        ? Array.Empty<string>()
                        : activePlayers.Where(name => !name.Equals(normalizedVoter, StringComparison.OrdinalIgnoreCase)).ToArray()
                };
            }
        };

        controller.CommandReceived += (_, command) =>
        {
            receivedCommands.Add(command);
            if (!command.StartsWith("playervote:", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var parts = command.Split(':', 3, StringSplitOptions.None);
            if (parts.Length == 3)
            {
                votes[parts[1]] = parts[2];
            }
        };

        using var handler = new HttpClientHandler { CookieContainer = new CookieContainer() };
        using var client = new HttpClient(handler);

        controller.Start();

        var registerResponse = await client.GetStringAsync($"http://127.0.0.1:{port}/api/register-voter?name={Uri.EscapeDataString("Иван")}");
        using var registerDocument = JsonDocument.Parse(registerResponse);
        var registerRoot = registerDocument.RootElement;

        Assert.True(registerRoot.GetProperty("isRegistered").GetBoolean());
        Assert.Equal("Иван", registerRoot.GetProperty("voterName").GetString());
        Assert.Equal(2, registerRoot.GetProperty("candidates").GetArrayLength());

        var voteResponse = await client.GetStringAsync($"http://127.0.0.1:{port}/api/cast-vote?target={Uri.EscapeDataString("Ольга")}");
        using var voteDocument = JsonDocument.Parse(voteResponse);
        var voteRoot = voteDocument.RootElement;

        Assert.Contains("playervote:Иван:Ольга", receivedCommands);
        Assert.True(voteRoot.GetProperty("voteSubmitted").GetBoolean());
        Assert.Equal("Ольга", voteRoot.GetProperty("selectedTarget").GetString());

        var stateResponse = await client.GetStringAsync($"http://127.0.0.1:{port}/api/vote-state");
        using var stateDocument = JsonDocument.Parse(stateResponse);
        var stateRoot = stateDocument.RootElement;

        Assert.Equal("Иван", stateRoot.GetProperty("voterName").GetString());
        Assert.Equal("Ольга", stateRoot.GetProperty("selectedTarget").GetString());
    }

    [Fact]
    public async Task VotePage_ReturnsHtml()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port);
        using var client = new HttpClient();

        controller.Start();

        var response = await client.GetStringAsync($"http://127.0.0.1:{port}/vote");

        Assert.Contains("ГОЛОСОВАНИЕ ИГРОКА", response, StringComparison.Ordinal);
        Assert.Contains("/api/vote-state", response, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RootPage_RequiresAuthentication_AndLoginUnlocksAccess()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port)
        {
            StateProvider = () => new WebRemoteStateSnapshot
            {
                GameState = "Idle"
            }
        };
        using var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false
        };
        using var client = new HttpClient(handler);

        controller.Start();

        var unauthenticated = await client.GetAsync($"http://127.0.0.1:{port}/");
        Assert.Equal(HttpStatusCode.Redirect, unauthenticated.StatusCode);
        Assert.Equal($"/login?returnUrl={Uri.EscapeDataString("/")}", unauthenticated.Headers.Location?.ToString());

        var loginPage = await client.GetStringAsync($"http://127.0.0.1:{port}/login");
        Assert.Contains("Введите PIN-код", loginPage, StringComparison.Ordinal);

        await LoginAsync(client, port, controller.Pin);

        var authenticated = await client.GetStringAsync($"http://127.0.0.1:{port}/");
        Assert.Contains("СЛАБОЕ ЗВЕНО — TOUCH PANEL", authenticated, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TestEndpoint_ReturnsOkPlainText()
    {
        var port = GetFreePort();
        using var controller = new WebRemoteController(port);
        using var client = new HttpClient();

        controller.Start();

        var response = await client.GetStringAsync($"http://127.0.0.1:{port}/test");

        Assert.Equal("OK", response);
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task LoginAsync(HttpClient client, int port, string pin)
    {
        using var content = new StringContent(
            $"pin={Uri.EscapeDataString(pin)}&returnUrl=%2F",
            Encoding.UTF8,
            "application/x-www-form-urlencoded");
        var response = await client.PostAsync($"http://127.0.0.1:{port}/login", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}
