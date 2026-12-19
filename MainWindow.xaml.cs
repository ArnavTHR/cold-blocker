using System.Windows;
using System.Windows.Controls;

namespace ColdBlocker
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Navigation_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is RadioButton button)
            {
                string pageName =
                    button.Content?.ToString() ?? "Dashboard";

                PageTitle.Text = pageName;
                Dashboard.Visibility = pageName == "Dashboard"
    ? Visibility.Visible
    : Visibility.Collapsed;
                Blocklists.Visibility = pageName == "Blocklists"
                ? Visibility.Visible
                : Visibility.Collapsed;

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
        }
    }
}