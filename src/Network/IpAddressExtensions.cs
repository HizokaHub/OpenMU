// <copyright file="IpAddressExtensions.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Network;

using System.Diagnostics.CodeAnalysis;
using System.Net;

/// <summary>
/// Extensions for <see cref="IPAddress"/>.
/// </summary>
public static class IpAddressExtensions
{
    private static HashSet<IPAddress>? _localIpAddresses;

    /// <summary>
    /// Determines whether the address in on same (this) host.
    /// </summary>
    /// <param name="address">The next server address.</param>
    /// <returns>
    ///   <c>true</c> if the specified address is on same host as this machine; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsOnSameHost([NotNullWhen(true)] this IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        _localIpAddresses ??= Dns.GetHostAddresses(Dns.GetHostName()).ToHashSet();
        return _localIpAddresses.Contains(address);
    }

    /// <summary>
    /// Determines whether the address belongs to this host or to a private network (LAN or VPN).
    /// </summary>
    /// <param name="address">The address.</param>
    /// <returns>
    ///   <c>true</c> for loopback and private IPv4 addresses (10/8, 172.16/12, 192.168/16); otherwise, <c>false</c>.
    /// </returns>
    public static bool IsOnPrivateNetwork([NotNullWhen(true)] this IPAddress? address)
    {
        if (address is null)
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
            || (bytes[0] == 192 && bytes[1] == 168);
    }
}