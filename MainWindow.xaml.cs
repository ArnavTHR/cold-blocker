using System.Windows;
using System.Windows.Controls;
using ColdBlocker.Models;

namespace ColdBlocker
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            InitializeTrayIcon();

            Pomodoro.ConnectDashboard(Dashboard);

            // STEP 19.7 — CHANGE 1
            // Apply saved preferences when ColdBlocker starts.
            // You already added this correctly.

            Dashboard.ApplyDefaultSettings();

            Pomodoro.ApplyDefaultSettings();

            // Automatically update Dashboard and Pomodoro
            // whenever the user saves new settings.

            Settings.SettingsSaved += () =>
            {
                Dashboard.ApplyDefaultSettings();

                Pomodoro.ApplyDefaultSettings();
            };

            // END OF CHANGE 1
        }

        private void Navigation_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is RadioButton button)
            {
                string pageName =
                    button.Content?.ToString()
                    ?? "Dashboard";

                NavigateTo(pageName);
            }
        }

        // ==========================================
        // CENTRALIZED NAVIGATION
        // ==========================================

        private void NavigateTo(string pageName)
        {
            PageTitle.Text = pageName;

            Dashboard.Visibility =
                pageName == "Dashboard"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            Blocklists.Visibility =
                pageName == "Blocklists"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            Planner.Visibility =
                pageName == "Study Planner"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            Pomodoro.Visibility =
                pageName == "Pomodoro"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            Habits.Visibility =
                pageName == "Habits"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            // STEP 19.7 — CHANGE 2
            // Show Statistics only when selected.
            // Hide it when another page is selected.

            Statistics.Visibility =
                pageName == "Statistics"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            // Show Settings only when selected.

            Settings.Visibility =
                pageName == "Settings"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            // END OF CHANGE 2

            if (pageName == "Habits")
            {
                Habits.LoadHabits();
            }

            if (pageName == "Study Planner")
            {
                Planner.LoadTasks();
            }

            // STEP 19.7 — CHANGE 3
            // Refresh statistics whenever the page opens.

            if (pageName == "Statistics")
            {
                Statistics.LoadStatistics();
            }

            // Load saved preferences whenever Settings opens.

            if (pageName == "Settings")
            {
                Settings.LoadSettings();
            }

            // END OF CHANGE 3

            PageDescription.Text = pageName switch
            {
                "Dashboard" =>
                    "Ready to focus.",

                "Focus Sessions" =>
                    "Create and manage your focus sessions.",

                "Blocklists" =>
                    "Choose websites and applications to block.",

                "Study Planner" =>
                    "Plan your study schedule and tasks.",

                "Pomodoro" =>
                    "Work in focused intervals.",

                "Habits" =>
                    "Build consistency through daily habits.",

                "Statistics" =>
                    "Track your productivity and progress.",

                "Settings" =>
                    "Configure ColdBlocker preferences.",

                _ => "Ready to focus."
            };
        }

        // ==========================================
        // LAUNCH A PLANNED SESSION
        // ==========================================

        public void OpenPlannerTask(StudyTask task)
        {
            if (Dashboard.HasActiveSession)
            {
                return;
            }

            DashboardNavigation.IsChecked = true;

            NavigateTo("Dashboard");

            Dashboard.StartPlannedSession(task);
        }
    }
}