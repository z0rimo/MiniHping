using System.Net;
using PacketDotNet;
using PacketDotNet.Utils;
using SharpPcap.LibPcap;

namespace MiniHping;

/// <summary>
/// Handles sending TCP and ICMP packets using SharpPcap.
/// </summary>
/// <param name="device"></param>
/// <param name="sentPackets"></param>
/// <param name="lockObject"></param>
public class PacketSender(LibPcapLiveDevice device, Dictionary<int, DateTime> sentPackets, Lock lockObject)
{
    private readonly LibPcapLiveDevice device = device;
    private readonly Dictionary<int, DateTime> sentPackets = sentPackets;
    private readonly Lock lockObject = lockObject;
    private int sequenceNumber = 1;

    /// <summary>
    /// Sends a TCP packet to the specified target IP address and port.
    /// </summary>
    /// <param name="targetIP"></param>
    /// <param name="targetPort"></param>
    /// <param name="synFlag"></param>
    public void SendTcpPacket(IPAddress targetIP, int targetPort, bool synFlag)
    {
        try
        {
            // 소스 IP 가져오기
            var sourceIP = NetworkManager.GetSourceIP(device);
            if (sourceIP == null)
            {
                Console.WriteLine("❌ Cannot determine source IP address");
                return;
            }

            // 랜덤 소스 포트
            var random = new Random();
            int sourcePort = random.Next(10000, 65535);

            // TCP 패킷 생성 - 최신 PacketDotNet API 사용
            var tcpPacket = new TcpPacket((ushort)sourcePort, (ushort)targetPort)
            {
                SequenceNumber = (uint)sequenceNumber,
                AcknowledgmentNumber = 0,
                WindowSize = 8192
            };

            // TCP 플래그 설정
            if (synFlag)
            {
                tcpPacket.Synchronize = true;
            }

            // IP 패킷 생성
            var ipPacket = new IPv4Packet(sourceIP, targetIP)
            {
                Protocol = ProtocolType.Tcp,
                TimeToLive = 64,
                Id = (ushort)sequenceNumber,
                PayloadPacket = tcpPacket
            };

            // 체크섬 계산
            tcpPacket.UpdateTcpChecksum();
            ipPacket.UpdateIPChecksum();

            // 전송 시간 기록
            lock (lockObject)
            {
                sentPackets[sequenceNumber] = DateTime.Now;
            }

            // 패킷 전송
            device.SendPacket(ipPacket.Bytes);

            var flags = synFlag ? "S" : "";
            Console.WriteLine($"📤 HPING {targetIP}:{targetPort}: flags={flags} seq={sequenceNumber} ttl=64");

            sequenceNumber++;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Send error: {ex.Message}");
        }
    }

    /// <summary>
    /// Sends an ICMP Echo Request packet to the specified target IP address.
    /// </summary>
    /// <param name="targetIP"></param>
    public void SendIcmpPacket(IPAddress targetIP)
    {
        try
        {
            // 소스 IP 가져오기
            var sourceIP = NetworkManager.GetSourceIP(device);
            if (sourceIP == null)
            {
                Console.WriteLine("❌ Cannot determine source IP address");
                return;
            }

            // ICMP Echo Request 패킷 생성
            var icmpPacket = new IcmpV4Packet(new ByteArraySegment(new byte[8]))
            {
                TypeCode = IcmpV4TypeCode.EchoRequest,
                Id = (ushort)sequenceNumber,
                Sequence = (ushort)sequenceNumber
            };

            // IP 패킷 생성
            var ipPacket = new IPv4Packet(sourceIP, targetIP)
            {
                Protocol = ProtocolType.Icmp,
                TimeToLive = 64,
                Id = (ushort)sequenceNumber,
                PayloadPacket = icmpPacket
            };

            // 체크섬 계산
            icmpPacket.UpdateIcmpChecksum();
            ipPacket.UpdateIPChecksum();

            // 전송 시간 기록
            lock (lockObject)
            {
                sentPackets[sequenceNumber] = DateTime.Now;
            }

            // 패킷 전송
            device.SendPacket(ipPacket.Bytes);

            Console.WriteLine($"📤 ICMP {targetIP}: id={sequenceNumber} seq={sequenceNumber} ttl=64");

            sequenceNumber++;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ ICMP send error: {ex.Message}");
        }
    }
}