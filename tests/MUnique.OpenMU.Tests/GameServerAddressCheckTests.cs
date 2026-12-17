// <copyright file="GameServerAddressCheckTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameServer;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Network;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests that the game server registers again when its (public) address changes.
/// </summary>
[TestFixture]
public class GameServerAddressCheckTests
{
    /// <summary>
    /// A new address is registered at the connect server; an unchanged one or a failed check is not.
    /// </summary>
    [Test]
    public async Task RegistersAgainWhenTheAddressChangesAsync()
    {
        var oldAddress = IPAddress.Parse("203.0.113.1");
        var newAddress = IPAddress.Parse("203.0.113.2");

        var resolver = new Mock<IIpAddressResolver>();
        var answers = 0;
        resolver.Setup(r => r.ResolveIPv4Async()).Returns(() => ++answers switch
        {
            1 or 2 => ValueTask.FromResult(oldAddress),
            3 => throw new HttpRequestException("no internet"),
            _ => ValueTask.FromResult(newAddress),
        });

        var registered = new List<IPEndPoint>();
        var observer = new Mock<IGameServerStateObserver>();
        observer.Setup(o => o.RegisterGameServer(It.IsAny<ServerInfo>(), It.IsAny<IPEndPoint>()))
            .Callback<ServerInfo, IPEndPoint>((_, endPoint) =>
            {
                lock (registered)
                {
                    registered.Add(endPoint);
                }
            });

        var context = new Mock<IGameServerContext>();
        context.Setup(c => c.PlugInManager).Returns(new PlugInManager([], NullLoggerFactory.Instance, null, null));

        var port = GetFreePort();
        var endPoint = new GameServerEndpoint { NetworkPort = port, Client = new GameClientDefinition() };
        var listener = new DefaultTcpGameServerListener(endPoint, new ServerInfo(1, "test", 0, 10), context.Object, observer.Object, resolver.Object, NullLoggerFactory.Instance)
        {
            AddressCheckInterval = TimeSpan.FromMilliseconds(20),
        };

        await listener.StartAsync().ConfigureAwait(false);
        try
        {
            for (var i = 0; i < 200 && answers < 8; i++)
            {
                await Task.Delay(20).ConfigureAwait(false);
            }
        }
        finally
        {
            listener.Stop();
        }

        Assert.That(registered.Select(r => r.Address), Is.EqualTo(new[] { oldAddress, newAddress }));
        Assert.That(registered.Select(r => r.Port), Is.All.EqualTo(port));
    }

    private static int GetFreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }
}
