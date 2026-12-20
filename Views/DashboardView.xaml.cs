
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
private bool isHardBlock = false;

private string activeChallenge = string.Empty;

private TimeSpan? recoveryAt = null;

private ChallengeWindow? challengeWindow = null;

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
private void UpdateModeControls()
{
    bool locked = sessionStarted && isHardBlock;

    StartButton.Visibility = locked
        ? Visibility.Collapsed
        : Visibility.Visible;

    ResetButton.Visibility = locked
        ? Visibility.Collapsed
        : Visibility.Visible;

    HardBlockControls.Visibility = locked
        ? Visibility.Visible
        : Visibility.Collapsed;

    if (Window.GetWindow(this) is MainWindow main)
    {
        main.Blocklists.IsEnabled = !locked;
    }
}
private void StartButton_Click(
    object sender,
    RoutedEventArgs e)
{
    // Prevent normal interruption during Hard Block

    if (sessionStarted && isHardBlock)
    {
        return;
    }

    // Handle pausing a Soft Block session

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

    // Configure a new session

    if (!sessionStarted)
    {
        if (!TryGetDuration(out int duration))
        {
            return;
        }

        SessionDuration = duration;

        sessionObjective =
            ObjectiveInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(sessionObjective))
        {
            sessionObjective = "Focus session";
        }

        isHardBlock = HardMode.IsChecked == true;

        // Configure Hard Block

        if (isHardBlock)
        {
            try
            {
                activeChallenge =
                    ChallengeService.LoadChallenge();
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is InvalidDataException)
            {
                MessageBox.Show(
                    ex.Message,
                    "Challenge unavailable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                isHardBlock = false;

                return;
            }

            var confirmation = MessageBox.Show(
                $"Objective: {sessionObjective}\n\n" +
                $"Duration: {SessionDuration / 60} minutes\n" +
                $"Challenge: {activeChallenge.Length} characters\n\n" +
                "You cannot pause or reset this session normally.\n\n" +
                "Early recovery requires completing the typing " +
                "challenge or waiting three hours.\n\n" +
                "Start Hard Block?",
                "Confirm Hard Block",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No
            );

            if (confirmation != MessageBoxResult.Yes)
            {
                isHardBlock = false;

                activeChallenge = string.Empty;

                return;
            }
        }
    }

    // Activate website and application restrictions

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

    StatusText.Text = isHardBlock
        ? "Locked"
        : "Focusing";

    UpdateModeControls();

    UpdateDisplay();
}
private void OpenChallenge_Click(
    object sender,
    RoutedEventArgs e)
{
    if (!sessionStarted || !isHardBlock)
    {
        return;
    }

    if (challengeWindow != null)
    {
        challengeWindow.Activate();

        return;
    }

    challengeWindow = new ChallengeWindow(
        activeChallenge
    );

    challengeWindow.Owner = Window.GetWindow(this);

    bool? completed = challengeWindow.ShowDialog();

    challengeWindow = null;

    if (completed == true &&
        sessionStarted &&
        isHardBlock)
    {
        ResetTimer();

        MessageBox.Show(
            "Session ended through typing challenge.",
            "ColdBlocker",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
}
private void RecoveryButton_Click(
    object sender,
    RoutedEventArgs e)
{
    if (!sessionStarted ||
        !isHardBlock ||
        recoveryAt.HasValue)
    {
        return;
    }

    var confirmation = MessageBox.Show(
        "Start emergency recovery?\n\n" +
        "Your restrictions will remain active for " +
        "up to three more hours.\n\n" +
        "If your original session expires earlier, " +
        "it will end normally.",
        "Emergency Recovery",
        MessageBoxButton.YesNo,
        MessageBoxImage.Warning,
        MessageBoxResult.No
    );

    if (confirmation != MessageBoxResult.Yes ||
        !sessionStarted ||
        !isHardBlock)
    {
        return;
    }

    recoveryAt =
        stopwatch.Elapsed + TimeSpan.FromSeconds(15);

    RecoveryButton.IsEnabled = false;

    RecoveryCountdown.Visibility =
        Visibility.Visible;

    UpdateRecoveryCountdown();
}
private void UpdateRecoveryCountdown()
{
    if (!recoveryAt.HasValue)
    {
        return;
    }

    TimeSpan remaining =
        recoveryAt.Value - stopwatch.Elapsed;

    if (remaining <= TimeSpan.Zero)
    {
        ResetTimer();

        MessageBox.Show(
            "Emergency recovery completed.",
            "ColdBlocker",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );

        return;
    }

    RecoveryCountdown.Text =
        $"Emergency recovery in {remaining:hh\\:mm\\:ss}";
}
private void ResetButton_Click(
    object sender,
    RoutedEventArgs e)
{
    if (sessionStarted && isHardBlock)
    {
        return;
    }

    ResetTimer();
}
        private void Timer_Tick(
    object? sender,
    EventArgs e)
{
    UpdateDisplay();

    // Check normal session completion

    if (stopwatch.Elapsed.TotalSeconds >= SessionDuration)
    {
        CompleteSession();

        return;
    }

    // Check emergency recovery

    if (isHardBlock && recoveryAt.HasValue)
    {
        UpdateRecoveryCountdown();

        if (!sessionStarted)
        {
            return;
        }
    }

    // Continue restricting selected applications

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

    isHardBlock = false;

    activeChallenge = string.Empty;

    recoveryAt = null;

    // Close any open challenge window

    if (challengeWindow != null)
    {
        challengeWindow.Close();

        challengeWindow = null;
    }

    RecoveryButton.IsEnabled = true;

    RecoveryCountdown.Visibility =
        Visibility.Collapsed;

    SessionConfiguration.Visibility =
        Visibility.Visible;

    ActiveObjective.Visibility =
        Visibility.Collapsed;

    StartButton.Content = "Start";

    StatusText.Text = "Idle";

    DurationError.Visibility =
        Visibility.Collapsed;

    UpdateModeControls();

    UpdateDisplay();
}
    }
}
