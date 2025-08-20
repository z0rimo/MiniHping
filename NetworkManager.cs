using System.Net;
using SharpPcap.LibPcap;

namespace MiniHping;

/// <summary>
/// Network management utilities for MiniHping.
/// </summary>
public static class NetworkManager
{
    /// <summary>
    /// Checks if the system meets the requirements for running MiniHping.
    /// </summary>
    /// <returns></returns>
    public static bool CheckSystemRequirements()
    {
        try
        {
            var devices = LibPcapLiveDeviceList.Instance;

            if (devices.Count == 0)
            {
                Console.WriteLine("❌ No network devices found!");
                Console.WriteLine("💡 Possible solutions:");
                Console.WriteLine("   1. Run as Administrator");
                Console.WriteLine("   2. Check Windows network adapters");
                Console.WriteLine("   3. Install Npcap only if needed (usually not required on Windows 10/11)");
                return false;
            }

            Console.WriteLine($"✅ Found {devices.Count} network devices");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ System check failed: {ex.Message}");
            Console.WriteLine("💡 Common solutions:");
            Console.WriteLine("   1. Run as Administrator");
            Console.WriteLine("   2. Check network adapter drivers");
            Console.WriteLine("   3. Restart after any network changes");
            return false;
        }
    }

    /// <summary>
    /// Selects a network interface based on the provided index or defaults to the first available interface.
    /// </summary>
    /// <param name="interfaceIndex"></param>
    /// <returns></returns>
    public static LibPcapLiveDevice? SelectNetworkInterface(int? interfaceIndex)
    {
        try
        {
            var devices = LibPcapLiveDeviceList.Instance;

            if (interfaceIndex.HasValue)
            {
                if (interfaceIndex.Value >= 0 && interfaceIndex.Value < devices.Count)
                {
                    return devices[interfaceIndex.Value];
                }
                else
                {
                    Console.WriteLine("❌ Invalid interface index. Available interfaces:");
                    ListNetworkInterfaces();
                    return null;
                }
            }
            else
            {
                // 기본 인터페이스 선택 (첫 번째 이더넷 또는 Wi-Fi)
                var device = devices.FirstOrDefault(d =>
                    !d.Name.Contains("loopback", StringComparison.OrdinalIgnoreCase) &&
                    d.Addresses.Count > 0);

                device ??= devices.FirstOrDefault();
                return device;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Interface selection failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Lists all available network interfaces with their names, descriptions, and IP addresses.
    /// </summary>
    public static void ListNetworkInterfaces()
    {
        var devices = LibPcapLiveDeviceList.Instance;
        for (int i = 0; i < devices.Count; i++)
        {
            var dev = devices[i];
            Console.WriteLine($"  {i}: {dev.Name}");
            if (!string.IsNullOrEmpty(dev.Description))
                Console.WriteLine($"      {dev.Description}");

            var ipAddresses = dev.Addresses
                .Where(addr => addr.Addr?.ipAddress != null)
                .Select(addr => addr.Addr!.ipAddress!.ToString())
                .ToList();

            if (ipAddresses.Count != 0)
                Console.WriteLine($"      IPs: {string.Join(", ", ipAddresses)}");
            Console.WriteLine();
        }
    }

    /// <summary>
    /// Asynchronously resolves a hostname to an IPv4 address.
    /// </summary>
    /// <param name="hostname"></param>
    /// <returns></returns>
    public static async Task<IPAddress?> ResolveHostnameAsync(string hostname)
    {
        try
        {
            if (IPAddress.TryParse(hostname, out IPAddress? ip))
                return ip;

            var hostEntry = await Dns.GetHostEntryAsync(hostname);
            return hostEntry.AddressList
                .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ DNS resolution failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Gets the source IP address for the specified LibPcapLiveDevice.
    /// </summary>
    /// <param name="device"></param>
    /// <returns></returns>
    public static IPAddress? GetSourceIP(LibPcapLiveDevice device)
    {
        try
        {
            // 디바이스에서 IP 주소 가져오기
            var address = device.Addresses
                .FirstOrDefault(addr => addr.Addr?.type == Sockaddr.AddressTypes.AF_INET_AF_INET6)?
                .Addr?.ipAddress;

            if (address != null)
                return address;

            // 대체: 로컬 IP 주소 찾기
            using var socket = new System.Net.Sockets.Socket(
                System.Net.Sockets.AddressFamily.InterNetwork,
                System.Net.Sockets.SocketType.Dgram, 0);

            socket.Connect("8.8.8.8", 53);
            var endPoint = socket.LocalEndPoint as IPEndPoint;
            return endPoint?.Address;
        }
        catch
        {
            return IPAddress.Parse("127.0.0.1"); // 최후 대안
        }
    }
}