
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
        private int SessionDuration = 25 * 60;

private string sessionObjective = string.Empty;

private bool sessionStarted = false;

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
        private bool TryGetDuration(out int durationSeconds)
{
    durationSeconds = 0;

    bool validHours = int.TryParse(
        HoursInput.Text,
        out int hours
    );

    bool validMinutes = int.TryParse(
        MinutesInput.Text,
        out int minutes
    );

    if (!validHours || !validMinutes)
    {
        ShowDurationError(
            "Please enter valid numbers."
        );

        return false;
    }

    if (hours < 0 || hours > 24)
    {
        ShowDurationError(
            "Hours must be between 0 and 24."
        );

        return false;
    }

    if (minutes < 0 || minutes > 59)
    {
        ShowDurationError(
            "Minutes must be between 0 and 59."
        );

        return false;
    }

    durationSeconds =
        (hours * 3600) + (minutes * 60);

    if (durationSeconds < 60 ||
        durationSeconds > 86400)
    {
        ShowDurationError(
            "Select a duration between 1 minute and 24 hours."
        );

        return false;
    }

    DurationError.Visibility = Visibility.Collapsed;

    return true;
}
private void ShowDurationError(string message)
{
    DurationError.Text = message;

    DurationError.Visibility = Visibility.Visible;
}
private void DurationInput_Changed(
    object sender,
    TextChangedEventArgs e)
{
    if (!IsLoaded || sessionStarted)
    {
        return;
    }

    if (TryGetDuration(out int duration))
    {
        SessionDuration = duration;

        UpdateDisplay();
    }
}
private void Preset_Click(
    object sender,
    RoutedEventArgs e)
{
    if (sessionStarted)
    {
        return;
    }

    if (sender is Button button &&
        int.TryParse(
            button.Tag?.ToString(),
            out int minutes))
    {
        int hours = minutes / 60;

        int remainingMinutes = minutes % 60;

        HoursInput.Text = hours.ToString();

        MinutesInput.Text =
            remainingMinutes.ToString();

        SessionDuration = minutes * 60;

        UpdateDisplay();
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

        return;
    }

    if (!sessionStarted)
    {
        if (!TryGetDuration(out int duration))
        {
            return;
        }

        SessionDuration = duration;

        sessionObjective =
            ObjectiveInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(
            sessionObjective))
        {
            sessionObjective = "Focus session";
        }
    }

    if (!SyncBlocking(true))
    {
        return;
    }

    sessionStarted = true;

    SessionConfiguration.Visibility =
        Visibility.Collapsed;

    ActiveObjective.Text = sessionObjective;

    ActiveObjective.Visibility =
        Visibility.Visible;

    stopwatch.Start();

    timer.Start();

    StartButton.Content = "Pause";

    StatusText.Text = "Focusing";

    UpdateDisplay();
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

    int hours = remaining / 3600;

    int minutes = (remaining % 3600) / 60;

    int seconds = remaining % 60;

    if (SessionDuration >= 3600)
    {
        TimerText.Text =
            $"{hours:00}:{minutes:00}:{seconds:00}";
    }
    else
    {
        TimerText.Text =
            $"{minutes:00}:{seconds:00}";
    }

    TimerProgress.Maximum = SessionDuration;

    TimerProgress.Value = elapsed;

    long total = totalFocusSeconds + elapsed;

    long totalHours = total / 3600;

    long focusMinutes = (total % 3600) / 60;

    FocusTimeText.Text =
        $"{totalHours}h {focusMinutes:00}m";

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

    sessionStarted = false;

    SessionConfiguration.Visibility =
        Visibility.Visible;

    ActiveObjective.Visibility =
        Visibility.Collapsed;

    StartButton.Content = "Start";

    StatusText.Text = "Idle";

    DurationError.Visibility =
        Visibility.Collapsed;

    UpdateDisplay();
}
    }
}
