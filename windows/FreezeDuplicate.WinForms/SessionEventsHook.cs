using System;
using Microsoft.Win32;

namespace FreezeDuplicate.WinForms;

internal static class SessionEventsHook
{
    public static event EventHandler? Unlocked;

    static SessionEventsHook()
    {
        SystemEvents.SessionSwitch += (_, e) =>
        {
            if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                Unlocked?.Invoke(null, EventArgs.Empty);
            }
        };
    }
}

