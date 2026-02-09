using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace FreezeDuplicate.WinForms;

internal sealed class ScreenCaptureController : IDisposable
{
    private readonly System.Windows.Forms.Timer timer;
    private Screen? sourceScreen;
    private Bitmap? lastFrame;

    public bool IsFrozen { get; private set; }
    public Action<Bitmap>? OnFrame { get; set; }

    public ScreenCaptureController()
    {
        timer = new System.Windows.Forms.Timer { Interval = 66 }; // ~15 fps
        timer.Tick += (_, _) => CaptureTick();
    }

    public void Start(Screen source)
    {
        sourceScreen = source;
        IsFrozen = false;
        timer.Start();
    }

    public void Stop()
    {
        timer.Stop();
        IsFrozen = false;
        sourceScreen = null;
        lastFrame?.Dispose();
        lastFrame = null;
    }

    public void Freeze()
    {
        IsFrozen = true;
        timer.Stop();
        if (lastFrame is not null)
        {
            // Show a clone so the caller owns disposal lifecycle.
            OnFrame?.Invoke((Bitmap)lastFrame.Clone());
        }
    }

    public Bitmap? GetLastFrameClone()
    {
        return lastFrame is null ? null : (Bitmap)lastFrame.Clone();
    }

    public void Unfreeze()
    {
        if (sourceScreen is null) return;
        IsFrozen = false;
        timer.Start();
    }

    private void CaptureTick()
    {
        if (IsFrozen) return;
        if (sourceScreen is null) return;

        var bounds = sourceScreen.Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }

        lastFrame?.Dispose();
        lastFrame = bitmap;
        OnFrame?.Invoke((Bitmap)bitmap.Clone());
    }

    public void Dispose()
    {
        Stop();
        timer.Dispose();
    }
}
