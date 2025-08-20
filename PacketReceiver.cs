using PacketDotNet;
using SharpPcap;

namespace MiniHping;

/// <summary>
/// Handles incoming packets and processes TCP and ICMP responses.
/// </summary>
/// <param name="sentPackets"></param>
/// <param name="lockObject"></param>
public class PacketReceiver(Dictionary<int, DateTime> sentPackets, Lock lockObject)
{
    private readonly Dictionary<int, DateTime> sentPackets = sentPackets;
    private readonly Lock lockObject = lockObject;
    public int PacketsReceived { get; private set; } = 0;

    /// <summary>
    /// Handles incoming TCP packets, specifically SYN-ACK and RST responses.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    public void OnTcpPacketArrival(object sender, PacketCapture e)
    {
        ArgumentNullException.ThrowIfNull(sender);

        try
        {
            var packet = Packet.ParsePacket(e.GetPacket().LinkLayerType, e.GetPacket().Data);
            var tcpPacket = packet.Extract<TcpPacket>();
            var ipPacket = packet.Extract<IPv4Packet>();

            if (tcpPacket != null && ipPacket != null)
            {
                // 응답 패킷 처리
                bool isSynAck = tcpPacket.Synchronize && tcpPacket.Acknowledgment;
                bool isRst = tcpPacket.Reset;

                if (isSynAck || isRst)
                {
                    lock (lockObject)
                    {
                        var seq = FindMatchingSequence(tcpPacket.AcknowledgmentNumber);
                        if (seq > 0 && sentPackets.TryGetValue(seq, out DateTime sentTime))
                        {
                            var responseTime = DateTime.Now - sentTime;
                            var flagsStr = BuildFlagsString(tcpPacket);

                            Console.WriteLine($"📥 RECV {ipPacket.SourceAddress}:{tcpPacket.SourcePort}: " +
                                            $"flags={flagsStr} seq={seq} time={responseTime.TotalMilliseconds:F1}ms");

                            sentPackets[seq] = DateTime.MinValue; // 응답받음 표시
                            PacketsReceived++;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ TCP packet parsing warning: {ex.Message}");
        }
    }

    /// <summary>
    /// Handles incoming ICMP packets, specifically Echo Replies and Destination Unreachable messages.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    public void OnIcmpPacketArrival(object sender, PacketCapture e)
    {
        ArgumentNullException.ThrowIfNull(sender);

        try
        {
            var packet = Packet.ParsePacket(e.GetPacket().LinkLayerType, e.GetPacket().Data);
            var icmpPacket = packet.Extract<IcmpV4Packet>();
            var ipPacket = packet.Extract<IPv4Packet>();

            if (icmpPacket != null && ipPacket != null)
            {
                // ICMP Echo Reply 처리
                if (icmpPacket.TypeCode == IcmpV4TypeCode.EchoReply)
                {
                    lock (lockObject)
                    {
                        var seq = icmpPacket.Sequence;
                        if (sentPackets.TryGetValue(seq, out DateTime sentTime))
                        {
                            var responseTime = DateTime.Now - sentTime;

                            Console.WriteLine($"📥 ICMP reply from {ipPacket.SourceAddress}: " +
                                            $"id={icmpPacket.Id} seq={seq} time={responseTime.TotalMilliseconds:F1}ms ttl={ipPacket.TimeToLive}");

                            sentPackets[seq] = DateTime.MinValue; // 응답받음 표시
                            PacketsReceived++;
                        }
                    }
                }
                else if (icmpPacket.TypeCode == IcmpV4TypeCode.UnreachableDestinationHostUnknown)
                {
                    Console.WriteLine($"📥 ICMP Destination Unreachable from {ipPacket.SourceAddress}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠️ ICMP packet parsing warning: {ex.Message}");
        }
    }

    private static int FindMatchingSequence(uint ackNumber)
    {
        // ACK 번호에서 원래 시퀀스 번호 찾기
        return (int)(ackNumber - 1);
    }

    private static string BuildFlagsString(TcpPacket tcp)
    {
        var s = "";
        if (tcp.Synchronize) s += "S";
        if (tcp.Acknowledgment) s += "A";
        if (tcp.Reset) s += "R";
        if (tcp.Finished) s += "F";
        if (tcp.Push) s += "P";
        if (tcp.Urgent) s += "U";
        return s;
    }
}