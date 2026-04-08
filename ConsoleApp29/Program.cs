using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Threading;

internal class Program
{
    private static IntPtr keyboardHook = IntPtr.Zero;
    private static IntPtr mouseHook = IntPtr.Zero;

    private static LowLevelKeyboardProc keyboardProc;
    private static LowLevelMouseProc mouseProc;

    private static bool ctrl;
    private static bool shift;
    private static bool q;
    private static bool visible = true;

    static void Main()
    {
        keyboardProc = KeyboardCallback;
        mouseProc = MouseCallback;

        keyboardHook = SetKeyboardHook(keyboardProc);
        mouseHook = SetMouseHook(mouseProc);

        Console.WriteLine("App is running...");
        ApplicationRun();

        UnhookWindowsHookEx(keyboardHook);
        UnhookWindowsHookEx(mouseHook);
    }

    private static void ApplicationRun()
    {
        while (true)
        {
            Thread.Sleep(10);
        }
    }

    private static IntPtr SetKeyboardHook(LowLevelKeyboardProc proc)
    {
        using (Process p = Process.GetCurrentProcess())
        using (ProcessModule m = p.MainModule)
        {
            return SetWindowsHookEx(13, proc, GetModuleHandle(m.ModuleName), 0);
        }
    }

    private static IntPtr SetMouseHook(LowLevelMouseProc proc)
    {
        using (Process p = Process.GetCurrentProcess())
        using (ProcessModule m = p.MainModule)
        {
            return SetWindowsHookEx(14, proc, GetModuleHandle(m.ModuleName), 0);
        }
    }

    private static IntPtr KeyboardCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int vk = Marshal.ReadInt32(lParam);

            if (wParam == (IntPtr)0x100)
            {
                if (vk == 0x11) ctrl = true;
                if (vk == 0x10) shift = true;
                if (vk == 0x51) q = true;

                if (ctrl && shift && q)
                {
                    visible = !visible;

                    if (visible)
                        ShowConsole();
                    else
                        HideConsole();
                }
            }

            if (wParam == (IntPtr)0x101)
            {
                if (vk == 0x11) ctrl = false;
                if (vk == 0x10) shift = false;
                if (vk == 0x51) q = false;
            }
        }

        return CallNextHookEx(keyboardHook, nCode, wParam, lParam);
    }

    private static IntPtr MouseCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)0x200)
        {
            if ((GetAsyncKeyState(0x12) & 0x8000) != 0)
            {
                MSLLHOOKSTRUCT data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                Rectangle rect = GetCenterRect(500, 500);

                int x = data.pt.x;
                int y = data.pt.y;

                int nx = Math.Max(rect.Left, Math.Min(rect.Right, x));
                int ny = Math.Max(rect.Top, Math.Min(rect.Bottom, y));

                if (x != nx || y != ny)
                {
                    SetCursorPos(nx, ny);
                }
            }
        }

        return CallNextHookEx(mouseHook, nCode, wParam, lParam);
    }

    private static Rectangle GetCenterRect(int w, int h)
    {
        int sw = GetSystemMetrics(0);
        int sh = GetSystemMetrics(1);

        int x = (sw - w) / 2;
        int y = (sh - h) / 2;

        return new Rectangle(x, y, w, h);
    }

    private static void HideConsole()
    {
        IntPtr hWnd = GetConsoleWindow();
        ShowWindow(hWnd, 0);
    }

    private static void ShowConsole()
    {
        IntPtr hWnd = GetConsoleWindow();
        ShowWindow(hWnd, 5);
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowsHookEx(int idHook, Delegate lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(string name);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public int mouseData;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }
}
