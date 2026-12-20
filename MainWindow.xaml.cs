using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using ColdBlocker.Models;
using ColdBlocker.Services;

namespace ColdBlocker
{
    public partial class MainWindow : Window
    {
        // STEP 20 — Scheduling engine

        private readonly SchedulerService scheduler = new();

        public MainWindow()
        {
            InitializeComponent();

            InitializeTrayIcon();

            Pomodoro.ConnectDashboard(Dashboard);

            Dashboard.ApplyDefaultSettings();

            Pomodoro.ApplyDefaultSettings();

            Settings.SettingsSaved += () =>
            {
                Dashboard.ApplyDefaultSettings();

                Pomodoro.ApplyDefaultSettings();
            };

            // STEP 20 — Connect Focus Sessions to Planner

            FocusSessions.PlannerRequested += () =>
            {
                PlannerNavigation.IsChecked = true;

                NavigateTo("Study Planner");
            };

            FocusSessions.SessionRequested +=
                OpenPlannerTask;

            // STEP 20 — Prevent overlapping sessions

            scheduler.CanStartSession = () =>
                !Dashboard.HasActiveSession &&
                !Pomodoro.HasActiveCycle;

            // STEP 20 — Handle scheduled sessions

            scheduler.SessionDue += StartScheduledSession;

            // Start monitoring after the window loads

            Loaded += (_, _) => scheduler.Start();

            Closed += (_, _) => scheduler.Stop();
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

            Statistics.Visibility =
                pageName == "Statistics"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            Settings.Visibility =
                pageName == "Settings"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            // STEP 20 — Focus Sessions visibility

            FocusSessions.Visibility =
                pageName == "Focus Sessions"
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

            if (pageName == "Statistics")
            {
                Statistics.LoadStatistics();
            }

            if (pageName == "Settings")
            {
                Settings.LoadSettings();
            }

            // STEP 20 — Refresh scheduled sessions

            if (pageName == "Focus Sessions")
            {
                FocusSessions.LoadSessions();
            }

            PageDescription.Text = pageName switch
            {
                "Dashboard" =>
                    "Ready to focus.",

                "Focus Sessions" =>
                    "Manage upcoming sessions and automatic schedules.",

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
            // STEP 20 — Prevent overlapping sessions

            if (Dashboard.HasActiveSession ||
                Pomodoro.HasActiveCycle)
            {
                MessageBox.Show(
                    "A focus session or Pomodoro cycle " +
                    "is already active.",
                    "ColdBlocker"
                );

                return;
            }

            DashboardNavigation.IsChecked = true;

            NavigateTo("Dashboard");

            Dashboard.StartPlannedSession(task);

            // STEP 20 — Prevent automatic duplicate starts

            if (Dashboard.HasActiveSession)
            {
                try
                {
                    DatabaseService.MarkScheduleTriggered(
                        task.Id
                    );
                }
                catch (SqliteException ex)
                {
                    MessageBox.Show(
                        "Session started, but its schedule " +
                        "could not be updated.\n\n" +
                        ex.Message,
                        "ColdBlocker"
                    );
                }
            }
        }

        // ==========================================
        // STEP 20 — AUTOMATIC SCHEDULING
        // ==========================================

        private void StartScheduledSession(StudyTask task)
        {
            if (Dashboard.HasActiveSession ||
                Pomodoro.HasActiveCycle)
            {
                return;
            }

            // Bring ColdBlocker back from the tray
            // so the user can see the scheduled session.

            Show();

            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Activate();

            // Existing Dashboard logic handles
            // Hard Block confirmation.

            OpenPlannerTask(task);
        }
    }
}