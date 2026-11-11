using System.Text;
using NetScan.Models;

namespace NetScan.Services;

/// <summary>
/// Appends one JSON object per discovered host as the scan runs.
/// The line is flushed immediately so a cancelled or interrupted scan still leaves a usable file.
/// </summary>
public sealed class ScanJsonlWriter : IDisposable
{
    private readonly StreamWriter writer;
    private readonly object gate = new();
    private bool disposed;

    private ScanJsonlWriter(string path, StreamWriter writer)
    {
        Path = path;
        this.writer = writer;
    }

    public string Path { get; }

    /// <summary>
    /// Creates a timestamped JSONL file in the report folder.
    /// </summary>
    public static ScanJsonlWriter Start(string outputFolder)
    {
        DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(outputFolder);
        if (!directoryResult.IsValid)
        {
            throw new InvalidOperationException(directoryResult.Message);
        }

        string fileName = $"NetScan_Stream_{DateTime.Now:yyyyMMdd_HHmmss}.jsonl";
        string path = System.IO.Path.Combine(directoryResult.FolderPath, fileName);
        var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        };

        AppLogger.LogInfo($"JSONL stream opened. Path={path}");
        return new ScanJsonlWriter(path, writer);
    }

    /// <summary>
    /// Writes one host as a single JSON line. Failures are logged and do not stop the scan.
    /// </summary>
    public void Write(DeviceScanResult result)
    {
        try
        {
            string line = BuildLine(result);
            lock (gate)
            {
                if (!disposed)
                {
                    writer.WriteLine(line);
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to append JSONL result for {result.IpAddress}.", ex);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            try
            {
                writer.Flush();
                writer.Dispose();
                AppLogger.LogInfo($"JSONL stream closed. Path={Path}");
            }
            catch (Exception ex)
            {
                AppLogger.LogError("Failed to close the JSONL stream.", ex);
            }
        }
    }

    private static string BuildLine(DeviceScanResult result)
    {
        var ports = new StringBuilder();
        ports.Append('{');
        bool firstPort = true;
        foreach (KeyValuePair<int, string> port in result.PortStates.OrderBy(item => item.Key))
        {
            if (!firstPort)
            {
                ports.Append(',');
            }

            firstPort = false;
            ports.Append(JsonString(port.Key.ToString()));
            ports.Append(':');
            ports.Append(JsonString(port.Value));
        }

        ports.Append('}');

        return "{" +
            "\"ip\":" + JsonString(result.IpAddress) +
            ",\"online\":" + JsonString(result.OnlineStatus) +
            ",\"icmp\":" + JsonString(result.IcmpStatus) +
            ",\"arp\":" + JsonString(result.ArpStatus) +
            ",\"mac\":" + JsonString(result.MacAddress) +
            ",\"manufacturer\":" + JsonString(result.Manufacturer) +
            ",\"resolvedName\":" + JsonString(result.ResolvedName) +
            ",\"nameSource\":" + JsonString(result.NameSource) +
            ",\"hostName\":" + JsonString(result.HostName) +
            ",\"deviceType\":" + JsonString(result.DeviceType) +
            ",\"model\":" + JsonString(result.Model) +
            ",\"ports\":" + ports +
            ",\"httpServer\":" + JsonString(result.HttpServerHeader) +
            ",\"sshBanner\":" + JsonString(result.SshBanner) +
            ",\"snmpSysName\":" + JsonString(result.SnmpSysName) +
            ",\"discoveryNotes\":" + JsonString(result.DiscoveryNotes) +
            ",\"scanId\":" + JsonString(result.ScanId) +
            "}";
    }

    private static string JsonString(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');
        foreach (char character in value)
        {
            switch (character)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if (character < 32)
                    {
                        builder.Append("\\u");
                        builder.Append(((int)character).ToString("x4"));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        builder.Append('"');
        return builder.ToString();
    }
}
