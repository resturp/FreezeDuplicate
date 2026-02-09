using System.Runtime.InteropServices;

namespace FreezeDuplicate.WinForms;

internal static class LockController
{
    public static void LockWorkStationSafe()
    {
        try
        {
            _ = LockWorkStation();
        }
        catch
        {
            // Best-effort.
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();
}

