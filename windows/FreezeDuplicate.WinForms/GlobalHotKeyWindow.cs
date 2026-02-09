using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FreezeDuplicate.WinForms;

[Flags]
internal enum GlobalHotKeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Win = 0x0008
}

internal static class GlobalHotKey
{
    public const int IdStartStop = 1;
    public const int IdFreeze = 2;
}

internal sealed class GlobalHotKeyWindow : NativeWindow, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private readonly Dictionary<int, Action> handlers = new();
    private bool disposed;

    public GlobalHotKeyWindow()
    {
        CreateHandle(new CreateParams());
    }

    public void Register(int id, Keys key, GlobalHotKeyModifiers modifiers, Action handler)
    {
        if (disposed) return;
        handlers[id] = handler;
        _ = RegisterHotKey(Handle, id, (uint)modifiers, (uint)key);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            var id = m.WParam.ToInt32();
            if (handlers.TryGetValue(id, out var handler))
            {
                handler();
            }
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;

        foreach (var id in handlers.Keys)
        {
            _ = UnregisterHotKey(Handle, id);
        }

        handlers.Clear();
        DestroyHandle();
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}

