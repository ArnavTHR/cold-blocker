using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using ColdBlocker.Models;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class ApplicationManagerWindow : Window
    {
        public ApplicationManagerWindow()
        {
            InitializeComponent();

            LoadApplications();

            Loaded += async (_, _) =>
                await RefreshRunningApps();
        }

        private void LoadApplications()
        {
            try
            {
                var applications =
                    DatabaseService.GetBlockedApplications();

                ApplicationList.ItemsSource = applications;

                AppCountText.Text =
                    $"RESTRICTED APPLICATIONS ({applications.Count})";
            }
            catch (SqliteException ex)
            {
                ShowFeedback(ex.Message, false);
            }
        }

        private async Task RefreshRunningApps()
        {
            RunningApps.IsEnabled = false;

            try
            {
                var apps = await Task.Run(
                    ApplicationDiscoveryService.GetRunningApps
                );

                RunningApps.ItemsSource = apps;

                if (apps.Count > 0)
                {
                    RunningApps.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                ShowFeedback(
                    "Unable to discover applications. " + ex.Message,
                    false
                );
            }
            finally
            {
                RunningApps.IsEnabled = true;
            }
        }

        private async void Refresh_Click(
            object sender,
            RoutedEventArgs e)
        {
            await RefreshRunningApps();
        }

        private void AddRunning_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (RunningApps.SelectedItem
                is BlockedApplication app)
            {
                SaveApplication(app);
            }
            else
            {
                ShowFeedback(
                    "Select a running application first.",
                    false
                );
            }
        }

        private void Browse_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenFileDialog dialog = new()
            {
                Title = "Select an application",
                Filter = "Applications (*.exe)|*.exe",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog(this) == true)
            {
                string path = dialog.FileName;

                SaveApplication(
                    new BlockedApplication
                    {
                        AppName =
                            Path.GetFileNameWithoutExtension(path),

                        ExecutablePath = Path.GetFullPath(path)
                    }
                );
            }
        }

        private void SaveApplication(
            BlockedApplication app)
        {
            if (!ApplicationDiscoveryService.IsAllowed(
                app.ExecutablePath))
            {
                ShowFeedback(
                    "This application is excluded for safety.",
                    false
                );

                return;
            }

            try
            {
                bool added =
                    DatabaseService.AddApplication(app);

                if (!added)
                {
                    ShowFeedback(
                        "Application already exists.",
                        false
                    );

                    return;
                }

                ShowFeedback(
                    $"{app.AppName} added successfully.",
                    true
                );

                LoadApplications();
            }
            catch (SqliteException ex)
            {
                ShowFeedback(ex.Message, false);
            }
        }

        private void Remove_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is long id)
            {
                try
                {
                    DatabaseService.RemoveApplication(id);

                    ShowFeedback(
                        "Application removed.",
                        true
                    );

                    LoadApplications();
                }
                catch (SqliteException ex)
                {
                    ShowFeedback(ex.Message, false);
                }
            }
        }

        private void ShowFeedback(
            string message,
            bool success)
        {
            FeedbackText.Text = message;

            FeedbackText.Foreground =
                (Brush)FindResource(
                    success
                        ? "SuccessBrush"
                        : "DangerBrush"
                );
        }
    }
}