using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ExamPlatform.Services
{
    /// <summary>
    /// Installs a low-level keyboard hook (Win32 WH_KEYBOARD_LL) while an exam is open and blocks:
    /// Windows keys, Alt+Tab, Alt+Esc, Ctrl+Esc, Alt+F4 and Ctrl+C / Ctrl+V / Ctrl+X.
    /// Ctrl+Alt+Del is handled by Windows itself and cannot be blocked by any application.
    /// </summary>
    public sealed class LockdownService : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const uint LLKHF_ALTDOWN = 0x20;

        private const int VK_TAB = 0x09;
        private const int VK_CONTROL = 0x11;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_C = 0x43;
        private const int VK_V = 0x56;
        private const int VK_X = 0x58;
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;
        private const int VK_APPS = 0x5D;
        private const int VK_F4 = 0x73;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private LowLevelKeyboardProc _proc;   // kept in a field so the GC cannot collect the delegate
        private IntPtr _hook = IntPtr.Zero;

        public bool IsActive
        {
            get { return _hook != IntPtr.Zero; }
        }

        public void Start()
        {
            if (_hook != IntPtr.Zero) return;
            _proc = HookCallback;
            using (Process process = Process.GetCurrentProcess())
            using (ProcessModule module = process.MainModule)
            {
                _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(module.ModuleName), 0);
            }
        }

        public void Stop()
        {
            if (_hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
            _proc = null;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int message = wParam.ToInt32();
                if (message == WM_KEYDOWN || message == WM_SYSKEYDOWN)
                {
                    KBDLLHOOKSTRUCT key = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                    if (ShouldBlock(key)) return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private static bool ShouldBlock(KBDLLHOOKSTRUCT key)
        {
            bool alt = (key.flags & LLKHF_ALTDOWN) != 0;
            bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;

            switch ((int)key.vkCode)
            {
                case VK_LWIN:
                case VK_RWIN:
                case VK_APPS:
                    return true;
                case VK_TAB:
                    return alt;                 // Alt+Tab
                case VK_ESCAPE:
                    return alt || ctrl;         // Alt+Esc, Ctrl+Esc, Ctrl+Shift+Esc
                case VK_F4:
                    return alt;                 // Alt+F4
                case VK_C:
                case VK_V:
                case VK_X:
                    return ctrl;                // clipboard
                default:
                    return false;
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
