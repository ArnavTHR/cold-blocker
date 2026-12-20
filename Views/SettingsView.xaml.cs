using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ColdBlocker.Services;

namespace ColdBlocker.Views
{
    public partial class SettingsView : UserControl
    {
        public event Action? SettingsSaved;

        public SettingsView()
        {
            InitializeComponent();

            LoadSettings();
        }

        public void LoadSettings()
        {
            FillInputs(SettingsService.Current);

            SaveStatus.Text = "";
        }

        private void FillInputs(AppSettings settings)
        {
            DailyGoalInput.Text =
                settings.DailyGoalMinutes.ToString();

            DefaultFocusInput.Text =
                settings.DefaultFocusMinutes.ToString();

            PomodoroDurationInput.Text =
                settings.PomodoroMinutes.ToString();

            ShortBreakInput.Text =
                settings.ShortBreakMinutes.ToString();

            LongBreakInput.Text =
                settings.LongBreakMinutes.ToString();

            RoundsInput.Text =
                settings.PomodoroRounds.ToString();

            SoundEnabled.IsChecked =
                settings.PlayCompletionSound;
        }

        private void Save_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (
                !int.TryParse(
                    DailyGoalInput.Text, out int goal
                ) ||
                !int.TryParse(
                    DefaultFocusInput.Text, out int focus
                ) ||
                !int.TryParse(
                    PomodoroDurationInput.Text, out int pomodoro
                ) ||
                !int.TryParse(
                    ShortBreakInput.Text, out int shortBreak
                ) ||
                !int.TryParse(
                    LongBreakInput.Text, out int longBreak
                ) ||
                !int.TryParse(
                    RoundsInput.Text, out int rounds
                ) ||
                goal < 1 || goal > 1440 ||
                focus < 1 || focus > 1440 ||
                pomodoro < 1 || pomodoro > 180 ||
                shortBreak < 1 || shortBreak > 60 ||
                longBreak < 1 || longBreak > 120 ||
                rounds < 1 || rounds > 20
            )
            {
                MessageBox.Show(
                    "Please enter valid values.\n\n" +
                    "Daily goal: 1–1440 minutes\n" +
                    "Default focus: 1–1440 minutes\n" +
                    "Pomodoro: 1–180 minutes\n" +
                    "Short break: 1–60 minutes\n" +
                    "Long break: 1–120 minutes\n" +
                    "Rounds: 1–20",
                    "ColdBlocker"
                );

                return;
            }

            AppSettings settings = new()
            {
                DailyGoalMinutes = goal,

                DefaultFocusMinutes = focus,

                PomodoroMinutes = pomodoro,

                ShortBreakMinutes = shortBreak,

                LongBreakMinutes = longBreak,

                PomodoroRounds = rounds,

                PlayCompletionSound =
                    SoundEnabled.IsChecked == true
            };

            SaveSettings(settings);
        }

        private void SaveSettings(AppSettings settings)
        {
            try
            {
                SettingsService.Save(settings);

                FillInputs(settings);

                SettingsSaved?.Invoke();

                SaveStatus.Text =
                    "Settings saved successfully.";
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    "Unable to save settings.\n\n" +
                    ex.Message,
                    "ColdBlocker"
                );
            }
        }

        private void Reset_Click(
            object sender,
            RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Restore default preferences?\n\n" +
                "Your sessions, habits and blocklists " +
                "will be preserved.",
                "ColdBlocker",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                SaveSettings(new AppSettings());
            }
        }

        private void OpenFolder_Click(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData
                    ),
                    "ColdBlocker"
                );

                Directory.CreateDirectory(folder);

                Process.Start(
                    new ProcessStartInfo
                    {
                        FileName = folder,

                        UseShellExecute = true
                    }
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "ColdBlocker"
                );
            }
        }
    }
}