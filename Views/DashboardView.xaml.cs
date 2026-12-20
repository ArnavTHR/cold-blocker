using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using ColdBlocker.Models;
using ColdBlocker.Services;
using Microsoft.Data.Sqlite;

namespace ColdBlocker.Views
{
    public partial class DashboardView : UserControl
    {
        // ==========================================
        // SESSION CONFIGURATION
        // ==========================================

        private int SessionDuration = 25 * 60;

        private string sessionObjective = string.Empty;

        private bool sessionStarted = false;

        private bool isHardBlock = false;

        private string activeChallenge = string.Empty;

        private TimeSpan? recoveryAt = null;

        private ChallengeWindow? challengeWindow = null;

        // ==========================================
        // SESSION PERSISTENCE
        // ==========================================

        private int restoredElapsedSeconds = 0;

        private bool restorationAttempted = false;

        public bool HasActiveSession => sessionStarted;

        public bool HasHardSession =>
            sessionStarted && isHardBlock;

        private TimeSpan SessionElapsed =>
            TimeSpan.FromSeconds(restoredElapsedSeconds)
            + stopwatch.Elapsed;

        // ==========================================
        // TIMER AND STATISTICS
        // ==========================================

        private readonly DispatcherTimer timer;

        private readonly Stopwatch stopwatch = new();

        private long completedSessions = 0;

        private long totalFocusSeconds = 0;

        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public DashboardView()
        {
            InitializeComponent();

            timer = new DispatcherTimer();

            timer.Interval =
                TimeSpan.FromMilliseconds(250);

            timer.Tick += Timer_Tick;

            LoadStatistics();

            UpdateDisplay();

            Loaded += (_, _) => RestoreSession();
        }

        // ==========================================
        // LOAD STATISTICS
        // ==========================================
        public void ApplyDefaultSettings()
{
    if (sessionStarted)
    {
        return;
    }

    int minutes =
        SettingsService.Current.DefaultFocusMinutes;

    HoursInput.Text =
        (minutes / 60).ToString();

    MinutesInput.Text =
        (minutes % 60).ToString();

    SessionDuration = minutes * 60;

    UpdateDisplay();
}
        private void LoadStatistics()
        {
            try
            {
                var statistics =
                    DatabaseService.GetFocusStatistics();

                completedSessions =
                    statistics.SessionCount;

                totalFocusSeconds =
                    statistics.TotalSeconds;
            }
            catch (SqliteException ex)
            {
                MessageBox.Show(
                    "Unable to load statistics.\n\n" +
                    ex.Message,
                    "ColdBlocker Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        // ==========================================
        // VALIDATE CUSTOM DURATION
        // ==========================================

        private bool TryGetDuration(
            out int durationSeconds)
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
                    "Select a duration between " +
                    "1 minute and 24 hours."
                );

                return false;
            }

            DurationError.Visibility =
                Visibility.Collapsed;

            return true;
        }

