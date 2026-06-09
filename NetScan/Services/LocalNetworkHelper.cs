using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace NetScan.Services;

/// <summary>
/// Detects the active local IPv4 network used to seed NetScan defaults.
/// This keeps startup defaults tied to the administrator's current subnet instead of a hardcoded lab address.
/// </summary>
public static class LocalNetworkHelper
{
    #region Public Methods

    /// <summary>
    /// Finds the best active IPv4 adapter and returns local IP, subnet mask, CIDR, and computed network address.
    /// </summary>
    public static LocalNetworkInfoResult GetPrimaryLocalNetwork()
    {
        try
        {
            foreach (NetworkInterface adapter in GetCandidateAdapters())
            {
                IPInterfaceProperties properties = adapter.GetIPProperties();
                UnicastIPAddressInformation? addressInfo = properties.UnicastAddresses
                    .FirstOrDefault(IsUsableIpv4Address);

                if (addressInfo == null)
                {
                    continue;
                }

                int cidr = GetPrefixLength(addressInfo);
                if (cidr <= 0 || cidr > 32)
                {
                    continue;
                }

                IPAddress subnetMask = CreateSubnetMask(cidr);
                IPAddress networkAddress = CalculateNetworkAddress(addressInfo.Address, subnetMask);

                var localNetwork = new LocalNetworkInfo(
                    addressInfo.Address.ToString(),
                    networkAddress.ToString(),
                    cidr,
                    subnetMask.ToString(),
                    adapter.Name);

                AppLogger.LogInfo($"Detected local network. Adapter={adapter.Name}, LocalIP={localNetwork.LocalIpAddress}, Network={localNetwork.SubnetAddress}/{localNetwork.Cidr}");
                return LocalNetworkInfoResult.Pass(localNetwork);
            }

            AppLogger.LogWarning("No active local IPv4 network adapter was detected. Falling back to designer defaults.");
            return LocalNetworkInfoResult.Fail("No active local IPv4 network adapter was detected.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to detect local network defaults.", ex);
            return LocalNetworkInfoResult.Fail("Unable to detect local network defaults.");
        }
    }

    /// <summary>
    /// Converts a CIDR prefix length to dotted-decimal subnet mask text.
    /// </summary>
    public static string CidrToSubnetMaskText(int cidr)
    {
        try
        {
            return CreateSubnetMask(cidr).ToString();
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to convert CIDR to subnet mask. CIDR={cidr}", ex);
            return "255.255.255.0";
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Orders adapters so interfaces with gateways are preferred over secondary or isolated adapters.
    /// </summary>
    private static IEnumerable<NetworkInterface> GetCandidateAdapters()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter =>
                adapter.OperationalStatus == OperationalStatus.Up &&
                adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                adapter.NetworkInterfaceType != NetworkInterfaceType.Tunnel &&
                adapter.Supports(NetworkInterfaceComponent.IPv4))
            .OrderByDescending(adapter => adapter.GetIPProperties().GatewayAddresses.Any(gateway => gateway.Address.AddressFamily == AddressFamily.InterNetwork));
    }

    /// <summary>
    /// Filters out loopback, APIPA, and non-IPv4 addresses because they are not useful scan defaults.
    /// </summary>
    private static bool IsUsableIpv4Address(UnicastIPAddressInformation addressInfo)
    {
        if (addressInfo.Address.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        byte[] bytes = addressInfo.Address.GetAddressBytes();
        return !IPAddress.IsLoopback(addressInfo.Address) && !(bytes[0] == 169 && bytes[1] == 254);
    }

    /// <summary>
    /// Reads the prefix length from .NET first and falls back to the IPv4 mask when needed.
    /// </summary>
    private static int GetPrefixLength(UnicastIPAddressInformation addressInfo)
    {
        if (addressInfo.PrefixLength > 0)
        {
            return addressInfo.PrefixLength;
        }

        return addressInfo.IPv4Mask == null ? 0 : ConvertMaskToPrefixLength(addressInfo.IPv4Mask);
    }

    /// <summary>
    /// Creates an IPv4 subnet mask from a CIDR prefix length.
    /// </summary>
    private static IPAddress CreateSubnetMask(int cidr)
    {
        if (cidr < 0 || cidr > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(cidr), "CIDR must be between 0 and 32.");
        }

        uint mask = cidr == 0 ? 0 : uint.MaxValue << (32 - cidr);
        byte[] bytes =
        {
            (byte)(mask >> 24),
            (byte)(mask >> 16),
            (byte)(mask >> 8),
            (byte)mask
        };

        return new IPAddress(bytes);
    }

    /// <summary>
    /// Calculates the network address by applying the subnet mask to the local IPv4 address.
    /// </summary>
    private static IPAddress CalculateNetworkAddress(IPAddress ipAddress, IPAddress subnetMask)
    {
        byte[] ipBytes = ipAddress.GetAddressBytes();
        byte[] maskBytes = subnetMask.GetAddressBytes();
        byte[] networkBytes = new byte[ipBytes.Length];

        for (int index = 0; index < ipBytes.Length; index++)
        {
            networkBytes[index] = (byte)(ipBytes[index] & maskBytes[index]);
        }

        return new IPAddress(networkBytes);
    }

    /// <summary>
    /// Converts a dotted-decimal IPv4 mask into a CIDR prefix length.
    /// </summary>
    private static int ConvertMaskToPrefixLength(IPAddress subnetMask)
    {
        int prefixLength = 0;

        foreach (byte maskByte in subnetMask.GetAddressBytes())
        {
            for (int bit = 7; bit >= 0; bit--)
            {
                if ((maskByte & (1 << bit)) == 0)
                {
                    return prefixLength;
                }

                prefixLength++;
            }
        }

        return prefixLength;
    }

    #endregion
}

/// <summary>
/// Represents the local network values used to set startup defaults.
/// </summary>
public sealed record LocalNetworkInfo(
    string LocalIpAddress,
    string SubnetAddress,
    int Cidr,
    string SubnetMask,
    string AdapterName);

/// <summary>
/// Provides a clean result object so MainForm can fall back safely when adapter detection fails.
/// </summary>
public sealed class LocalNetworkInfoResult
{
    #region Constructors

    private LocalNetworkInfoResult(bool isValid, LocalNetworkInfo? localNetwork, string message)
    {
        IsValid = isValid;
        LocalNetwork = localNetwork;
        Message = message;
    }

    #endregion

    #region Public Properties

    public bool IsValid { get; }

    public LocalNetworkInfo? LocalNetwork { get; }

    public string Message { get; }

    #endregion

    #region Factory Methods

    /// <summary>
    /// Creates a successful local network detection result.
    /// </summary>
    public static LocalNetworkInfoResult Pass(LocalNetworkInfo localNetwork)
    {
        return new LocalNetworkInfoResult(true, localNetwork, "Local network detected.");
    }

    /// <summary>
    /// Creates a failed local network detection result with a safe message for UI progress output.
    /// </summary>
    public static LocalNetworkInfoResult Fail(string message)
    {
        return new LocalNetworkInfoResult(false, null, message);
    }

    #endregion
}
