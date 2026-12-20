using ColdBlocker.Services;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ColdBlocker.Views
{
    public partial class PomodoroView : UserControl
    {
        private DashboardView? dashboard;

        private readonly DispatcherTimer timer;

        private readonly Stopwatch breakWatch = new();

        private int focusMinutes = 25;
        private int shortBreakMinutes = 5;
        private int longBreakMinutes = 15;
        private int totalRounds = 4;

        private int completedRounds = 0;
        private int breakSeconds = 0;

        private bool cycleActive;
        public bool HasActiveCycle => cycleActive;
        private bool onBreak;
        private bool longBreak;

        private string objective = "Focused study";

        public PomodoroView()
        {
            InitializeComponent();

            timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };

            timer.Tick += Timer_Tick;
        }
        public void ApplyDefaultSettings()
{
    if (cycleActive || onBreak)
    {
        return;
    }

    var settings = SettingsService.Current;

    focusMinutes = settings.PomodoroMinutes;

    shortBreakMinutes = settings.ShortBreakMinutes;

    longBreakMinutes = settings.LongBreakMinutes;

    totalRounds = settings.PomodoroRounds;

    FocusInput.Text = focusMinutes.ToString();

    ShortBreakInput.Text =
        shortBreakMinutes.ToString();

    LongBreakInput.Text =
        longBreakMinutes.ToString();

    RoundsInput.Text = totalRounds.ToString();

    CycleProgress.Maximum = totalRounds;

    ResetCycle();
}
        public void ConnectDashboard(DashboardView view)
        {
            if (dashboard != null)
            {
                dashboard.PomodoroRoundEnded -=
                    OnRoundEnded;
            }

            dashboard = view;

            dashboard.PomodoroRoundEnded +=
                OnRoundEnded;
        }

        private bool ReadSettings()
        {
            if (
                !int.TryParse(
                    FocusInput.Text,
                    out int focus
                ) ||
                !int.TryParse(
                    ShortBreakInput.Text,
                    out int shortBreak
                ) ||
                !int.TryParse(
                    LongBreakInput.Text,
                    out int longRest
                ) ||
                !int.TryParse(
                    RoundsInput.Text,
                    out int rounds
                ) ||
                focus < 1 || focus > 180 ||
                shortBreak < 1 || shortBreak > 60 ||
                longRest < 1 || longRest > 120 ||
                rounds < 1 || rounds > 20
            )
            {
                MessageBox.Show(
                    "Enter valid settings.\n\n" +
                    "Focus: 1–180 minutes\n" +
                    "Short break: 1–60 minutes\n" +
                    "Long break: 1–120 minutes\n" +
                    "Rounds: 1–20",
                    "ColdBlocker"
                );

                return false;
            }

            focusMinutes = focus;
            shortBreakMinutes = shortBreak;
            longBreakMinutes = longRest;
            totalRounds = rounds;

            objective = PomodoroObjective.Text.Trim();

            if (string.IsNullOrWhiteSpace(objective))
            {
                objective = "Focused study";
            }

            return true;
        }

        private void Start_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dashboard == null)
            {
                return;
            }

            if (dashboard.HasActiveSession)
            {
                MessageBox.Show(
                    "A focus session is already active.",
                    "ColdBlocker"
                );

                return;
            }

            if (onBreak)
            {
                return;
            }

            if (!cycleActive)
            {
                if (!ReadSettings())
                {
                    return;
                }

                completedRounds = 0;
            }

            bool started =
                dashboard.StartPomodoroRound(
                    focusMinutes,
                    objective
                );

            if (!started)
            {
                return;
            }

            cycleActive = true;

            ConfigurationPanel.IsEnabled = false;

            PomodoroStartButton.IsEnabled = false;

            PhaseText.Text = "FOCUS SESSION";

            RoundText.Text =
                $"Round {completedRounds + 1} of {totalRounds}";

            CycleProgress.Maximum = totalRounds;

            CycleProgress.Value = completedRounds;

            DisplayTime(focusMinutes * 60);

            timer.Start();
        }

        private void OnRoundEnded(bool completed)
        {
            if (!completed)
            {
                ResetCycle();

                return;
            }

            completedRounds++;

            CycleProgress.Value = completedRounds;

            longBreak = completedRounds >= totalRounds;

            breakSeconds = (
                longBreak
                    ? longBreakMinutes
                    : shortBreakMinutes
            ) * 60;

            onBreak = true;

            PhaseText.Text = longBreak
                ? "LONG BREAK"
                : "SHORT BREAK";

            RoundText.Text =
                $"{completedRounds} of {totalRounds} rounds completed";

            PomodoroStartButton.IsEnabled = false;

            breakWatch.Restart();

            DisplayTime(breakSeconds);

            timer.Start();
        }

        private void Timer_Tick(
            object? sender,
            EventArgs e)
        {
            if (onBreak)
            {
                int remaining = Math.Max(
                    0,
                    breakSeconds -
                    (int)breakWatch.Elapsed.TotalSeconds
                );

                DisplayTime(remaining);

                if (remaining == 0)
                {
                    FinishBreak();
                }

                return;
            }

            if (dashboard?.IsPomodoroRunning == true)
            {
                DisplayTime(
                    dashboard.PomodoroRemainingSeconds
                );

                PhaseText.Text =
                    dashboard.IsPomodoroPaused
                        ? "PAUSED"
                        : "FOCUS SESSION";
            }
        }

        private void FinishBreak()
        {
            timer.Stop();

            breakWatch.Reset();

            onBreak = false;

            PomodoroStartButton.IsEnabled = true;

            if (longBreak)
            {
                cycleActive = false;

                ConfigurationPanel.IsEnabled = true;

                PhaseText.Text = "CYCLE COMPLETED";

                PomodoroStartButton.Content =
                    "New Pomodoro";

                RoundText.Text =
                    $"{totalRounds} rounds completed";

                DisplayTime(0);

                return;
            }

            PhaseText.Text = "READY FOR NEXT ROUND";

            RoundText.Text =
                $"Round {completedRounds + 1} of {totalRounds}";

            PomodoroStartButton.Content =
                "Start Next Round";

            DisplayTime(focusMinutes * 60);
        }

        private void Reset_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (dashboard?.IsPomodoroRunning == true)
            {
                dashboard.CancelPomodoroRound();

                return;
            }

            ResetCycle();
        }

        private void ResetCycle()
        {
            timer.Stop();

            breakWatch.Reset();

            cycleActive = false;

            onBreak = false;

            longBreak = false;

            completedRounds = 0;

            ConfigurationPanel.IsEnabled = true;

            PomodoroStartButton.IsEnabled = true;

            PomodoroStartButton.Content =
                "Start Pomodoro";

            PhaseText.Text = "READY TO FOCUS";

            RoundText.Text =
                $"Round 1 of {totalRounds}";

            CycleProgress.Value = 0;

            DisplayTime(focusMinutes * 60);
        }

        private void DisplayTime(int seconds)
        {
            CountdownText.Text =
                $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}