using System.Security.Principal;

namespace NetScan.Services;

/// <summary>
/// Detects whether NetScan is running with administrator privileges.
/// Phase one only reports elevation state because the application should warn the operator without
/// forcing a relaunch or changing process elevation behavior.
/// </summary>
public static class AdminPrivilegeHelper
{
    #region Public Methods

    /// <summary>
    /// Returns true when the current Windows identity is in the local Administrators role.
    /// </summary>
    public static bool IsRunningAsAdministrator()
    {
        try
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            bool isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);

            AppLogger.LogInfo($"Administrator privilege check completed. IsAdmin={isAdmin}");
            return isAdmin;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to check administrator privileges.", ex);
            return false;
        }
    }

    #endregion
}
