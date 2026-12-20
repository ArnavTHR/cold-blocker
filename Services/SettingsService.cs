using System;
using System.IO;
using System.Text.Json;

namespace ColdBlocker.Services
{
    public class AppSettings
    {
        public int DailyGoalMinutes { get; set; } = 240;

        public int DefaultFocusMinutes { get; set; } = 25;

        public int PomodoroMinutes { get; set; } = 25;

        public int ShortBreakMinutes { get; set; } = 5;

        public int LongBreakMinutes { get; set; } = 15;

        public int PomodoroRounds { get; set; } = 4;

        public bool PlayCompletionSound { get; set; } = true;
    }

    public static class SettingsService
    {
        private static readonly string FolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "ColdBlocker"
            );

        private static readonly string SettingsPath =
            Path.Combine(FolderPath, "settings.json");

        public static AppSettings Current { get; private set; }
            = new();

        public static void Load()
        {
            try
            {
                if (!File.Exists(SettingsPath))
                {
                    Current = new AppSettings();

                    return;
                }

                string json = File.ReadAllText(SettingsPath);

                var settings =
                    JsonSerializer.Deserialize<AppSettings>(json)
                    ?? new AppSettings();

                Validate(settings);

                Current = settings;
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is JsonException)
            {
                Current = new AppSettings();
            }
        }

        public static void Save(AppSettings settings)
        {
            Validate(settings);

            Directory.CreateDirectory(FolderPath);

            string json = JsonSerializer.Serialize(
                settings,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }
            );

            string temporaryPath = SettingsPath + ".tmp";

            File.WriteAllText(temporaryPath, json);

            File.Move(
                temporaryPath,
                SettingsPath,
                true
            );

            Current = settings;
        }

        private static void Validate(AppSettings settings)
        {
            settings.DailyGoalMinutes = Math.Clamp(
                settings.DailyGoalMinutes, 1, 1440
            );

            settings.DefaultFocusMinutes = Math.Clamp(
                settings.DefaultFocusMinutes, 1, 1440
            );

            settings.PomodoroMinutes = Math.Clamp(
                settings.PomodoroMinutes, 1, 180
            );

            settings.ShortBreakMinutes = Math.Clamp(
                settings.ShortBreakMinutes, 1, 60
            );

            settings.LongBreakMinutes = Math.Clamp(
                settings.LongBreakMinutes, 1, 120
            );

            settings.PomodoroRounds = Math.Clamp(
                settings.PomodoroRounds, 1, 20
            );
        }
    }
}