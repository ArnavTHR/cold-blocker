using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Data.Sqlite;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class StatisticsView : UserControl
    {
        public StatisticsView()
        {
            InitializeComponent();
        }

        public void LoadStatistics()
        {
            try
            {
                var daily =
                    DatabaseService.GetDailyFocusTime();

                var statistics =
                    DatabaseService.GetFocusStatistics();

                DateTime today = DateTime.Today;

                long todaySeconds =
                    daily.GetValueOrDefault(today);

                long monthSeconds = daily
                    .Where(entry =>
                        entry.Key.Year == today.Year &&
                        entry.Key.Month == today.Month)
                    .Sum(entry => entry.Value);

                long bestDay = daily.Count == 0
                    ? 0
                    : daily.Values.Max();

                TodayText.Text = FormatTime(todaySeconds);

                MonthText.Text = FormatTime(monthSeconds);

                TotalText.Text =
                    FormatTime(statistics.TotalSeconds);

                SessionsText.Text =
                    statistics.SessionCount.ToString();

                BestDayText.Text = FormatTime(bestDay);

                StreakText.Text =
                    $"{CalculateStreak(daily)} days";

                int goalMinutes =
                    SettingsService.Current.DailyGoalMinutes;

                double percentage =
                    todaySeconds * 100.0 /
                    (goalMinutes * 60);

                GoalProgress.Value =
                    Math.Min(100, percentage);

                GoalText.Text =
                    $"{FormatTime(todaySeconds)} / " +
                    $"{FormatTime(goalMinutes * 60)}" +
                    $"    ({percentage:0}%)";

                DrawWeeklyChart(daily);

                DrawHeatmap(daily);

                HistoryList.ItemsSource =
                    DatabaseService.GetRecentSessions();
            }
            catch (SqliteException ex)
            {
                MessageBox.Show(
                    "Unable to load statistics.\n\n" +
                    ex.Message,
                    "ColdBlocker"
                );
            }
        }

        private int CalculateStreak(
            Dictionary<DateTime, long> daily)
        {
            DateTime date = DateTime.Today;

            if (daily.GetValueOrDefault(date) == 0)
            {
                date = date.AddDays(-1);
            }

            int streak = 0;

            while (daily.GetValueOrDefault(date) > 0)
            {
                streak++;

                date = date.AddDays(-1);
            }

            return streak;
        }

        private void DrawWeeklyChart(
            Dictionary<DateTime, long> daily)
        {
            WeeklyChart.Children.Clear();

            DateTime today = DateTime.Today;

            long maximum = 60;

            for (int i = 6; i >= 0; i--)
            {
                long seconds =
                    daily.GetValueOrDefault(
                        today.AddDays(-i)
                    );

                maximum = Math.Max(maximum, seconds);
            }

            for (int i = 6; i >= 0; i--)
            {
                DateTime date = today.AddDays(-i);

                long seconds =
                    daily.GetValueOrDefault(date);

                double height =
                    seconds * 130.0 / maximum;

                StackPanel column = new()
                {
                    HorizontalAlignment =
                        HorizontalAlignment.Stretch,

                    VerticalAlignment =
                        VerticalAlignment.Bottom,

                    Margin = new Thickness(4)
                };

                TextBlock value = new()
                {
                    Text = $"{seconds / 60}m",

                    FontSize = 11,

                    Foreground =
                        (Brush)FindResource(
                            "SecondaryTextBrush"
                        ),

                    HorizontalAlignment =
                        HorizontalAlignment.Center,

                    Margin = new Thickness(0, 0, 0, 8)
                };

                Border bar = new()
                {
                    Height = Math.Max(3, height),

                    MaxWidth = 52,

                    CornerRadius = new CornerRadius(4),

                    Background = seconds == 0
                        ? CreateBrush("#262626")
                        : i == 0
                            ? CreateBrush("#A5D8FF")
                            : CreateBrush("#37627E"),

                    ToolTip =
                        $"{date:dd MMM yyyy}\n" +
                        FormatTime(seconds)
                };

                TextBlock label = new()
                {
                    Text = date.ToString("ddd"),

                    FontSize = 12,

                    HorizontalAlignment =
                        HorizontalAlignment.Center,

                    Margin = new Thickness(0, 10, 0, 0),

                    Foreground =
                        (Brush)FindResource(
                            "SecondaryTextBrush"
                        )
                };

                column.Children.Add(value);

                column.Children.Add(bar);

                column.Children.Add(label);

                WeeklyChart.Children.Add(column);
            }
        }

        private void DrawHeatmap(
            Dictionary<DateTime, long> daily)
        {
            HeatmapPanel.Children.Clear();

            DateTime today = DateTime.Today;

            int mondayOffset =
                ((int)today.DayOfWeek + 6) % 7;

            DateTime start = today
                .AddDays(-mondayOffset)
                .AddDays(-25 * 7);

            for (int week = 0; week < 26; week++)
            {
                StackPanel column = new();

                for (int day = 0; day < 7; day++)
                {
                    DateTime date =
                        start.AddDays(week * 7 + day);

                    long seconds =
                        daily.GetValueOrDefault(date);

                    string color = seconds switch
                    {
                        0 => "#222222",

                        < 1800 => "#163D2A",

                        < 3600 => "#206442",

                        < 7200 => "#2E925A",

                        < 14400 => "#48BE78",

                        _ => "#86EFAC"
                    };

                    Border square = new()
                    {
                        Width = 15,

                        Height = 15,

                        Margin = new Thickness(2),

                        CornerRadius =
                            new CornerRadius(3),

                        Background = date > today
                            ? Brushes.Transparent
                            : CreateBrush(color),

                        ToolTip = date > today
                            ? null
                            : $"{date:dd MMM yyyy}\n" +
                              FormatTime(seconds)
                    };

                    column.Children.Add(square);
                }

                HeatmapPanel.Children.Add(column);
            }
        }

        private static SolidColorBrush CreateBrush(
            string hex)
        {
            var brush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(hex)!
            );

            brush.Freeze();

            return brush;
        }

        private static string FormatTime(long seconds)
        {
            if (seconds < 60)
            {
                return $"{seconds}s";
            }

            long hours = seconds / 3600;

            long minutes = seconds % 3600 / 60;

            return $"{hours}h {minutes:00}m";
        }
    }
}