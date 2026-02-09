using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FreezeDuplicate.WinForms;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon trayIcon;
    private readonly ToolStripMenuItem startStopItem;
    private readonly ToolStripMenuItem freezeItem;
    private readonly ToolStripMenuItem captureScreenItem;
    private readonly ToolStripMenuItem targetScreenItem;

    private readonly ProjectorForm projectorForm;
    private readonly ScreenCaptureController captureController;
    private readonly GlobalHotKeyWindow hotKeyWindow;
    private readonly LockScreenController lockScreenController;
    private readonly DesktopWallpaperController desktopWallpaperController;

    private int? sourceScreenIndex;
    private int? targetScreenIndex;

    private bool IsProjecting => projectorForm.Visible;

    public TrayApplicationContext()
    {
        projectorForm = new ProjectorForm();
        captureController = new ScreenCaptureController();
        hotKeyWindow = new GlobalHotKeyWindow();
        lockScreenController = new LockScreenController();
        desktopWallpaperController = new DesktopWallpaperController();

        captureController.OnFrame = image => projectorForm.SetImage(image);

        startStopItem = new ToolStripMenuItem("Start Projectie", null, (_, _) => ToggleProjection());
        freezeItem = new ToolStripMenuItem("Freeze", null, (_, _) => ToggleFreeze()) { Enabled = false };
        captureScreenItem = new ToolStripMenuItem("Capture Van");
        targetScreenItem = new ToolStripMenuItem("Projecteer Naar");

        var menu = new ContextMenuStrip();
        menu.Items.Add(startStopItem);
        menu.Items.Add(freezeItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(captureScreenItem);
        menu.Items.Add(targetScreenItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Quit", null, (_, _) => ExitThread()));

        trayIcon = new NotifyIcon
        {
            Text = "FreezeDuplicate",
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = menu
        };

        trayIcon.DoubleClick += (_, _) => ToggleProjection();

        SystemEventsHook.ScreensChanged += (_, _) =>
        {
            EnsureDefaultTarget();
            EnsureDefaultSource();
            RebuildCaptureScreenMenu();
            RebuildTargetScreenMenu();
            if (IsProjecting)
            {
                projectorForm.MoveToScreen(GetTargetScreen());
            }
        };

        SessionEventsHook.Unlocked += (_, _) => _ = RestoreAfterUnlockAsync();

        EnsureDefaultTarget();
        EnsureDefaultSource();
        RebuildCaptureScreenMenu();
        RebuildTargetScreenMenu();
        RegisterHotKeys();
        UpdateMenuState();
    }

    protected override void ExitThreadCore()
    {
        TryRestoreOnExit();
        hotKeyWindow.Dispose();
        captureController.Dispose();
        projectorForm.Close();

        trayIcon.Visible = false;
        trayIcon.Dispose();

        base.ExitThreadCore();
    }

    private async Task RestoreAfterUnlockAsync()
    {
        desktopWallpaperController.RestoreAll();
        await lockScreenController.RestoreAsync();
    }

    private void TryRestoreOnExit()
    {
        try
        {
            desktopWallpaperController.RestoreAll();
            var restoreTask = lockScreenController.RestoreAsync();
            _ = restoreTask.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
            // Best-effort.
        }
    }

    private void RegisterHotKeys()
    {
        hotKeyWindow.Register(GlobalHotKey.IdStartStop, Keys.S, GlobalHotKeyModifiers.Control | GlobalHotKeyModifiers.Shift, ToggleProjection);
        hotKeyWindow.Register(GlobalHotKey.IdFreeze, Keys.F, GlobalHotKeyModifiers.Control | GlobalHotKeyModifiers.Shift, ToggleFreeze);
    }

    private void EnsureDefaultTarget()
    {
        var screens = Screen.AllScreens;
        if (screens.Length == 0)
        {
            targetScreenIndex = null;
            return;
        }

        if (targetScreenIndex is int i && i >= 0 && i < screens.Length)
        {
            return;
        }

        var external = screens.Select((s, idx) => (s, idx)).FirstOrDefault(x => !x.s.Primary);
        targetScreenIndex = external.s is null ? 0 : external.idx;
    }

    private void EnsureDefaultSource()
    {
        var screens = Screen.AllScreens;
        if (screens.Length == 0)
        {
            sourceScreenIndex = null;
            return;
        }

        if (sourceScreenIndex is int i && i >= 0 && i < screens.Length)
        {
            return;
        }

        var primary = screens.Select((s, idx) => (s, idx)).FirstOrDefault(x => x.s.Primary);
        sourceScreenIndex = primary.s is null ? 0 : primary.idx;

        if (screens.Length > 1 && sourceScreenIndex == (targetScreenIndex ?? 0))
        {
            sourceScreenIndex = (sourceScreenIndex == 0) ? 1 : 0;
        }
    }

    private Screen GetTargetScreen()
    {
        EnsureDefaultTarget();
        var screens = Screen.AllScreens;
        if (screens.Length == 0) return Screen.PrimaryScreen!;

        var idx = targetScreenIndex ?? 0;
        idx = Math.Clamp(idx, 0, screens.Length - 1);
        return screens[idx];
    }

    private Screen GetSourceScreen()
    {
        EnsureDefaultSource();
        var screens = Screen.AllScreens;
        if (screens.Length == 0) return Screen.PrimaryScreen!;

        var idx = sourceScreenIndex ?? 0;
        idx = Math.Clamp(idx, 0, screens.Length - 1);
        return screens[idx];
    }

    private void RebuildCaptureScreenMenu()
    {
        captureScreenItem.DropDownItems.Clear();

        var screens = Screen.AllScreens;
        for (var i = 0; i < screens.Length; i++)
        {
            var s = screens[i];
            var title = s.Primary ? $"Scherm {i + 1} (Primary)" : $"Scherm {i + 1}";
            var item = new ToolStripMenuItem(title) { Checked = (i == (sourceScreenIndex ?? 0)) };
            var captureIndex = i;
            item.Click += (_, _) =>
            {
                sourceScreenIndex = captureIndex;
                RebuildCaptureScreenMenu();

                if (IsProjecting && !captureController.IsFrozen)
                {
                    captureController.Stop();
                    captureController.Start(GetSourceScreen());
                    UpdateMenuState();
                }
            };
            captureScreenItem.DropDownItems.Add(item);
        }
    }

    private void RebuildTargetScreenMenu()
    {
        targetScreenItem.DropDownItems.Clear();

        var screens = Screen.AllScreens;
        for (var i = 0; i < screens.Length; i++)
        {
            var s = screens[i];
            var title = s.Primary ? $"Scherm {i + 1} (Primary)" : $"Scherm {i + 1}";
            var item = new ToolStripMenuItem(title) { Checked = (i == (targetScreenIndex ?? 0)) };
            var captureIndex = i;
            item.Click += (_, _) =>
            {
                targetScreenIndex = captureIndex;
                projectorForm.MoveToScreen(GetTargetScreen());
                RebuildTargetScreenMenu();

                if (Screen.AllScreens.Length > 1 && sourceScreenIndex == targetScreenIndex)
                {
                    sourceScreenIndex = (targetScreenIndex == 0) ? 1 : 0;
                    RebuildCaptureScreenMenu();
                }
            };
            targetScreenItem.DropDownItems.Add(item);
        }
    }

    private void ToggleProjection()
    {
        if (IsProjecting)
        {
            captureController.Stop();
            projectorForm.Hide();
            _ = RestoreAfterUnlockAsync();
            UpdateMenuState();
            return;
        }

        projectorForm.ShowOnScreen(GetTargetScreen());
        captureController.Start(GetSourceScreen());
        UpdateMenuState();
    }

    private void ToggleFreeze()
    {
        _ = ToggleFreezeAsync();
    }

    private async Task ToggleFreezeAsync()
    {
        if (!IsProjecting) return;

        if (captureController.IsFrozen)
        {
            captureController.Unfreeze();
            await RestoreAfterUnlockAsync();
            UpdateMenuState();
            return;
        }

        captureController.Freeze();
        UpdateMenuState();

        using var frame = captureController.GetLastFrameClone();
        if (frame is not null)
        {
            desktopWallpaperController.ApplyFrozenWallpaper(GetTargetScreen(), frame);
            _ = await lockScreenController.TryApplyFrozenAsync(frame);
        }
    }

    private void UpdateMenuState()
    {
        startStopItem.Text = IsProjecting ? "Stop Projectie (Ctrl+Shift+S)" : "Start Projectie (Ctrl+Shift+S)";

        freezeItem.Enabled = IsProjecting;
        freezeItem.Text = captureController.IsFrozen ? "Unfreeze (Ctrl+Shift+F)" : "Freeze (Ctrl+Shift+F)";
    }
}
