using System.Reflection;
using System.Runtime.InteropServices;

namespace NetScan.Services;

/// <summary>
/// Installs the files that are compiled into the single-file NetScan executable.
/// A fresh Windows PC has no separate DLL or manufacturer CSV, so the first launch writes them
/// where the native scanner already expects to find them.
/// </summary>
internal static class BundledFilesInstaller
{
    #region Constants

    private const string OuiResourceName = "NetScan.Data.oui.csv";
    private const string NativeDllResourceName = "NetScan.Native.NetScanNative.dll";
    private const string NativeDllFileName = "NetScanNative.dll";

    #endregion

    #region Private Fields

    private static int nativeResolverRegistered;

    #endregion

    #region Public Methods

    /// <summary>
    /// Writes the bundled manufacturer CSV to C:\Temp\NetScan\oui.csv when that file is missing.
    /// An existing CSV is left alone so an operator can replace the vendor list without it being overwritten.
    /// </summary>
    public static void InstallOuiDatabase()
    {
        try
        {
            Directory.CreateDirectory(AppLogger.BaseFolder);
            string targetPath = Path.Combine(AppLogger.BaseFolder, "oui.csv");

            if (File.Exists(targetPath) && new FileInfo(targetPath).Length > 0)
            {
                AppLogger.LogInfo($"OUI database already present at {targetPath}.");
                return;
            }

            using Stream? resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(OuiResourceName);
            if (resource == null)
            {
                AppLogger.LogWarning("Bundled OUI database resource was not found.");
                return;
            }

            using (FileStream output = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                resource.CopyTo(output);
            }

            AppLogger.LogInfo($"Installed bundled OUI database to {targetPath}. Bytes={new FileInfo(targetPath).Length}");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to install the bundled OUI database.", ex);
        }
    }

    /// <summary>
    /// Points P/Invoke at NetScanNative.dll either beside the executable or extracted from this exe.
    /// Normal builds keep the DLL next to the app. The single-file publish embeds it and extracts it on launch.
    /// </summary>
    public static void RegisterNativeLibrary()
    {
        if (Interlocked.Exchange(ref nativeResolverRegistered, 1) == 1)
        {
            return;
        }

        NativeLibrary.SetDllImportResolver(typeof(NativeScannerInterop).Assembly, ResolveNativeLibrary);
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Loads NetScanNative.dll for DllImport. Returning zero lets the runtime continue its normal search.
    /// </summary>
    private static IntPtr ResolveNativeLibrary(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!libraryName.Equals(NativeDllFileName, StringComparison.OrdinalIgnoreCase))
        {
            return IntPtr.Zero;
        }

        try
        {
            string besideExe = Path.Combine(AppContext.BaseDirectory, NativeDllFileName);
            if (File.Exists(besideExe))
            {
                AppLogger.LogInfo($"Loading NetScanNative.dll from {besideExe}.");
                return NativeLibrary.Load(besideExe);
            }

            string extractedPath = Path.Combine(AppLogger.BaseFolder, NativeDllFileName);
            ExtractNativeDll(extractedPath);
            AppLogger.LogInfo($"Loading NetScanNative.dll from {extractedPath}.");
            return NativeLibrary.Load(extractedPath);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to load the bundled NetScanNative.dll.", ex);
            return IntPtr.Zero;
        }
    }

    /// <summary>
    /// Extracts the embedded scanner DLL. If another NetScan process already has the file open, the existing file is kept.
    /// </summary>
    private static void ExtractNativeDll(string targetPath)
    {
        Directory.CreateDirectory(AppLogger.BaseFolder);

        using Stream? resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(NativeDllResourceName);
        if (resource == null)
        {
            throw new FileNotFoundException("Bundled NetScanNative.dll resource was not found.");
        }

        try
        {
            using FileStream output = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            resource.CopyTo(output);
            AppLogger.LogInfo($"Extracted bundled NetScanNative.dll to {targetPath}. Bytes={output.Length}");
        }
        catch (IOException ex) when (File.Exists(targetPath))
        {
            AppLogger.LogWarning($"NetScanNative.dll is in use. The existing file will be loaded. {ex.Message}");
        }
    }

    #endregion
}
