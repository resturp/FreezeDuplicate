using System;
using Microsoft.Win32;

namespace FreezeDuplicate.WinForms;

internal static class SystemEventsHook
{
    public static event EventHandler? ScreensChanged;

    static SystemEventsHook()
    {
        SystemEvents.DisplaySettingsChanged += (_, _) => ScreensChanged?.Invoke(null, EventArgs.Empty);
    }
}

