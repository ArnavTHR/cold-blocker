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
            Pomodoro.Visibility = pageName == "Pomodoro"
    ? Visibility.Visible
    : Visibility.Collapsed;

Habits.Visibility = pageName == "Habits"
    ? Visibility.Visible
    : Visibility.Collapsed;

if (pageName == "Habits")
{
    Habits.LoadHabits();
}

            if (pageName == "Study Planner")
            {
                Planner.LoadTasks();
            }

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