        private void ShowDurationError(string message)
        {
            DurationError.Text = message;

            DurationError.Visibility =
                Visibility.Visible;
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

        // ==========================================
        // DURATION PRESETS
        // ==========================================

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

        // ==========================================
        // WEBSITE AND APPLICATION RESTRICTIONS
        // ==========================================

        private bool SyncBlocking(bool enable)
{
    try
    {
        if (enable)
        {
            TimeSpan remaining =
                TimeSpan.FromSeconds(SessionDuration)
                - SessionElapsed;

            // Respect an earlier emergency recovery deadline.

            if (recoveryAt.HasValue)
            {
                TimeSpan recoveryRemaining =
                    recoveryAt.Value - SessionElapsed;

                if (recoveryRemaining < remaining)
                {
                    remaining = recoveryRemaining;
                }
            }

            int remainingSeconds =
                (int)Math.Ceiling(
                    remaining.TotalSeconds
                );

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

        // ==========================================
        // SAVE ACTIVE SESSION
        // ==========================================

        private bool SaveCurrentSession()
        {
            if (!sessionStarted)
            {
                return false;
            }

            try
            {
                int remainingSeconds = Math.Max(
                    0,
                    SessionDuration -
                    (int)SessionElapsed.TotalSeconds
                );

                if (remainingSeconds <= 0)
                {
                    return false;
                }

                long now = DateTimeOffset.UtcNow
                    .ToUnixTimeMilliseconds();

                long? recoveryDeadline = null;

                if (recoveryAt.HasValue)
                {
                    TimeSpan recoveryRemaining =
                        recoveryAt.Value - SessionElapsed;

                    recoveryDeadline =
                        now +
                        (long)recoveryRemaining.TotalMilliseconds;
                }

                SessionState state = new()
                {
                    IsHardBlock = isHardBlock,

                    Objective = sessionObjective,

                    DurationSeconds = SessionDuration,

                    EndsAt =
                        now + remainingSeconds * 1000L,

                    RecoveryEndsAt = recoveryDeadline,

                    PausedSeconds = stopwatch.IsRunning
                        ? null
                        : remainingSeconds
                };

                SessionService.Save(state);

                return true;
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is JsonException)
            {
                MessageBox.Show(
                    "Could not save the current session.\n\n"
                    + ex.Message,
                    "ColdBlocker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return false;
            }
        }

        // ==========================================
        // RESTORE PREVIOUS SESSION
        // ==========================================

        private void RestoreSession()
        {
            if (restorationAttempted)
            {
                return;
            }

            restorationAttempted = true;

            try
            {
                SessionState? state =
                    SessionService.Load();

                if (state == null)
                {
                    BlockingService.StopBlocking();

                    return;
                }

                long now = DateTimeOffset.UtcNow
                    .ToUnixTimeMilliseconds();

                if (!state.PausedSeconds.HasValue &&
                    (state.EndsAt <= now ||
                    (state.RecoveryEndsAt.HasValue &&
                     state.RecoveryEndsAt.Value <= now)))
                {
                    SessionService.Clear();

                    BlockingService.StopBlocking();

                    return;
                }

                int remainingSeconds =
                    state.PausedSeconds ??
                    (int)Math.Ceiling(
                        (state.EndsAt - now) / 1000.0
                    );

                remainingSeconds = Math.Clamp(
                    remainingSeconds,
                    1,
                    state.DurationSeconds
                );

                if (state.IsHardBlock)
                {
                    activeChallenge =
                        ChallengeService.LoadChallenge();
                }

                SessionDuration = state.DurationSeconds;

                sessionObjective = state.Objective;

                isHardBlock = state.IsHardBlock;

                restoredElapsedSeconds =
                    SessionDuration - remainingSeconds;

                sessionStarted = true;

                HoursInput.Text =
                    (SessionDuration / 3600).ToString();

                MinutesInput.Text =
                    ((SessionDuration % 3600) / 60)
                    .ToString();

                ObjectiveInput.Text = sessionObjective;

                HardMode.IsChecked = isHardBlock;

                SoftMode.IsChecked = !isHardBlock;

                SessionConfiguration.Visibility =
                    Visibility.Collapsed;

                ActiveObjective.Text =
                    sessionObjective;

                ActiveObjective.Visibility =
                    Visibility.Visible;
                if (state.RecoveryEndsAt.HasValue)
                {
                    long recoveryMilliseconds =
                        state.RecoveryEndsAt.Value - now;

                    recoveryAt =
                        SessionElapsed +
                        TimeSpan.FromMilliseconds(
                            recoveryMilliseconds
                        );

                    RecoveryButton.IsEnabled = false;

                    RecoveryCountdown.Visibility =
                        Visibility.Visible;
                }
                if (state.PausedSeconds.HasValue)
                {
                    BlockingService.StopBlocking();

                    StartButton.Content = "Resume";

                    StatusText.Text = "Paused";
                }
                else
                {
                    if (!SyncBlocking(true))
                    {
                        ResetTimer();

                        return;
                    }

                    stopwatch.Start();

                    timer.Start();

                    StartButton.Content = "Pause";

                    StatusText.Text = isHardBlock
                        ? "Locked"
                        : "Focusing";
                }



                UpdateModeControls();

                UpdateDisplay();

                if (recoveryAt.HasValue)
                {
                    UpdateRecoveryCountdown();
                }
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is InvalidDataException ||
                ex is UnauthorizedAccessException ||
                ex is JsonException ||
                ex is SqliteException)
            {
                ResetTimer();

                MessageBox.Show(
                    "The previous session could not be restored."
                    + "\n\n" + ex.Message
                    + "\n\nColdBlocker has returned to idle mode.",
                    "Session Recovery",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        // ==========================================
        // MODE-SPECIFIC INTERFACE CONTROLS
        // ==========================================

        private void UpdateModeControls()
        {
            bool locked =
                sessionStarted && isHardBlock;

            StartButton.Visibility = locked
                ? Visibility.Collapsed
                : Visibility.Visible;

            ResetButton.Visibility = locked
                ? Visibility.Collapsed
                : Visibility.Visible;

            HardBlockControls.Visibility = locked
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (Window.GetWindow(this)
                is MainWindow main)
            {
                main.Blocklists.IsEnabled = !locked;
            }
        }

        // ==========================================
        // START, PAUSE AND RESUME
        // ==========================================

        private void StartButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sessionStarted && isHardBlock)
            {
                return;
            }

            // Pause an existing Soft Block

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

                SaveCurrentSession();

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

                restoredElapsedSeconds = 0;

                sessionObjective =
                    ObjectiveInput.Text.Trim();
                    // Keep saved session objectives compatible
// with the session restoration limit.

if (sessionObjective.Length > 150)
{
    sessionObjective =
        sessionObjective.Substring(0, 150);
}

                if (string.IsNullOrWhiteSpace(
                    sessionObjective))
                {
                    sessionObjective = "Focus session";
                }

                isHardBlock =
                    HardMode.IsChecked == true;

                // Prepare Hard Block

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

            // Activate restrictions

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

            if (!SaveCurrentSession())
            {
                ResetTimer();

                return;
            }

            UpdateDisplay();
        }

        // ==========================================
        // TYPING CHALLENGE
        // ==========================================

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

            challengeWindow =
                new ChallengeWindow(activeChallenge);

            challengeWindow.Owner =
                Window.GetWindow(this);

            bool? completed =
                challengeWindow.ShowDialog();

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

        // ==========================================
        // EMERGENCY RECOVERY
        // ==========================================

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
                SessionElapsed + TimeSpan.FromHours(3);

            RecoveryButton.IsEnabled = false;

            RecoveryCountdown.Visibility =
                Visibility.Visible;

            if (!SaveCurrentSession())
{
    recoveryAt = null;

    RecoveryButton.IsEnabled = true;

    RecoveryCountdown.Visibility =
        Visibility.Collapsed;

    return;
}

// Communicate the earlier recovery deadline
// to the browser extension.

if (!SyncBlocking(true))
{
    MessageBox.Show(
        "Recovery was saved, but browser synchronization " +
        "failed. Check the browser extension.",
        "ColdBlocker",
        MessageBoxButton.OK,
        MessageBoxImage.Warning
    );
}

UpdateRecoveryCountdown();
        }

        private void UpdateRecoveryCountdown()
        {
            if (!recoveryAt.HasValue)
            {
                return;
            }

            TimeSpan remaining =
                recoveryAt.Value - SessionElapsed;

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

        // ==========================================
        // RESET BUTTON
        // ==========================================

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

        // ==========================================
        // TIMER TICK
        // ==========================================

        private void Timer_Tick(
            object? sender,
            EventArgs e)
        {
            UpdateDisplay();

            // Normal completion

            if (SessionElapsed.TotalSeconds >=
                SessionDuration)
            {
                CompleteSession();

                return;
            }

            // Emergency recovery

            if (isHardBlock && recoveryAt.HasValue)
            {
                UpdateRecoveryCountdown();

                if (!sessionStarted)
                {
                    return;
                }
            }

            // Desktop application restrictions

            ApplicationBlockerService
                .CheckForegroundWindow();
        }

        // ==========================================
        // UPDATE TIMER AND STATISTICS DISPLAY
        // ==========================================

        private void UpdateDisplay()
        {
            int elapsed = Math.Min(
                (int)SessionElapsed.TotalSeconds,
                SessionDuration
            );

            int remaining =
                SessionDuration - elapsed;

            int hours = remaining / 3600;

            int minutes =
                (remaining % 3600) / 60;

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

            long focusMinutes =
                (total % 3600) / 60;

            FocusTimeText.Text =
                $"{totalHours}h {focusMinutes:00}m";

            SessionCountText.Text =
                completedSessions.ToString();
        }

        // ==========================================
        // COMPLETE AND SAVE SESSION
        // ==========================================

        private void CompleteSession()
        {
            timer.Stop();

            stopwatch.Stop();

            try
            {
                DatabaseService.SaveFocusSession(
                    SessionDuration,
                    sessionObjective
                );

                completedSessions++;

                totalFocusSeconds += SessionDuration;

                ResetTimer(true);
                if (SettingsService.Current.PlayCompletionSound)
{
    System.Media.SystemSounds.Asterisk.Play();
}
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

        // ==========================================
        // RESET SESSION AND RELEASE RESTRICTIONS
        // ==========================================

        private void ResetTimer(bool completed = false)
        {
            timer.Stop();

            stopwatch.Reset();

            restoredElapsedSeconds = 0;

            SyncBlocking(false);

            sessionStarted = false;

            isHardBlock = false;

            activeChallenge = string.Empty;

            recoveryAt = null;

            try
            {
                SessionService.Clear();
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    "Could not clear the saved session.\n\n"
                    + ex.Message,
                    "ColdBlocker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }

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
            NotifyPomodoroEnded(completed);
        }

        // ==========================================
        // SYSTEM TRAY INTEGRATION - STEP 14
        // ==========================================

        public void EndSessionForExit()
        {
            ResetTimer();
        }
    }
}