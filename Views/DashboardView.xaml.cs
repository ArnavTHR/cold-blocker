
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using ColdBlocker.Services;
using Microsoft.Data.Sqlite;
using System.IO;

namespace ColdBlocker.Views
{
    public partial class DashboardView : UserControl
    {
        private const int SessionDuration = 10;

        private readonly DispatcherTimer timer;

        private readonly Stopwatch stopwatch = new();

        private long completedSessions = 0;

        private long totalFocusSeconds = 0;

        public DashboardView()
        {
            InitializeComponent();

            timer = new DispatcherTimer();

            timer.Interval = TimeSpan.FromMilliseconds(250);

            timer.Tick += Timer_Tick;

            LoadStatistics();

            UpdateDisplay();
        }

        private void LoadStatistics()
        {
            try
            {
                var statistics =
                    DatabaseService.GetFocusStatistics();

                completedSessions = statistics.SessionCount;

                totalFocusSeconds = statistics.TotalSeconds;
            }
            catch (SqliteException ex)
            {
                MessageBox.Show(
                    "Unable to load statistics.\n\n" + ex.Message,
                    "ColdBlocker Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        private bool SyncBlocking(bool enable)
        {
            try
            {
                if (enable)
                {
                    int remainingSeconds =
                        SessionDuration -
                        (int)stopwatch.Elapsed.TotalSeconds;

                    if (remainingSeconds <= 0)
                    {
                        return false;
                    }

                    ApplicationBlockerService.Start();

                    BlockingService.StartBlocking(
                        remainingSeconds
                    );
                }
                else
                {
                    ApplicationBlockerService.Stop();

                    BlockingService.StopBlocking();
                }

                return true;
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is SqliteException)
            {
                ApplicationBlockerService.Stop();

                MessageBox.Show(
                    "Unable to synchronize restrictions.\n\n"
                    + ex.Message,
                    "ColdBlocker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return false;
            }
        }
private void StartButton_Click(
    object sender,
    RoutedEventArgs e)
{
    if (stopwatch.IsRunning)
    {
        if (!SyncBlocking(false))
        {
            return;
        }

        stopwatch.Stop();
        timer.Stop();

        StartButton.Content = "Resume";
        StatusText.Text = "Paused";

        UpdateDisplay();
    }
    else
    {
        if (!SyncBlocking(true))
        {
            return;
        }

        stopwatch.Start();
        timer.Start();

        StartButton.Content = "Pause";
        StatusText.Text = "Focusing";
    }
}
        private void ResetButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            ResetTimer();
        }

        private void Timer_Tick(
            object? sender,
            EventArgs e)
        {
            UpdateDisplay();

            if (stopwatch.Elapsed.TotalSeconds >= SessionDuration)
            {
                CompleteSession();

                return;
            }

            ApplicationBlockerService.CheckForegroundWindow();
        }

        private void UpdateDisplay()
        {
            int elapsed = Math.Min(
                (int)stopwatch.Elapsed.TotalSeconds,
                SessionDuration
            );

            int remaining = SessionDuration - elapsed;

            int minutes = remaining / 60;
            int seconds = remaining % 60;

            TimerText.Text = $"{minutes:00}:{seconds:00}";

            TimerProgress.Maximum = SessionDuration;
            TimerProgress.Value = elapsed;

            long total = totalFocusSeconds + elapsed;

            long hours = total / 3600;
            long focusMinutes = (total % 3600) / 60;

            FocusTimeText.Text =
                $"{hours}h {focusMinutes:00}m";

            SessionCountText.Text =
                completedSessions.ToString();
        }

        private void CompleteSession()
        {
            timer.Stop();

            stopwatch.Stop();

            try
            {
                DatabaseService.SaveFocusSession(
                    SessionDuration
                );

                completedSessions++;

                totalFocusSeconds += SessionDuration;

                ResetTimer();

                MessageBox.Show(
                    "Focus session completed and saved!",
                    "ColdBlocker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
            catch (SqliteException ex)
            {
                ResetTimer();

                MessageBox.Show(
                    "Session completed, but could not be saved.\n\n"
                    + ex.Message,
                    "ColdBlocker Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        private void ResetTimer()
        {
            timer.Stop();

            stopwatch.Reset();

            SyncBlocking(false);

            StartButton.Content = "Start";

            StatusText.Text = "Idle";

            UpdateDisplay();
        }
    }
}
