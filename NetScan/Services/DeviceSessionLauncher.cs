using System.Diagnostics;

namespace NetScan.Services;

/// <summary>
/// One open port the operator can act on from an expanded result row.
/// The grid stores this object on the detail row. Clicking the row starts the matching program.
/// </summary>
public sealed class OpenPortAction
{
    public string IpAddress { get; init; } = string.Empty;

    public int Port { get; init; }

    public string ServiceName { get; init; } = string.Empty;

    public string ActionLabel { get; init; } = string.Empty;

    /// <summary>
    /// browser, ssh, telnet, ftp, or none.
    /// </summary>
    public string Kind { get; init; } = "none";

    public string DisplayText => $"        {Port,-5} {ServiceName,-16} {ActionLabel}";
}

/// <summary>
/// Opens a browser, PuTTY, or an FTP client for an address and port the operator already scanned.
/// Credentials are never supplied. The operator types them in the program that opens.
/// </summary>
public static class DeviceSessionLauncher
{
    private static readonly HashSet<int> HttpPorts = new() { 80, 8000, 8008, 8080, 8081, 8088, 8880, 8888 };

    private static readonly HashSet<int> HttpsPorts = new() { 443, 4443, 8443, 9443, 10443 };

    private static readonly Dictionary<int, string> ServiceNames = new()
    {
        [21] = "FTP",
        [22] = "SSH",
        [23] = "Telnet",
        [25] = "SMTP",
        [53] = "DNS",
        [80] = "HTTP",
        [135] = "RPC",
        [139] = "NetBIOS",
        [443] = "HTTPS",
        [445] = "SMB",
        [554] = "RTSP",
        [3389] = "RDP",
        [8080] = "HTTP",
        [8443] = "HTTPS"
    };

    /// <summary>
    /// Builds the expandable port rows for one device, limited to ports recorded as open.
    /// </summary>
    public static List<OpenPortAction> BuildOpenPortActions(string ipAddress, IEnumerable<KeyValuePair<int, string>> portStates)
    {
        var actions = new List<OpenPortAction>();
        foreach (KeyValuePair<int, string> portState in portStates.OrderBy(item => item.Key))
        {
            if (!string.Equals(portState.Value, "Open", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string serviceName = ServiceNames.TryGetValue(portState.Key, out string? known) ? known : "TCP";
            string kind = Classify(portState.Key);
            string label = kind switch
            {
                "browser" => "Open in browser",
                "ssh" => "Open PuTTY session",
                "telnet" => "Open PuTTY session",
                "ftp" => "Open FTP session",
                _ => "Listed only"
            };

            actions.Add(new OpenPortAction
            {
                IpAddress = ipAddress,
                Port = portState.Key,
                ServiceName = serviceName,
                Kind = kind,
                ActionLabel = label
            });
        }

        return actions;
    }

    /// <summary>
    /// Starts the program for one open-port row. Returns a short status message for the scan log.
    /// </summary>
    public static string Launch(OpenPortAction action)
    {
        try
        {
            AppLogger.LogInfo($"Open-port action. Address={action.IpAddress}, Port={action.Port}, Kind={action.Kind}");
            return action.Kind switch
            {
                "browser" => LaunchBrowser(action),
                "ssh" => LaunchPutty(action, "-ssh"),
                "telnet" => LaunchPutty(action, "-telnet"),
                "ftp" => LaunchFtp(action),
                _ => $"{action.ServiceName} on port {action.Port} is open. This screen lists it and does not start a session for that service."
            };
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to open a session for {action.IpAddress}:{action.Port}.", ex);
            return "The session program could not be started. Details were written to the log.";
        }
    }

    /// <summary>
    /// Classifies a port into the session kind the grid can launch.
    /// </summary>
    private static string Classify(int port)
    {
        if (port == 22)
        {
            return "ssh";
        }

        if (port == 23)
        {
            return "telnet";
        }

        if (port == 21)
        {
            return "ftp";
        }

        if (HttpPorts.Contains(port) || HttpsPorts.Contains(port))
        {
            return "browser";
        }

        return "none";
    }

    /// <summary>
    /// Opens the default browser at the device address. HTTPS ports use https.
    /// </summary>
    private static string LaunchBrowser(OpenPortAction action)
    {
        bool secure = HttpsPorts.Contains(action.Port);
        string scheme = secure ? "https" : "http";
        bool defaultPort = (secure && action.Port == 443) || (!secure && action.Port == 80);
        string url = defaultPort
            ? $"{scheme}://{action.IpAddress}/"
            : $"{scheme}://{action.IpAddress}:{action.Port}/";

        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });

        return $"Opened {url} in the browser. If the page asks for a login, type it there. NetScan does not see or store it.";
    }

    /// <summary>
    /// Starts PuTTY against the address and port. PuTTY prompts for the username and password.
    /// </summary>
    private static string LaunchPutty(OpenPortAction action, string protocolFlag)
    {
        string? puttyPath = FindExecutable(
            "putty.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PuTTY", "putty.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "PuTTY", "putty.exe"));

        if (puttyPath == null)
        {
            return "PuTTY was not found. Install PuTTY, then click this port again. You will type the username and password in the PuTTY window. NetScan does not store them.";
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = puttyPath,
            Arguments = $"{protocolFlag} {action.IpAddress} -P {action.Port}",
            UseShellExecute = true
        });

        return $"Started PuTTY for {action.IpAddress} port {action.Port}. Type the username and password in the PuTTY window.";
    }

    /// <summary>
    /// Starts WinSCP when it is installed, otherwise the Windows FTP client.
    /// Neither program is given a username or a password.
    /// </summary>
    private static string LaunchFtp(OpenPortAction action)
    {
        string? winScpPath = FindExecutable(
            "WinSCP.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WinSCP", "WinSCP.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "WinSCP", "WinSCP.exe"));

        if (winScpPath != null)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = winScpPath,
                Arguments = $"ftp://{action.IpAddress}:{action.Port}/",
                UseShellExecute = true
            });

            return $"Started WinSCP for ftp://{action.IpAddress}:{action.Port}/. Type the username and password in WinSCP.";
        }

        string ftpPath = Path.Combine(Environment.SystemDirectory, "ftp.exe");
        Process.Start(new ProcessStartInfo
        {
            FileName = ftpPath,
            Arguments = action.IpAddress,
            UseShellExecute = true
        });

        return $"Started the Windows FTP client for {action.IpAddress}. Type the username and password at the prompts. PuTTY does not speak FTP, so it is not used for this port.";
    }

    /// <summary>
    /// Looks for a program in the usual install folders and then on PATH.
    /// </summary>
    private static string? FindExecutable(string fileName, params string[] knownPaths)
    {
        foreach (string path in knownPaths)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                return path;
            }
        }

        string? pathVariable = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathVariable))
        {
            return null;
        }

        foreach (string folder in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                string candidate = Path.Combine(folder.Trim(), fileName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"Could not check PATH entry for {fileName}.", ex);
            }
        }

        return null;
    }
}
