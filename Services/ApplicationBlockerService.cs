using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace ColdBlocker.Services
{
    public static class ApplicationBlockerService
    {
        private const int SW_MINIMIZE = 6;

        private static HashSet<string> blockedPaths =
            new(StringComparer.OrdinalIgnoreCase);

        private static bool isActive = false;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr hWnd,
            out uint processId
        );

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(
            IntPtr hWnd,
            int command
        );

        public static void Start()
        {
            blockedPaths =
                DatabaseService.GetBlockedApplications()

                .Select(app => app.ExecutablePath)

                .Where(ApplicationDiscoveryService.IsAllowed)

                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase
                );

            isActive = true;
        }

        public static void Stop()
        {
            isActive = false;

            blockedPaths.Clear();
        }

        public static void CheckForegroundWindow()
        {
            if (!isActive || blockedPaths.Count == 0)
            {
                return;
            }

            IntPtr window = GetForegroundWindow();

            if (window == IntPtr.Zero)
            {
                return;
            }

            GetWindowThreadProcessId(
                window,
                out uint processId
            );

            if (processId == 0 ||
                processId == Environment.ProcessId)
            {
                return;
            }

            try
            {
                using Process process =
                    Process.GetProcessById((int)processId);

                string? path =
                    process.MainModule?.FileName;

                if (path == null)
                {
                    return;
                }

                if (!blockedPaths.Contains(path))
                {
                    return;
                }

                if (!ApplicationDiscoveryService.IsAllowed(path))
                {
                    return;
                }

                if (GetForegroundWindow() == window)
                {
                    ShowWindowAsync(
                        window,
                        SW_MINIMIZE
                    );
                }
            }
            catch (Exception ex) when (
                ex is Win32Exception ||
                ex is InvalidOperationException ||
                ex is ArgumentException ||
                ex is UnauthorizedAccessException ||
                ex is NotSupportedException)
            {
                // The application exited or is inaccessible.
                // Leave it untouched.
            }
        }
    }
}