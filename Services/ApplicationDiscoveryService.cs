using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ColdBlocker.Models;

namespace ColdBlocker.Services
{
    public static class ApplicationDiscoveryService
    {
        private static readonly HashSet<string> ExcludedApps =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "ColdBlocker",
                "ColdBlocker.Bridge",
                "explorer",
                "Taskmgr",
                "cmd",
                "powershell",
                "pwsh",
                "WindowsTerminal",
                "ApplicationFrameHost",
                "SystemSettings",
                "SecurityHealthSystray",
                "regedit",
                "mmc",
                "conhost",
                "LockApp",
                "StartMenuExperienceHost",
                "ShellExperienceHost",
                "SearchHost",
                "chrome",
                "msedge",
                "firefox",
                "brave"
            };

        public static bool IsAllowed(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            if (!Path.IsPathFullyQualified(path))
            {
                return false;
            }

            if (!string.Equals(
                Path.GetExtension(path),
                ".exe",
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string fullPath = Path.GetFullPath(path);

            string name =
                Path.GetFileNameWithoutExtension(fullPath);

            if (ExcludedApps.Contains(name))
            {
                return false;
            }

            string windowsFolder =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.Windows
                );

            if (fullPath.StartsWith(
                windowsFolder + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        public static List<BlockedApplication> GetRunningApps()
        {
            var applications =
                new Dictionary<string, BlockedApplication>(
                    StringComparer.OrdinalIgnoreCase
                );

            using var current = Process.GetCurrentProcess();

            int sessionId = current.SessionId;

            foreach (Process process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (process.SessionId != sessionId ||
                            process.Id == Environment.ProcessId)
                        {
                            continue;
                        }

                        if (process.MainWindowHandle == IntPtr.Zero)
                        {
                            continue;
                        }

                        string? path =
                            process.MainModule?.FileName;

                        if (path == null || !IsAllowed(path))
                        {
                            continue;
                        }

                        applications.TryAdd(
                            path,
                            new BlockedApplication
                            {
                                AppName =
                                    Path.GetFileNameWithoutExtension(path),

                                ExecutablePath = path
                            }
                        );
                    }
                    catch (Exception ex) when (
                        ex is Win32Exception ||
                        ex is InvalidOperationException ||
                        ex is NotSupportedException ||
                        ex is UnauthorizedAccessException)
                    {
                        // Process exited or access was unavailable.
                    }
                }
            }

            return applications.Values
                .OrderBy(app => app.AppName)
                .ToList();
        }
    }
}