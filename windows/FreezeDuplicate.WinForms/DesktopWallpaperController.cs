using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreezeDuplicate.WinForms;

internal sealed class DesktopWallpaperController
{
    private readonly Dictionary<string, Snapshot> snapshotsByMonitorId = new(StringComparer.OrdinalIgnoreCase);

    public void ApplyFrozenWallpaper(Screen targetScreen, Bitmap frozenFrame)
    {
        try
        {
            var desktopWallpaper = (IDesktopWallpaper)new DesktopWallpaper();
            var monitorId = FindMonitorId(desktopWallpaper, targetScreen.Bounds);
            if (monitorId is null) return;

            if (!snapshotsByMonitorId.TryGetValue(monitorId, out var snapshot))
            {
                var originalPath = SafeGetWallpaper(desktopWallpaper, monitorId);
                snapshot = new Snapshot(originalPath, TempPath: null);
            }

            var tempPath = WritePngTemp(frozenFrame);
            desktopWallpaper.SetWallpaper(monitorId, tempPath);

            if (!string.IsNullOrWhiteSpace(snapshot.TempPath) && File.Exists(snapshot.TempPath))
            {
                TryDelete(snapshot.TempPath);
            }

            snapshotsByMonitorId[monitorId] = snapshot with { TempPath = tempPath };
        }
        catch
        {
            // Best-effort.
        }
    }

    public void RestoreAll()
    {
        try
        {
            var desktopWallpaper = (IDesktopWallpaper)new DesktopWallpaper();
            foreach (var (monitorId, snapshot) in new List<KeyValuePair<string, Snapshot>>(snapshotsByMonitorId))
            {
                try
                {
                    if (snapshot.OriginalPath is not null)
                    {
                        desktopWallpaper.SetWallpaper(monitorId, snapshot.OriginalPath);
                    }
                }
                catch
                {
                    // Best-effort.
                }

                if (!string.IsNullOrWhiteSpace(snapshot.TempPath))
                {
                    TryDelete(snapshot.TempPath);
                }
            }
        }
        catch
        {
            // Best-effort.
        }
        finally
        {
            snapshotsByMonitorId.Clear();
        }
    }

    private static string? SafeGetWallpaper(IDesktopWallpaper desktopWallpaper, string monitorId)
    {
        try
        {
            desktopWallpaper.GetWallpaper(monitorId, out var path);
            return path;
        }
        catch
        {
            return null;
        }
    }

    private static string WritePngTemp(Bitmap bitmap)
    {
        var path = Path.Combine(Path.GetTempPath(), $"FreezeDuplicate-{Guid.NewGuid():N}.png");
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { }
    }

    private static string? FindMonitorId(IDesktopWallpaper desktopWallpaper, Rectangle bounds)
    {
        try
        {
            desktopWallpaper.GetMonitorDevicePathCount(out var count);
            for (uint i = 0; i < count; i++)
            {
                desktopWallpaper.GetMonitorDevicePathAt(i, out var id);
                desktopWallpaper.GetMonitorRECT(id, out var rect);
                var r = rect.ToRectangle();
                if (r == bounds)
                {
                    return id;
                }
            }

            // Fallback: match by intersection area.
            string? bestId = null;
            var bestArea = 0;
            for (uint i = 0; i < count; i++)
            {
                desktopWallpaper.GetMonitorDevicePathAt(i, out var id);
                desktopWallpaper.GetMonitorRECT(id, out var rect);
                var r = rect.ToRectangle();
                var intersect = Rectangle.Intersect(r, bounds);
                var area = intersect.Width * intersect.Height;
                if (area > bestArea)
                {
                    bestArea = area;
                    bestId = id;
                }
            }
            return bestId;
        }
        catch
        {
            return null;
        }
    }

    private readonly record struct Snapshot(string? OriginalPath, string? TempPath);
}

[StructLayout(LayoutKind.Sequential)]
internal struct RECT
{
    public int left;
    public int top;
    public int right;
    public int bottom;

    public Rectangle ToRectangle() => Rectangle.FromLTRB(left, top, right, bottom);
}

[ComImport]
[Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")]
internal class DesktopWallpaper
{
}

[ComImport]
[Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDesktopWallpaper
{
    void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);

    void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, [MarshalAs(UnmanagedType.LPWStr)] out string wallpaper);

    void GetMonitorDevicePathAt(uint monitorIndex, [MarshalAs(UnmanagedType.LPWStr)] out string monitorID);

    void GetMonitorDevicePathCount(out uint count);

    void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out RECT displayRect);

    void SetBackgroundColor(uint color);

    void GetBackgroundColor(out uint color);

    void SetPosition(DesktopWallpaperPosition position);

    void GetPosition(out DesktopWallpaperPosition position);

    void SetSlideshow(IntPtr items);

    void GetSlideshow(out IntPtr items);

    void SetSlideshowOptions(DesktopSlideshowOptions options, uint slideshowTick);

    void GetSlideshowOptions(out DesktopSlideshowOptions options, out uint slideshowTick);

    void AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string monitorID, DesktopSlideshowDirection direction);

    void GetStatus(out DesktopSlideshowState state);

    void Enable(bool enable);
}

internal enum DesktopWallpaperPosition
{
    Center = 0,
    Tile = 1,
    Stretch = 2,
    Fit = 3,
    Fill = 4,
    Span = 5
}

[Flags]
internal enum DesktopSlideshowOptions
{
    ShuffleImages = 0x1
}

internal enum DesktopSlideshowDirection
{
    Forward = 0,
    Backward = 1
}

[Flags]
internal enum DesktopSlideshowState
{
    Enabled = 0x1,
    Slideshow = 0x2,
    DisabledByRemoteSession = 0x4
}
