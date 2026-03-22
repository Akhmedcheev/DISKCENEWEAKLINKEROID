using System.Net;
using System.Net.Http;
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

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
