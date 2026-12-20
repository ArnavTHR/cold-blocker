using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using ColdBlocker.Models;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class FocusSessionsView : UserControl
    {
        private readonly DispatcherTimer refreshTimer;

        public event Action? PlannerRequested;

        public event Action<StudyTask>? SessionRequested;

        public FocusSessionsView()
        {
            InitializeComponent();

            refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };

            refreshTimer.Tick += (_, _) =>
            {
                if (IsVisible)
                {
                    LoadSessions();
                }
            };

            Loaded += (_, _) => refreshTimer.Start();

            Unloaded += (_, _) => refreshTimer.Stop();
        }

        public void LoadSessions()
        {
            try
            {
                DateTime now = DateTime.Now;

                var tasks = DatabaseService
                    .GetStudyTasks(DateTime.Today, true)
                    .Where(task => !task.IsCompleted)
                    .OrderBy(task => task.ScheduledAt)
                    .ToList();

                var automatic =
                    DatabaseService.GetAutoStartTasks();

                var items = tasks
                    .Select(task => new ScheduledSessionItem
                    {
                        Task = task,

                        AutoStart =
                            automatic.Contains(task.Id)
                    })
                    .ToList();

                SessionList.ItemsSource = items;

                var upcoming = tasks
                    .Where(task => task.ScheduledAt >= now)
                    .ToList();

                UpcomingCount.Text =
                    $"{upcoming.Count} upcoming sessions";

                long totalMinutes = upcoming.Sum(
                    task => (long)task.DurationMinutes
                );

                UpcomingDuration.Text =
                    $"{totalMinutes / 60}h " +
                    $"{totalMinutes % 60:00}m planned focus time";

                var next = upcoming.FirstOrDefault();

                NextSessionText.Text = next == null
                    ? "No upcoming sessions."
                    : $"Next: {next.Subject} • " +
                      $"{next.ScheduledAt:dd MMM, hh:mm tt}";

                EmptyText.Visibility = items.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (SqliteException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "ColdBlocker Database Error"
                );
            }
        }

        private void OpenPlanner_Click(
            object sender,
            RoutedEventArgs e)
        {
            PlannerRequested?.Invoke();
        }

        private void StartNow_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.DataContext is ScheduledSessionItem item)
            {
                SessionRequested?.Invoke(item.Task);
            }
        }

        private void AutoStart_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not CheckBox checkbox ||
                checkbox.DataContext is not ScheduledSessionItem item)
            {
                return;
            }

            try
            {
                bool enabled = checkbox.IsChecked == true;

                if (enabled &&
                    item.Task.ScheduledAt <= DateTime.Now)
                {
                    MessageBox.Show(
                        "Choose a future time in Study Planner.",
                        "ColdBlocker"
                    );

                    return;
                }

                DatabaseService.SetAutoStart(
                    item.Task.Id,
                    item.Task.ScheduledAt,
                    enabled
                );
            }
            catch (SqliteException ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "ColdBlocker Database Error"
                );
            }
            finally
            {
                LoadSessions();
            }
        }
    }

    public class ScheduledSessionItem
    {
        public StudyTask Task { get; set; } = null!;

        public bool AutoStart { get; set; }

        public string Subject => Task.Subject;

        public string Objective => Task.Objective;

        public bool CanSchedule =>
            Task.ScheduledAt > DateTime.Now || AutoStart;

        public string ScheduleText =>
            $"{Task.ScheduledAt:ddd, dd MMM yyyy • hh:mm tt}" +
            $"    |    {Task.DurationMinutes} min";

        public string ModeText =>
            (Task.IsHardBlock ? "HARD BLOCK" : "SOFT BLOCK") +
            $"    |    {Task.Priority} priority";

        public string CountdownText
        {
            get
            {
                TimeSpan remaining =
                    Task.ScheduledAt - DateTime.Now;

                if (remaining.TotalSeconds <= 0)
                {
                    return "Scheduled time has passed";
                }

                if (remaining.TotalDays >= 1)
                {
                    return
                        $"Starts in {remaining.Days}d " +
                        $"{remaining.Hours}h";
                }

                if (remaining.TotalMinutes < 1)
                {
                    return "Starts in less than a minute";
                }

                return
                    $"Starts in {(int)remaining.TotalHours}h " +
                    $"{remaining.Minutes}m";
            }
        }
    }
}