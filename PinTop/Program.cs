using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PinTop
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new TrayAppContext());
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private readonly HotkeyWindow _hotkeyWindow;
        private const int HotkeyId = 1;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_WIN = 0x0008;
        private const Keys HotkeyKey = Keys.T;

        public TrayAppContext()
        {
            _tray = new NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Text = "PinTop — Ctrl+Win+T to toggle Always-on-Top",
                Visible = true,
                ContextMenuStrip = BuildMenu()
            };

            _hotkeyWindow = new HotkeyWindow();
            if (!Native.RegisterHotKey(_hotkeyWindow.Handle, HotkeyId, MOD_CONTROL | MOD_WIN, (uint)HotkeyKey))
            {
                MessageBox.Show("Failed to register hotkey Ctrl+Win+T. It may be in use by another app.");
            }

            _hotkeyWindow.HotkeyPressed += (_, __) => ToggleActiveWindowTopMost();
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            var toggleItem = new ToolStripMenuItem("Toggle current window (Ctrl+Win+T)");
            toggleItem.Click += (_, __) => ToggleActiveWindowTopMost();
            menu.Items.Add(toggleItem);

            var startupItem = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
            startupItem.Checked = IsStartupEnabled();
            startupItem.CheckedChanged += (_, __) => SetStartup(startupItem.Checked);
            menu.Items.Add(startupItem);

            menu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (_, __) => ExitThread();
            menu.Items.Add(exitItem);

            return menu;
        }

        protected override void ExitThreadCore()
        {
            try
            {
                Native.UnregisterHotKey(_hotkeyWindow.Handle, HotkeyId);
                _tray.Visible = false;
                _tray.Dispose();
                _hotkeyWindow.DestroyHandle();
            }
            catch { }
            base.ExitThreadCore();
        }

        private void ToggleActiveWindowTopMost()
        {
            IntPtr hWnd = Native.GetForegroundWindow();
            if (hWnd == IntPtr.Zero)
                return;

            if (hWnd == _hotkeyWindow.Handle || hWnd == Native.GetShellWindow())
                return;

            bool isTopMost = Native.IsWindowTopMost(hWnd);
            IntPtr insertAfter = isTopMost ? Native.HWND_NOTOPMOST : Native.HWND_TOPMOST;

            bool ok = Native.SetWindowPos(hWnd, insertAfter, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);

            if (ok)
            {
                string title = Native.GetWindowTextSafe(hWnd);
                _tray.BalloonTipTitle = isTopMost ? "Unpinned" : "Pinned";
                _tray.BalloonTipText = string.IsNullOrWhiteSpace(title) ? "(untitled window)" : title;
                _tray.ShowBalloonTip(2000);
            }
        }

        private static bool IsStartupEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: false);
            var exe = Application.ExecutablePath;
            return key?.GetValue("PinTop")?.ToString()?.Equals(exe, StringComparison.OrdinalIgnoreCase) == true;
        }

        private static void SetStartup(bool enable)
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true) ??
                             Registry.CurrentUser.CreateSubKey(@"Software\\Microsoft\\Windows\\CurrentVersion\\Run");
            var exe = Application.ExecutablePath;
            if (enable)
                key!.SetValue("PinTop", exe);
            else
                key!.DeleteValue("PinTop", throwOnMissingValue: false);
        }
    }

    internal sealed class HotkeyWindow : NativeWindow
    {
        public event EventHandler? HotkeyPressed;
        private const int WM_HOTKEY = 0x0312;

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                HotkeyPressed?.Invoke(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }
    }

    internal static class Native
    {
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetShellWindow();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOPMOST = 0x00000008;

        public static bool IsWindowTopMost(IntPtr hWnd)
        {
            int ex = GetWindowLong(hWnd, GWL_EXSTYLE);
            return (ex & WS_EX_TOPMOST) == WS_EX_TOPMOST;
        }

        public static string GetWindowTextSafe(IntPtr hWnd)
        {
            int length = GetWindowTextLength(hWnd);
            var sb = new System.Text.StringBuilder(Math.Max(1, length + 1));
            _ = GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }
    }
}
