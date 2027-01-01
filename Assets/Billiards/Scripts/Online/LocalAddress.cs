using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Billiards.Online
{
    /// <summary>The addresses under which other computers may reach this one.</summary>
    public static class LocalAddress
    {
        /// <summary>The ones with a way out first, because that is the home network. At most three.</summary>
        public static List<string> Find()
        {
            var withGateway = new List<string>();
            var others = new List<string>();
            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                bool isUsable = adapter.OperationalStatus == OperationalStatus.Up && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback;
                if (!isUsable) continue;

                IPInterfaceProperties properties = adapter.GetIPProperties();
                foreach (UnicastIPAddressInformation address in properties.UnicastAddresses)
                {
                    if (address.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(address.Address)) continue;
                    (properties.GatewayAddresses.Count > 0 ? withGateway : others).Add(address.Address.ToString());
                }
            }
            withGateway.AddRange(others);
            return withGateway.GetRange(0, System.Math.Min(3, withGateway.Count));
        }
    }
}
