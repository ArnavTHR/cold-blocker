using System;
using System.ComponentModel;
using System.Windows;

using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace ColdBlocker
{
    public partial class MainWindow
    {
        private Forms.NotifyIcon? trayIcon;

        private bool allowExit = false;

        private bool trayNotificationShown = false;

        // ==========================================
        // INITIALIZE SYSTEM TRAY
        // ==========================================
        private Drawing.Icon LoadTrayIcon()
{
    try
    {
        var resource = Application.GetResourceStream(
            new Uri(
                "pack://application:,,,/Assets/ColdBlocker.ico",
                UriKind.Absolute
            )
        );

        if (resource == null)
        {
            return (Drawing.Icon)
                Drawing.SystemIcons.Application.Clone();
        }

        using var stream = resource.Stream;

        using var icon = new Drawing.Icon(
            stream,
            16,
            16
        );

        return (Drawing.Icon)icon.Clone();
    }
    catch (Exception)
    {
        return (Drawing.Icon)
            Drawing.SystemIcons.Application.Clone();
    }
}
        private void InitializeTrayIcon()
        {
            trayIcon = new Forms.NotifyIcon
            {
                Icon = LoadTrayIcon(),
                Text = "ColdBlocker",

                Visible = true
            };

            var menu = new Forms.ContextMenuStrip();

            menu.Items.Add(
                "Open ColdBlocker",
                null,
                (_, _) => ShowMainWindow()
            );

            menu.Items.Add(
                "Session status",
                null,
                (_, _) => ShowSessionStatus()
            );

            menu.Items.Add(
                new Forms.ToolStripSeparator()
            );

            menu.Items.Add(
                "Exit ColdBlocker",
                null,
                (_, _) => ExitColdBlocker()
            );

            trayIcon.ContextMenuStrip = menu;

            trayIcon.DoubleClick +=
                (_, _) => ShowMainWindow();

            Closing += MainWindow_Closing;

            Closed += MainWindow_Closed;
        }

        // ==========================================
        // RESTORE APPLICATION WINDOW
        // ==========================================

        private void ShowMainWindow()
        {
            Show();

            WindowState = WindowState.Normal;

            Activate();
        }

        // ==========================================
        // DISPLAY SESSION STATUS
        // ==========================================

        private void ShowSessionStatus()
        {
            string status;

            if (Dashboard.HasHardSession)
            {
                status = "Hard Block is active.";
            }
            else if (Dashboard.HasActiveSession)
            {
                status = "A Soft Block session exists.";
            }
            else
            {
                status = "No active focus session.";
            }

            MessageBox.Show(
                status,
                "ColdBlocker",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }

        // ==========================================
        // HANDLE WINDOW CLOSE
        // ==========================================

        private void MainWindow_Closing(
            object? sender,
            CancelEventArgs e)
        {
            if (allowExit)
            {
                return;
            }

           if (trayIcon != null)
            {
                e.Cancel = true;

                Hide();

                if (!trayNotificationShown)
                {
                    trayIcon.ShowBalloonTip(
                        3000,
                        "ColdBlocker",
                        "ColdBlocker is still running in the system tray.",
                        Forms.ToolTipIcon.Info
                    );

                    trayNotificationShown = true;
                }
            }
        }

        // ==========================================
        // EXPLICIT EXIT AND CLEANUP
        // ==========================================

        private void ExitColdBlocker()
{
    // Direct the user to the existing recovery controls
    // during an active Hard Block.

    if (Dashboard.HasHardSession)
    {
        ShowMainWindow();

        DashboardNavigation.IsChecked = true;

        NavigateTo("Dashboard");

        MessageBox.Show(
            "A Hard Block session is active.\n\n" +
            "Complete your typing challenge, start " +
            "emergency recovery, or wait until " +
            "the session expires.",
            "ColdBlocker",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );

        return;
    }

    if (Dashboard.HasActiveSession)
    {
        var result = MessageBox.Show(
            "Exit ColdBlocker and end the current session?",
            "Confirm exit",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No
        );

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        Dashboard.EndSessionForExit();
    }

    allowExit = true;

    Close();
}

        // ==========================================
        // RELEASE SYSTEM TRAY RESOURCES
        // ==========================================

        private void MainWindow_Closed(
            object? sender,
            EventArgs e)
        {
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
trayIcon.ContextMenuStrip?.Dispose();

trayIcon.Icon?.Dispose();

trayIcon.Dispose();

                trayIcon = null;
            }
        }
    }
}