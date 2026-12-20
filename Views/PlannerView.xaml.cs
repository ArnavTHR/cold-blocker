using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using Microsoft.Data.Sqlite;
using ColdBlocker.Models;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class PlannerView : UserControl
    {
        private DateTime selectedDate = DateTime.Today;

        private bool pendingOnly = false;

        public PlannerView()
        {
            InitializeComponent();

            TaskDate.SelectedDate = DateTime.Today;

            Loaded += (_, _) => LoadTasks();
        }

        // ==========================================
        // LOAD TASKS
        // ==========================================

        public void LoadTasks()
        {
            try
            {
                var tasks = DatabaseService.GetStudyTasks(
                    selectedDate,
                    pendingOnly
                );

                TaskList.ItemsSource = tasks;

                int completed =
                    tasks.Count(task => task.IsCompleted);

                int totalMinutes =
                    tasks.Sum(task => task.DurationMinutes);

                int hours = totalMinutes / 60;

                int minutes = totalMinutes % 60;

                ScheduleHeading.Text = pendingOnly
                    ? "All pending tasks"
                    : selectedDate.Date == DateTime.Today
                        ? "Today's schedule"
                        : selectedDate.ToString("dd MMM yyyy");

                TaskSummary.Text =
                    $"{completed}/{tasks.Count} completed" +
                    $"  •  {hours}h {minutes:00}m planned";

                TaskProgress.Value = tasks.Count == 0
                    ? 0
                    : completed * 100.0 / tasks.Count;

                EmptyState.Visibility =
                    tasks.Count == 0
                        ? Visibility.Visible
                        : Visibility.Collapsed;
            }
            catch (SqliteException ex)
            {
                ShowFeedback(ex.Message, false);
            }
        }

        // ==========================================
        // ADD TASK
        // ==========================================

        private void AddTask_Click(
            object sender,
            RoutedEventArgs e)
        {
            string subject = SubjectInput.Text.Trim();

            string objective =
                TaskObjectiveInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(subject) ||
                string.IsNullOrWhiteSpace(objective))
            {
                ShowFeedback(
                    "Enter both subject and objective.",
                    false
                );

                return;
            }

            if (!TaskDate.SelectedDate.HasValue)
            {
                ShowFeedback(
                    "Select a valid date.",
                    false
                );

                return;
            }

            if (!TimeSpan.TryParseExact(
                TimeInput.Text.Trim(),
                @"hh\:mm",
                CultureInfo.InvariantCulture,
                out TimeSpan time))
            {
                ShowFeedback(
                    "Use 24-hour time, e.g. 09:30 or 17:45.",
                    false
                );

                return;
            }

            if (!int.TryParse(
                DurationInput.Text,
                out int duration) ||
                duration < 1 ||
                duration > 1440)
            {
                ShowFeedback(
                    "Duration must be between 1 and 1440 minutes.",
                    false
                );

                return;
            }

            string priority =
                (PriorityInput.SelectedItem as ComboBoxItem)?
                .Content?.ToString() ?? "Medium";

            DateTime scheduledAt =
                TaskDate.SelectedDate.Value.Date.Add(time);

            StudyTask task = new()
            {
                Subject = subject,

                Objective = objective,

                ScheduledAt = scheduledAt,

                DurationMinutes = duration,

                Priority = priority,

                IsHardBlock = ModeInput.SelectedIndex == 1
            };

            try
            {
                DatabaseService.AddStudyTask(task);

                selectedDate = scheduledAt.Date;

                pendingOnly = false;

                TaskObjectiveInput.Clear();

                LoadTasks();

                ShowFeedback(
                    "Study task added successfully.",
                    true
                );
            }
            catch (SqliteException ex)
            {
                ShowFeedback(ex.Message, false);
            }
        }

        // ==========================================
        // COMPLETE TASK
        // ==========================================

        private void CompleteTask_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox &&
                checkBox.Tag is StudyTask task)
            {
                try
                {
                    DatabaseService.SetTaskCompleted(
                        task.Id,
                        checkBox.IsChecked == true
                    );

                    LoadTasks();
                }
                catch (SqliteException ex)
                {
                    checkBox.IsChecked = task.IsCompleted;

                    ShowFeedback(ex.Message, false);
                }
            }
        }

        // ==========================================
        // DELETE TASK
        // ==========================================

        private void DeleteTask_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.Tag is not StudyTask task)
            {
                return;
            }

            var confirmation = MessageBox.Show(
                $"Delete this study task?\n\n{task.Subject}\n" +
                task.Objective,
                "Delete Task",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No
            );

            if (confirmation != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                DatabaseService.DeleteStudyTask(task.Id);

                LoadTasks();

                ShowFeedback(
                    "Task deleted.",
                    true
                );
            }
            catch (SqliteException ex)
            {
                ShowFeedback(ex.Message, false);
            }
        }

        // ==========================================
        // START FOCUS SESSION
        // ==========================================

        private void StartTask_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is StudyTask task &&
                Window.GetWindow(this) is MainWindow main)
            {
                if (main.Dashboard.HasActiveSession)
                {
                    ShowFeedback(
                        "Finish your current focus session first.",
                        false
                    );

                    return;
                }

                main.OpenPlannerTask(task);
            }
        }

        // ==========================================
        // DATE NAVIGATION
        // ==========================================

        private void PreviousDay_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedDate.Date == DateTime.MinValue.Date)
            {
                return;
            }

            selectedDate = selectedDate.AddDays(-1);

            TaskDate.SelectedDate = selectedDate;

            pendingOnly = false;

            LoadTasks();
        }

        private void NextDay_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (selectedDate.Date >=
                DateTime.MaxValue.Date.AddDays(-1))
            {
                return;
            }

            selectedDate = selectedDate.AddDays(1);

            TaskDate.SelectedDate = selectedDate;

            pendingOnly = false;

            LoadTasks();
        }

        private void Today_Click(
            object sender,
            RoutedEventArgs e)
        {
            selectedDate = DateTime.Today;

            TaskDate.SelectedDate = selectedDate;

            pendingOnly = false;

            LoadTasks();
        }

        private void Pending_Click(
            object sender,
            RoutedEventArgs e)
        {
            pendingOnly = true;

            LoadTasks();
        }

        // ==========================================
        // FEEDBACK
        // ==========================================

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