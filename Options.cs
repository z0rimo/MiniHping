using CommandLine;

namespace MiniHping;

/// <summary>
/// Command line parameter options class for MiniHping.
/// </summary>
public class Options
{
    /// <summary>
    /// Mode of operation: tcp or icmp.
    /// </summary>
    [Option('m', "mode", Default = "tcp", HelpText = "Protocol mode: tcp, icmp")]
    public string Mode { get; set; } = "tcp";

    /// <summary>
    /// Destination host or IP address.
    /// </summary>
    [Option("dst", Required = true, HelpText = "Target host or IP address")]
    public string Target { get; set; } = "";

    /// <summary>
    /// Network interface index to use for sending packets.
    /// </summary>
    [Option('i', "iface", HelpText = "Network interface index (0, 1, 2, ...)")]
    public int? InterfaceIndex { get; set; }

    /// <summary>
    /// Number of packets to send. -1 means unlimited.
    /// </summary>
    [Option('c', "count", Default = -1, HelpText = "Number of packets to send (-1 = unlimited)")]
    public int Count { get; set; }

    /// <summary>
    /// Interval in milliseconds between packets.
    /// </summary>
    [Option('S', "syn", HelpText = "Set TCP SYN flag (TCP mode only)")]
    public bool Syn { get; set; }

    /// <summary>
    /// Destination port for TCP packets. Default is 80.
    /// </summary>
    [Option('p', "port", Default = 80, HelpText = "Target port (TCP mode only)")]
    public int Port { get; set; }

    /// <summary>
    /// Interval in milliseconds between packets.
    /// </summary>
    [Option('t', "interval", Default = 1000, HelpText = "Interval between packets in milliseconds")]
    public int Interval { get; set; }

    /// <summary>
    /// Enable verbose output for debugging.
    /// </summary>
    [Option('v', "verbose", HelpText = "Verbose output")]
    public bool Verbose { get; set; }
}