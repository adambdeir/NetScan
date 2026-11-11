using System.Net;

namespace NetScan.Services;

/// <summary>
/// Validates subnet inputs entered by the operator.
/// Keeping this parsing outside MainForm makes it easier to reuse the same validation before the
/// future native scanner bridge receives subnet and CIDR values.
/// </summary>
public static class SubnetValidationHelper
{
    #region Constants

    /// <summary>
    /// Maximum number of addresses a single scan may target. Mirrors the native IpRangeHelper cap so
    /// the operator gets a friendly message before the request ever reaches the native scanner.
    /// </summary>
    public const long MaxHostAddresses = 1048576;

    #endregion

    #region Public Methods

    /// <summary>
    /// Validates an IPv4 subnet address and CIDR combo box value, returning clean messages for the UI.
    /// </summary>
    public static SubnetValidationResult Validate(string subnetAddress, string cidrText)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(subnetAddress))
            {
                return SubnetValidationResult.Fail("Subnet / Network Address is required.");
            }

            if (!IPAddress.TryParse(subnetAddress.Trim(), out IPAddress? ipAddress) ||
                ipAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return SubnetValidationResult.Fail("Enter a valid IPv4 subnet address, for example 192.168.0.0.");
            }

            if (!TryParseCidr(cidrText, out int cidr))
            {
                return SubnetValidationResult.Fail("Select a valid CIDR subnet mask.");
            }

            if (cidr < 12 || cidr > 32)
            {
                return SubnetValidationResult.Fail("CIDR prefix must be between /12 and /32.");
            }

            if (cidr <= 30)
            {
                long usableHosts = (1L << (32 - cidr)) - 2;
                if (usableHosts > MaxHostAddresses)
                {
                    return SubnetValidationResult.Fail($"That CIDR would scan {usableHosts:N0} hosts. The scanner allows up to {MaxHostAddresses:N0} addresses per scan.");
                }
            }

            return SubnetValidationResult.Pass(ipAddress.ToString(), cidr);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to validate subnet input.", ex);
            return SubnetValidationResult.Fail("Unable to validate the subnet input.");
        }
    }

    /// <summary>
    /// Validates an inclusive start/end IPv4 range entered by the operator. Used for arbitrary ranges
    /// that are not a single CIDR block, such as 172.16.1.0-172.16.11.255.
    /// </summary>
    public static RangeValidationResult ValidateRange(string startAddress, string endAddress)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(startAddress) || string.IsNullOrWhiteSpace(endAddress))
            {
                return RangeValidationResult.Fail("Both a start and end IPv4 address are required for a range scan.");
            }

            if (!TryParseIpv4(startAddress, out IPAddress? startIp) || startIp == null)
            {
                return RangeValidationResult.Fail("Enter a valid start IPv4 address, for example 172.16.1.0.");
            }

            if (!TryParseIpv4(endAddress, out IPAddress? endIp) || endIp == null)
            {
                return RangeValidationResult.Fail("Enter a valid end IPv4 address, for example 172.16.11.255.");
            }

            uint start = ToHostOrder(startIp);
            uint end = ToHostOrder(endIp);

            if (start > end)
            {
                return RangeValidationResult.Fail("The start IP address must be less than or equal to the end IP address.");
            }

            long count = (long)end - start + 1;
            if (count > MaxHostAddresses)
            {
                return RangeValidationResult.Fail($"That range covers {count:N0} addresses. The scanner allows up to {MaxHostAddresses:N0} addresses per scan.");
            }

            return RangeValidationResult.Pass(startIp.ToString(), endIp.ToString(), count);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to validate IP range input.", ex);
            return RangeValidationResult.Fail("Unable to validate the IP range input.");
        }
    }

    /// <summary>
    /// Parses an IPv4 address string, rejecting IPv6 and malformed values.
    /// </summary>
    private static bool TryParseIpv4(string address, out IPAddress? ipAddress)
    {
        ipAddress = null;
        if (!IPAddress.TryParse(address.Trim(), out IPAddress? parsed) ||
            parsed.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return false;
        }

        ipAddress = parsed;
        return true;
    }

    /// <summary>
    /// Converts an IPv4 address into a host-order unsigned integer for range comparisons.
    /// </summary>
    private static uint ToHostOrder(IPAddress ipAddress)
    {
        byte[] bytes = ipAddress.GetAddressBytes();
        return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
    }

    /// <summary>
    /// Parses a CIDR value from combo box text such as "/24 - 255.255.255.0".
    /// </summary>
    public static bool TryParseCidr(string cidrText, out int cidr)
    {
        cidr = 0;

        try
        {
            if (string.IsNullOrWhiteSpace(cidrText))
            {
                return false;
            }

            string trimmed = cidrText.Trim();
            if (!trimmed.StartsWith("/", StringComparison.Ordinal))
            {
                return false;
            }

            int separatorIndex = trimmed.IndexOf(' ');
            string cidrPart = separatorIndex > 0 ? trimmed[1..separatorIndex] : trimmed[1..];
            return int.TryParse(cidrPart, out cidr);
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to parse CIDR text: {cidrText}", ex);
            return false;
        }
    }

    #endregion
}

/// <summary>
/// Carries subnet validation output without requiring UI code to catch parsing exceptions.
/// </summary>
public sealed class SubnetValidationResult
{
    #region Constructors

    private SubnetValidationResult(bool isValid, string subnetAddress, int cidr, string message)
    {
        IsValid = isValid;
        SubnetAddress = subnetAddress;
        Cidr = cidr;
        Message = message;
    }

    #endregion

    #region Public Properties

    public bool IsValid { get; }

    public string SubnetAddress { get; }

    public int Cidr { get; }

    public string Message { get; }

    #endregion

    #region Factory Methods

    /// <summary>
    /// Creates a successful subnet validation result.
    /// </summary>
    public static SubnetValidationResult Pass(string subnetAddress, int cidr)
    {
        return new SubnetValidationResult(true, subnetAddress, cidr, "Subnet input is valid.");
    }

    /// <summary>
    /// Creates a failed subnet validation result with a user-friendly message.
    /// </summary>
    public static SubnetValidationResult Fail(string message)
    {
        return new SubnetValidationResult(false, string.Empty, 0, message);
    }

    #endregion
}

/// <summary>
/// Carries IPv4 range validation output (start/end addresses and the resolved host count).
/// </summary>
public sealed class RangeValidationResult
{
    #region Constructors

    private RangeValidationResult(bool isValid, string startAddress, string endAddress, long hostCount, string message)
    {
        IsValid = isValid;
        StartAddress = startAddress;
        EndAddress = endAddress;
        HostCount = hostCount;
        Message = message;
    }

    #endregion

    #region Public Properties

    public bool IsValid { get; }

    public string StartAddress { get; }

    public string EndAddress { get; }

    public long HostCount { get; }

    public string Message { get; }

    #endregion

    #region Factory Methods

    /// <summary>
    /// Creates a successful range validation result.
    /// </summary>
    public static RangeValidationResult Pass(string startAddress, string endAddress, long hostCount)
    {
        return new RangeValidationResult(true, startAddress, endAddress, hostCount, "IP range input is valid.");
    }

    /// <summary>
    /// Creates a failed range validation result with a user-friendly message.
    /// </summary>
    public static RangeValidationResult Fail(string message)
    {
        return new RangeValidationResult(false, string.Empty, string.Empty, 0, message);
    }

    #endregion
}
