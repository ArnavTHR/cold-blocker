
using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace ColdBlocker.Services
{
    public static class DatabaseService
    {
        private static readonly string FolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "ColdBlocker"
            );

        private static readonly string DatabasePath =
            Path.Combine(FolderPath, "coldblocker.db");

        private static readonly string ConnectionString =
            new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath
            }.ToString();

        public static void Initialize()
        {
            Directory.CreateDirectory(FolderPath);

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS FocusSessions
                (
                    Id INTEGER PRIMARY KEY,
                    DurationSeconds INTEGER NOT NULL
                        CHECK (DurationSeconds > 0),
                    CompletedAt TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );
                """;

            command.ExecuteNonQuery();
        }

        public static void SaveFocusSession(int durationSeconds)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO FocusSessions (DurationSeconds)
                VALUES ($duration);
                """;

            command.Parameters.AddWithValue(
                "$duration",
                durationSeconds
            );

            command.ExecuteNonQuery();
        }

        public static (long TotalSeconds, long SessionCount)
            GetFocusStatistics()
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    COALESCE(SUM(DurationSeconds), 0),
                    COUNT(*)
                FROM FocusSessions;
                """;

            using var reader = command.ExecuteReader();

            if (reader.Read())
            {
                long totalSeconds = reader.GetInt64(0);
                long sessionCount = reader.GetInt64(1);

                return (totalSeconds, sessionCount);
            }

            return (0, 0);
        }
    }
}
