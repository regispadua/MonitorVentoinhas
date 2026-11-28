using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    /// <summary>Detecta jogo ou aplicativo em tela cheia no primeiro plano.</summary>
    public static class GameWatcher
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        /// <summary>Retorna true quando a janela ativa cobre a tela inteira.</summary>
        public static bool IsFullscreenForeground(out string processName)
        {
            processName = null;
            try
            {
                IntPtr handle = GetForegroundWindow();
                if (handle == IntPtr.Zero || !IsWindowVisible(handle) || IsIconic(handle)) return false;

                uint pid;
                GetWindowThreadProcessId(handle, out pid);
                if (pid == 0) return false;

                using (Process p = Process.GetProcessById((int)pid))
                {
                    processName = p.ProcessName;
                }
                if (IsIgnored(processName)) return false;

                RECT rect;
                if (!GetWindowRect(handle, out rect)) return false;

                Rectangle bounds = Screen.FromHandle(handle).Bounds;
                const int tolerance = 8;
                return rect.Left <= bounds.Left + tolerance
                    && rect.Top <= bounds.Top + tolerance
                    && rect.Right >= bounds.Right - tolerance
                    && rect.Bottom >= bounds.Bottom - tolerance;
            }
            catch
            {
                return false;
            }
        }

        public static string GetForegroundProcessName()
        {
            try
            {
                IntPtr handle = GetForegroundWindow();
                if (handle == IntPtr.Zero) return null;
                uint pid;
                GetWindowThreadProcessId(handle, out pid);
                if (pid == 0) return null;
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName;
                }
            }
            catch { return null; }
        }

        private static bool IsIgnored(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string[] ignored = new string[]
            {
                "explorer", "monitorventoinhas", "searchhost", "shellexperiencehost",
                "startmenuexperiencehost", "taskmgr", "lockapp", "dwm", "textinputhost",
                "systemsettings", "applicationframehost"
            };
            foreach (string item in ignored)
            {
                if (string.Equals(name, item, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
