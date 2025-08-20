using System.Net;
using SharpPcap;
using SharpPcap.LibPcap;

namespace MiniHping;

/// <summary>
/// Service for sending and receiving hping packets using SharpPcap.
/// </summary>
/// <param name="device"></param>
public class HpingService(LibPcapLiveDevice device)
{
    private readonly LibPcapLiveDevice device = device;
    private readonly Dictionary<int, DateTime> sentPackets = [];
    private readonly Lock lockObject = new();
    private PacketSender? packetSender;
    private PacketReceiver? packetReceiver;

    /// <summary>
    /// Starts TCP hping transmission to the specified target IP address with given options.
    /// </summary>
    /// <param name="targetIP"></param>
    /// <param name="opts"></param>
    /// <returns></returns>
    public async Task StartTcpHpingAsync(IPAddress targetIP, Options opts)
    {
        packetReceiver = new PacketReceiver(sentPackets, lockObject);
        packetSender = new PacketSender(device, sentPackets, lockObject);

        bool isRunning = true;
        int packetsSent = 0;

        try
        {
            // 패킷 캡처 설정
            device.OnPacketArrival += packetReceiver.OnTcpPacketArrival;
            device.Open(DeviceModes.Promiscuous, 1000);

            // 필터 설정 (응답 패킷만 캡처)
            device.Filter = $"tcp and host {targetIP} and port {opts.Port}";
            device.StartCapture();

            Console.WriteLine("Starting TCP packet transmission...");
            Console.WriteLine("Press Ctrl+C to stop\n");

            var startTime = DateTime.Now;

            // Ctrl+C 핸들러 설정
            Console.CancelKeyPress += (sender, e) => {
                e.Cancel = true;
                isRunning = false;
                Console.WriteLine("\n🛑 Stopping...");
            };

            while (isRunning && (opts.Count == -1 || packetsSent < opts.Count))
            {
                try
                {
                    packetSender.SendTcpPacket(targetIP, opts.Port, opts.Syn);
                    packetsSent++;

                    if (opts.Interval > 0)
                        await Task.Delay(opts.Interval);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Error sending TCP packet {packetsSent + 1}: {ex.Message}");
                }
            }

            // 마지막 응답을 위해 잠시 대기
            await Task.Delay(2000);

            device.StopCapture();
            device.Close();

            // 통계 출력
            var duration = DateTime.Now - startTime;
            PrintStatistics(targetIP, packetsSent, packetReceiver.PacketsReceived, duration);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ TCP capture error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Starts ICMP hping transmission to the specified target IP address with given options.
    /// </summary>
    /// <param name="targetIP"></param>
    /// <param name="opts"></param>
    /// <returns></returns>
    public async Task StartIcmpHpingAsync(IPAddress targetIP, Options opts)
    {
        packetReceiver = new PacketReceiver(sentPackets, lockObject);
        packetSender = new PacketSender(device, sentPackets, lockObject);

        bool isRunning = true;
        int packetsSent = 0;

        try
        {
            // 패킷 캡처 설정
            device.OnPacketArrival += packetReceiver.OnIcmpPacketArrival;
            device.Open(DeviceModes.Promiscuous, 1000);

            // 필터 설정 (ICMP 응답 패킷만 캡처)
            device.Filter = $"icmp and host {targetIP}";
            device.StartCapture();

            Console.WriteLine("🚀 Starting ICMP packet transmission...");
            Console.WriteLine("Press Ctrl+C to stop\n");

            var startTime = DateTime.Now;

            // Ctrl+C 핸들러 설정
            Console.CancelKeyPress += (sender, e) => {
                e.Cancel = true;
                isRunning = false;
                Console.WriteLine("\n🛑 Stopping...");
            };

            while (isRunning && (opts.Count == -1 || packetsSent < opts.Count))
            {
                try
                {
                    packetSender.SendIcmpPacket(targetIP);
                    packetsSent++;

                    if (opts.Interval > 0)
                        await Task.Delay(opts.Interval);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Error sending ICMP packet {packetsSent + 1}: {ex.Message}");
                }
            }

            // 마지막 응답을 위해 잠시 대기
            await Task.Delay(2000);

            device.StopCapture();
            device.Close();

            // 통계 출력
            var duration = DateTime.Now - startTime;
            PrintStatistics(targetIP, packetsSent, packetReceiver.PacketsReceived, duration);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ ICMP capture error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Prints the statistics of the hping transmission including packets sent, received, and loss rate.
    /// </summary>
    /// <param name="targetIP"></param>
    /// <param name="packetsSent"></param>
    /// <param name="packetsReceived"></param>
    /// <param name="duration"></param>
    private static void PrintStatistics(IPAddress targetIP, int packetsSent, int packetsReceived, TimeSpan duration)
    {
        Console.WriteLine();
        Console.WriteLine($"📊 --- {targetIP} hping statistics ---");
        Console.WriteLine($"📤 {packetsSent} packets transmitted");
        Console.WriteLine($"📥 {packetsReceived} packets received");

        if (packetsSent > 0)
        {
            var lossRate = ((double)(packetsSent - packetsReceived) / packetsSent) * 100;
            Console.WriteLine($"📉 {lossRate:F1}% packet loss");
        }

        Console.WriteLine($"⏱️  Total time: {duration.TotalSeconds:F1}s");
    }
}