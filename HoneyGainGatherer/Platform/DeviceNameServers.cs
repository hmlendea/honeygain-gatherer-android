using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;

namespace HoneyGainGatherer.Platform
{
    /// <summary>
    /// Reads the name servers of the active network, which the guest file system needs to resolve DNS.
    /// </summary>
    public static class DeviceNameServers
    {
        /// <summary>
        /// Gets the name servers of the active network, in the order that the system reports them.
        /// </summary>
        /// <returns>The IPv4 and IPv6 name servers, or the public resolvers when none are available.</returns>
        public static IReadOnlyList<string> GetAddresses()
        {
            List<string> addresses = [];

            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

                foreach (NetworkInterface networkInterface in interfaces)
                {
                    if (networkInterface.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }

                    IPInterfaceProperties properties = networkInterface.GetIPProperties();

                    foreach (IPAddress address in properties.DnsAddresses)
                    {
                        if (!address.Equals(IPAddress.Any) && !address.Equals(IPAddress.IPv6Any))
                        {
                            addresses.Add(address.ToString());
                        }
                    }
                }
            }
            catch (NetworkInformationException)
            {
                addresses.Clear();
            }
            catch (PlatformNotSupportedException)
            {
                addresses.Clear();
            }

            if (addresses.Count.Equals(0))
            {
                addresses.Add("1.1.1.1");
                addresses.Add("8.8.8.8");
            }

            return addresses;
        }
    }
}