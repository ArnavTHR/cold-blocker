using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace ColdBlocker.Views
{
    public partial class DashboardView : UserControl
    {
        private const int SessionDuration = 25 * 60;

        private readonly DispatcherTimer timer;

        private readonly Stopwatch stopwatch = new();

        private int completedSessions = 0;

        private int totalFocusSeconds = 0;

        public DashboardView()
        {
            InitializeComponent();

            timer = new DispatcherTimer();

            timer.Interval = TimeSpan.FromMilliseconds(250);

            timer.Tick += Timer_Tick;

            UpdateDisplay();
        }

        private void StartButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (stopwatch.IsRunning)
            {
                stopwatch.Stop();
                timer.Stop();

                StartButton.Content = "Resume";
                StatusText.Text = "Paused";

                UpdateDisplay();
            }
            else
            {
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
            }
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

            int total = totalFocusSeconds + elapsed;

            int hours = total / 3600;
            int focusMinutes = (total % 3600) / 60;

            FocusTimeText.Text =
                $"{hours}h {focusMinutes:00}m";

            SessionCountText.Text =
                completedSessions.ToString();
        }

        private void CompleteSession()
        {
            completedSessions++;

            totalFocusSeconds += SessionDuration;

            ResetTimer();

            MessageBox.Show(
                "Focus session completed!",
                "ColdBlocker",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }

        private void ResetTimer()
        {
            timer.Stop();
            stopwatch.Reset();

            StartButton.Content = "Start";
            StatusText.Text = "Idle";

            UpdateDisplay();
        }
    }
}