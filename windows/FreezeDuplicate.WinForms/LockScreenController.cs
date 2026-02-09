using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage.Streams;
using Windows.System.UserProfile;

namespace FreezeDuplicate.WinForms;

internal sealed class LockScreenController
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private byte[]? originalLockScreenBytes;
    private bool hasSnapshot;

    public async Task<bool> TryApplyFrozenAsync(Bitmap frozenFrame)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!hasSnapshot)
            {
                originalLockScreenBytes = await TryReadCurrentLockScreenAsync().ConfigureAwait(false);
                hasSnapshot = originalLockScreenBytes is not null;
            }

            var frozenBytes = EncodeBitmapPng(frozenFrame);
            return await TrySetLockScreenAsync(frozenBytes).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RestoreAsync()
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!hasSnapshot || originalLockScreenBytes is null) return;
            _ = await TrySetLockScreenAsync(originalLockScreenBytes).ConfigureAwait(false);
            originalLockScreenBytes = null;
            hasSnapshot = false;
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task<byte[]?> TryReadCurrentLockScreenAsync()
    {
        try
        {
            using IRandomAccessStream ras = LockScreen.GetImageStream();
            using var input = ras.AsStreamForRead();
            using var ms = new MemoryStream();
            await input.CopyToAsync(ms).ConfigureAwait(false);
            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private static async Task<bool> TrySetLockScreenAsync(byte[] pngBytes)
    {
        try
        {
            using var ms = new MemoryStream(pngBytes);
            using IRandomAccessStream ras = ms.AsRandomAccessStream();
            await LockScreen.SetImageStreamAsync(ras);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static byte[] EncodeBitmapPng(Bitmap bitmap)
    {
        using var ms = new MemoryStream();
        bitmap.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}

