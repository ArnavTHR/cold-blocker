using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;
using ColdBlocker.Models;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class HabitsView : UserControl
    {
        private DateTime displayedDate = DateTime.Today;

        private readonly DispatcherTimer dateTimer;

        public HabitsView()
        {
            InitializeComponent();

            dateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(30)
            };

            dateTimer.Tick += (_, _) =>
            {
                if (displayedDate != DateTime.Today &&
                    IsVisible)
                {
                    LoadHabits();
                }
            };

            Loaded += (_, _) => dateTimer.Start();

            Unloaded += (_, _) => dateTimer.Stop();
        }

        public void LoadHabits()
        {
            try
            {
                var habits = DatabaseService.GetHabits();

                displayedDate = DateTime.Today;

                HabitList.ItemsSource = habits;

                int total = habits.Count;

                int completed = habits.Count(
                    habit => habit.CompletedToday
                );

                double percentage = total == 0
                    ? 0
                    : completed * 100.0 / total;

                HabitPercentage.Text =
                    $"{percentage:0}%";

                HabitSummary.Text =
                    $"{completed} of {total} habits completed";

                HabitProgress.Value = percentage;

                EmptyText.Visibility = total == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (SqliteException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void AddHabit_Click(
            object sender,
            RoutedEventArgs e)
        {
            AddHabit();
        }

        private void HabitInput_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddHabit();

                e.Handled = true;
            }
        }

        private void AddHabit()
        {
            string name = HabitInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(
                    "Enter a habit name.",
                    "ColdBlocker"
                );

                return;
            }

            try
            {
                bool added =
                    DatabaseService.AddHabit(name);

                if (!added)
                {
                    MessageBox.Show(
                        "This habit already exists.",
                        "ColdBlocker"
                    );

                    return;
                }

                HabitInput.Clear();

                LoadHabits();

                HabitInput.Focus();
            }
            catch (SqliteException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void HabitChecked_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not CheckBox checkbox ||
                checkbox.DataContext is not Habit habit)
            {
                return;
            }

            if (displayedDate != DateTime.Today)
            {
                LoadHabits();

                return;
            }

            try
            {
                DatabaseService.SetHabitCompletion(
                    habit.Id,
                    checkbox.IsChecked == true
                );
            }
            catch (SqliteException ex)
            {
                ShowDatabaseError(ex);
            }

            LoadHabits();
        }

        private void Archive_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button ||
                button.DataContext is not Habit habit)
            {
                return;
            }

            var answer = MessageBox.Show(
                $"Archive '{habit.Name}'?\n\n" +
                "Your completion history will be preserved.",
                "ColdBlocker",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                DatabaseService.ArchiveHabit(habit.Id);

                LoadHabits();
            }
            catch (SqliteException ex)
            {
                ShowDatabaseError(ex);
            }
        }

        private void ShowDatabaseError(SqliteException ex)
        {
            MessageBox.Show(
                "Unable to update habits.\n\n" +
                ex.Message,
                "ColdBlocker Database Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
        }
    }
}