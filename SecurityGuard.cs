using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace TypoShieldV2
{
    public class SecurityGuard
    {
        private static readonly HashSet<string> BlockedProcesses = new(StringComparer.OrdinalIgnoreCase)
        {
            "keepass", "keepassxc", "1password", "bitwarden", "lastpass",
            "dashlane", "roboform", "enpass", "nordpass", "keeper",
            "credentialuibroker", "consent", "logonui",
        };

        private const int  GWL_STYLE    = -16;
        private const uint ES_PASSWORD  = 0x0020;

        public bool ShouldSuppressProcessing()
        {
            if (IsForegroundProcessBlocked())    return true;
            if (IsFocusedElementPasswordField()) return true;
            return false;
        }

        private bool IsForegroundProcessBlocked()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                GetWindowThreadProcessId(hwnd, out uint pid);
                using var proc = Process.GetProcessById((int)pid);
                return BlockedProcesses.Contains(proc.ProcessName);
            }
            catch { return false; }
        }

        private bool IsFocusedElementPasswordField()
        {
            try
            {
                IntPtr foreground = GetForegroundWindow();
                uint   threadId   = GetWindowThreadProcessId(foreground, out _);
                var    guiInfo    = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };

                if (!GetGUIThreadInfo(threadId, ref guiInfo)) return false;

                IntPtr focused = guiInfo.hwndFocus;
                if (focused == IntPtr.Zero) return false;

                uint style = (uint)GetWindowLong(focused, GWL_STYLE);
                if ((style & ES_PASSWORD) != 0) return true;

                var cls = new StringBuilder(256);
                GetClassName(focused, cls, cls.Capacity);
                if (cls.ToString().Contains("PasswordBox", StringComparison.OrdinalIgnoreCase))
                    return true;

                return false;
            }
            catch { return false; }
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetGUIThreadInfo(uint id, ref GUITHREADINFO info);
        [DllImport("user32.dll", SetLastError = true)] private static extern int GetWindowLong(IntPtr hWnd, int n);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public uint cbSize, flags;
            public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
            public RECT rcCaret;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
    }
}