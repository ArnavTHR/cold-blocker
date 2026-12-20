using System;
using System.IO;
using System.Threading;
using System.Windows;

using Microsoft.Data.Sqlite;
using ColdBlocker.Services;

namespace ColdBlocker
{
    public partial class App : Application
    {
        private Mutex? instanceMutex;

        private bool ownsInstance = false;

        // ==========================================
        // APPLICATION STARTUP
        // ==========================================

        protected override void OnStartup(
            StartupEventArgs e)
        {
            instanceMutex = new Mutex(
                true,
                @"Local\ColdBlocker_Desktop_Instance",
                out ownsInstance
            );

            // Prevent multiple application instances

            if (!ownsInstance)
            {
                MessageBox.Show(
                    "ColdBlocker is already running.\n\n" +
                    "Open it from the Windows system tray.",
                    "ColdBlocker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                Shutdown();

                return;
            }

            // Initialize SQLite database

            try
            {
                SettingsService.Load();
                DatabaseService.Initialize();
            }
            catch (Exception ex) when (
                ex is SqliteException ||
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    "Unable to initialize database.\n\n"
                    + ex.Message,
                    "ColdBlocker Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );

                Shutdown();

                return;
            }

            base.OnStartup(e);
        }

        // ==========================================
        // APPLICATION SHUTDOWN
        // ==========================================

        protected override void OnExit(
            ExitEventArgs e)
        {
            if (ownsInstance)
            {
                try
                {
                    BlockingService.StopBlocking();

                    ApplicationBlockerService.Stop();
                }
                catch (Exception ex) when (
                    ex is IOException ||
                    ex is UnauthorizedAccessException)
                {
                    System.Diagnostics.Debug.WriteLine(
                        ex.Message
                    );
                }

                instanceMutex?.ReleaseMutex();
            }

            instanceMutex?.Dispose();

            base.OnExit(e);
        }
    }
}