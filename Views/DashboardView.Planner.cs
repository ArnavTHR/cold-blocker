using System.Windows;
using ColdBlocker.Models;

namespace ColdBlocker.Views
{
    public partial class DashboardView
    {
        public void StartPlannedSession(StudyTask task)
        {
            if (sessionStarted)
            {
                MessageBox.Show(
                    "A focus session is already active.",
                    "ColdBlocker",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                return;
            }

            int hours = task.DurationMinutes / 60;

            int minutes = task.DurationMinutes % 60;

            HoursInput.Text = hours.ToString();

            MinutesInput.Text = minutes.ToString();

            ObjectiveInput.Text =
                $"{task.Subject} - {task.Objective}";

            HardMode.IsChecked = task.IsHardBlock;

            SoftMode.IsChecked = !task.IsHardBlock;

            SessionDuration =
                task.DurationMinutes * 60;

            UpdateDisplay();

            StartButton_Click(
                StartButton,
                new RoutedEventArgs()
            );
        }
    }
}