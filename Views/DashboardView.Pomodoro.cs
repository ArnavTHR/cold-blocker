using System;
using System.Windows;

namespace ColdBlocker.Views
{
    public partial class DashboardView
    {
        private bool isPomodoroSession;

        public event Action<bool>? PomodoroRoundEnded;

        public bool IsPomodoroRunning =>
            isPomodoroSession && sessionStarted;

        public int PomodoroRemainingSeconds =>
            Math.Max(
                0,
                SessionDuration -
                (int)SessionElapsed.TotalSeconds
            );

        public bool IsPomodoroPaused =>
            IsPomodoroRunning && !stopwatch.IsRunning;

        public bool StartPomodoroRound(
            int minutes,
            string objective)
        {
            if (sessionStarted)
            {
                return false;
            }

            HoursInput.Text =
                (minutes / 60).ToString();

            MinutesInput.Text =
                (minutes % 60).ToString();

            ObjectiveInput.Text = objective;

            SoftMode.IsChecked = true;

            HardMode.IsChecked = false;

            SessionDuration = minutes * 60;

            UpdateDisplay();

            StartButton_Click(
                StartButton,
                new RoutedEventArgs()
            );

            if (!sessionStarted || isHardBlock)
            {
                return false;
            }

            isPomodoroSession = true;

            return true;
        }

        public void CancelPomodoroRound()
        {
            if (IsPomodoroRunning && !isHardBlock)
            {
                ResetTimer();
            }
        }

        private void NotifyPomodoroEnded(bool completed)
        {
            if (!isPomodoroSession)
            {
                return;
            }

            isPomodoroSession = false;

            PomodoroRoundEnded?.Invoke(completed);
        }
    }
}