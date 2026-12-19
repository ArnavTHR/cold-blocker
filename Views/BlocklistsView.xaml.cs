using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Data.Sqlite;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class BlocklistsView : UserControl
    {
        public BlocklistsView()
        {
            InitializeComponent();

            LoadWebsites();
        }

        // Retrieve websites from SQLite
        private void LoadWebsites()
        {
            try
            {
                var websites =
                    DatabaseService.GetBlockedWebsites();

                WebsiteList.ItemsSource = websites;

                WebsiteCountText.Text =
                    $"WEBSITES ({websites.Count})";

                EmptyState.Visibility = websites.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (SqliteException ex)
            {
                ShowFeedback(
                    "Unable to load websites: " + ex.Message,
                    false
                );
            }
        }

        // Handle Add Website button
        private void AddWebsite_Click(
            object sender,
            RoutedEventArgs e)
        {
            AddWebsite();
        }

        // Handle Enter key
        private void WebsiteInput_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;

                AddWebsite();
            }
        }

        // Validate and save a website
        private void AddWebsite()
        {
            string? domain =
                WebsiteValidator.NormalizeDomain(
                    WebsiteInput.Text
                );

            if (domain == null)
            {
                ShowFeedback(
                    "Please enter a valid website.",
                    false
                );

                return;
            }

            try
            {
                bool added =
                    DatabaseService.AddWebsite(domain);

                if (!added)
                {
                    ShowFeedback(
                        "Website already exists.",
                        false
                    );

                    return;
                }

                WebsiteInput.Clear();

                WebsiteInput.Focus();

                ShowFeedback(
                    $"{domain} added successfully.",
                    true
                );

                LoadWebsites();
            }
            catch (SqliteException ex)
            {
                ShowFeedback(
                    "Unable to add website: " + ex.Message,
                    false
                );
            }
        }

        // Remove a website
        private void RemoveWebsite_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is Button button &&
                button.Tag is string domain)
            {
                try
                {
                    DatabaseService.RemoveWebsite(domain);

                    ShowFeedback(
                        $"{domain} removed.",
                        true
                    );

                    LoadWebsites();
                }
                catch (SqliteException ex)
                {
                    ShowFeedback(
                        "Unable to remove website: " + ex.Message,
                        false
                    );
                }
            }
        }

        // Display success or error messages
        private void ShowFeedback(
            string message,
            bool success)
        {
            FeedbackText.Text = message;

            FeedbackText.Foreground = (Brush)FindResource(
                success ? "SuccessBrush" : "DangerBrush"
            );
        }
        private void ManageApplications_Click(
    object sender,
    RoutedEventArgs e)
{
    ApplicationManagerWindow window = new()
    {
        Owner = Window.GetWindow(this)
    };

    window.ShowDialog();
}
    }
}