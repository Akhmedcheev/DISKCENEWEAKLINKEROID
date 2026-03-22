using System.Net;
using System.Net.Sockets;
using WeakestLink.Network;

namespace WeakestLink.Tests;

public sealed class GameServerTests
{
    [Fact]
    public void Start_WhenConfiguredPortIsUnavailable_ThrowsWithoutFallback()
    {
        using var occupiedSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        {
            ExclusiveAddressUse = true
        };
        occupiedSocket.Bind(new IPEndPoint(IPAddress.Any, 0));
        occupiedSocket.Listen(1);
        var occupiedPort = ((IPEndPoint)occupiedSocket.LocalEndPoint!).Port;

        using var server = new GameServer(occupiedPort);

        var exception = Assert.Throws<InvalidOperationException>(() => server.Start());

        Assert.Contains(occupiedPort.ToString(), exception.Message);
        Assert.False(server.IsRunning);
        Assert.Equal(0, server.Port);
        Assert.Equal($"Не удалось запустить сервер на порту {occupiedPort}.", server.StatusMessage);
    }
}
