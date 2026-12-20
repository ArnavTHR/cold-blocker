
using ColdBlocker.Models;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace ColdBlocker.Services
{
    public static partial class DatabaseService
    {

        private static void EnsureObjectiveColumn(
    SqliteConnection connection)
{
    using var check = connection.CreateCommand();

    check.CommandText = """
        SELECT COUNT(*)
        FROM pragma_table_info('FocusSessions')
        WHERE name = 'Objective' COLLATE NOCASE;
        """;

    long count = Convert.ToInt64(
        check.ExecuteScalar()
    );

    if (count == 0)
    {
        using var alter = connection.CreateCommand();

        alter.CommandText = """
            ALTER TABLE FocusSessions
            ADD COLUMN Objective TEXT NOT NULL
            DEFAULT 'Focus session';
            """;

        alter.ExecuteNonQuery();
    }
}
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
        DataSource = DatabasePath,

        ForeignKeys = true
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
                        DEFAULT CURRENT_TIMESTAMP,
                    Objective TEXT NOT NULL
                        DEFAULT 'Focus session'
                );

                CREATE TABLE IF NOT EXISTS BlockedWebsites
                (
                    Id INTEGER PRIMARY KEY,
                    Domain TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    CreatedAt TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS BlockedApplications
                (
                    Id INTEGER PRIMARY KEY,
                    AppName TEXT NOT NULL,
                    ExecutablePath TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    CreatedAt TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS StudyTasks
                (
                    Id INTEGER PRIMARY KEY,
                    Subject TEXT NOT NULL,
                    Objective TEXT NOT NULL,
                    ScheduledAt TEXT NOT NULL,

                    DurationMinutes INTEGER NOT NULL
                        CHECK (DurationMinutes BETWEEN 1 AND 1440),

                    Priority TEXT NOT NULL
                        CHECK (Priority IN ('Low', 'Medium', 'High')),

                    IsHardBlock INTEGER NOT NULL DEFAULT 0
                        CHECK (IsHardBlock IN (0, 1)),

                    IsCompleted INTEGER NOT NULL DEFAULT 0
                        CHECK (IsCompleted IN (0, 1)),

                    CreatedAt TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );

                CREATE INDEX IF NOT EXISTS
                    IX_StudyTasks_ScheduledAt
                    ON StudyTasks(ScheduledAt);
                """;

            command.ExecuteNonQuery();

            EnsureObjectiveColumn(connection);
            InitializeHabits();
            InitializeScheduling();
        }
        public static void SaveFocusSession(
    int durationSeconds,
    string objective = "Focus session")
{
    using var connection =
        new SqliteConnection(ConnectionString);

    connection.Open();

    using var command = connection.CreateCommand();

    command.CommandText = """
        INSERT INTO FocusSessions
        (DurationSeconds, Objective)
        VALUES ($duration, $objective);
        """;

    command.Parameters.AddWithValue(
        "$duration",
        durationSeconds
    );

    command.Parameters.AddWithValue(
        "$objective",
        objective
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

        public static bool AddWebsite(string domain)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO BlockedWebsites (Domain)
                VALUES ($domain)
                ON CONFLICT(Domain) DO NOTHING;
                """;

            command.Parameters.AddWithValue(
                "$domain",
                domain
            );

            return command.ExecuteNonQuery() > 0;
        }

        public static List<string> GetBlockedWebsites()
        {
            List<string> websites = new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT Domain
                FROM BlockedWebsites
                ORDER BY Domain ASC;
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                websites.Add(reader.GetString(0));
            }

            return websites;
        }

        public static void RemoveWebsite(string domain)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM BlockedWebsites
                WHERE Domain = $domain;
                """;

            command.Parameters.AddWithValue(
                "$domain",
                domain
            );

            command.ExecuteNonQuery();
        }

        public static bool AddApplication(BlockedApplication app)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO BlockedApplications
                (AppName, ExecutablePath)
                VALUES ($name, $path)
                ON CONFLICT(ExecutablePath) DO NOTHING;
                """;

            command.Parameters.AddWithValue(
                "$name",
                app.AppName
            );

            command.Parameters.AddWithValue(
                "$path",
                app.ExecutablePath
            );

            return command.ExecuteNonQuery() > 0;
        }

        public static List<BlockedApplication> GetBlockedApplications()
        {
            List<BlockedApplication> applications = new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT Id, AppName, ExecutablePath
                FROM BlockedApplications
                ORDER BY AppName COLLATE NOCASE;
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                applications.Add(
                    new BlockedApplication
                    {
                        Id = reader.GetInt64(0),
                        AppName = reader.GetString(1),
                        ExecutablePath = reader.GetString(2)
                    }
                );
            }

            return applications;
        }

        public static void RemoveApplication(long id)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                DELETE FROM BlockedApplications
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue("$id", id);

            command.ExecuteNonQuery();
        }
    }
}
