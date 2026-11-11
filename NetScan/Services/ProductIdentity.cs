using System.Reflection;

namespace NetScan.Services;

/// <summary>
/// Company and version identity for NetScan, a Mastermind Corp product.
/// Values come from the assembly attributes written at compile time. BuildVersion.txt is the
/// source of those attributes, and each successful compile advances the patch number.
/// </summary>
public static class ProductIdentity
{
    public const string CompanyUrl = "https://mastermindcorp.com/";
    public const string FallbackCompany = "Mastermind Corp";
    public const string FallbackVersion = "2.1.03";

    public const string Summary =
        "NetScan is a network discovery and asset-audit product from Mastermind Corp. " +
        "It surveys an authorized network, identifies the devices that answer, and writes reports you can keep. " +
        "Mastermind Corp publishes the product. The company site has the current product information.";

    static ProductIdentity()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        Company = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? string.Empty;
        if (string.IsNullOrWhiteSpace(Company))
        {
            Company = FallbackCompany;
        }

        Version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty;
        if (string.IsNullOrWhiteSpace(Version))
        {
            Version = FallbackVersion;
        }
    }

    public static string Company { get; }

    public static string Version { get; }

    public static string WindowTitle => $"NetScan {Version} — {Company}";
}
