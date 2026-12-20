using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

// Compiled by Windows PowerShell's Add-Type. Keep this compatible with C# 5.
public static class PanelTest
{
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern int GetWindowLongW(IntPtr h, int index);
    [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint color, out byte alpha, out uint flags);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();

    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr processId);
    [DllImport("user32.dll")] private static extern IntPtr GetFocus();
    [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent, IntPtr child);
    [DllImport("user32.dll")] private static extern uint MapVirtualKeyW(uint key, uint mapType);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetKeyboardState([Out] byte[] state);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetKeyboardState(byte[] state);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SendMessageTimeoutW(IntPtr h, uint message, IntPtr key, IntPtr flags,
        uint options, uint timeout, out IntPtr result);

    // Address the panel's focused WinUI input site. Desktop-wide SendKeys can return
    // successfully without delivering a key, or type into a different application.
    public static void PressKey(IntPtr panel, int key, int modifier)
    {
        uint caller = GetCurrentThreadId();
        uint target = GetWindowThreadProcessId(panel, IntPtr.Zero);
        Check(AttachThreadInput(caller, target, true));
        try
        {
            IntPtr focus = GetFocus();
            if (GetForegroundWindow() != panel || (focus != panel && !IsChild(panel, focus)))
                throw new InvalidOperationException("The test panel lost keyboard focus.");

            if (modifier == 0)
            {
                Press(focus, key);
                return;
            }

            // WinUI reads modifier state from the input queue when resolving accelerators.
            var saved = new byte[256];
            Check(GetKeyboardState(saved));
            var down = (byte[])saved.Clone();
            down[modifier] = 0x80;
            Check(SetKeyboardState(down));
            try
            {
                Send(focus, modifier, false);
                Press(focus, key);
            }
            finally
            {
                Check(SetKeyboardState(saved));
                Send(focus, modifier, true);
            }
        }
        finally
        {
            Check(AttachThreadInput(caller, target, false));
        }
    }

    private static void Press(IntPtr focus, int key)
    {
        Send(focus, key, false);
        Send(focus, key, true);
    }

    private static void Send(IntPtr focus, int key, bool up)
    {
        const uint WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, SMTO_ABORTIFHUNG = 2;
        int flags = 1 | (int)(MapVirtualKeyW((uint)key, 0) << 16);
        if (up) flags |= unchecked((int)0xc0000000); // Previous state and transition bits.
        IntPtr result;
        Check(SendMessageTimeoutW(focus, up ? WM_KEYUP : WM_KEYDOWN, new IntPtr(key),
            new IntPtr(flags), SMTO_ABORTIFHUNG, 2000, out result) != IntPtr.Zero);
    }

    private static void Check(bool success)
    {
        if (!success) throw new Win32Exception(Marshal.GetLastWin32Error());
    }
}
