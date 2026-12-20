using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace ColdBlocker.Services
{
    public static partial class DatabaseService
    {
        public static void InitializeScheduling()
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS ScheduledSessions
                (
                    TaskId INTEGER PRIMARY KEY,

                    ScheduledAt TEXT NOT NULL,

                    AutoStart INTEGER NOT NULL DEFAULT 0
                        CHECK (AutoStart IN (0, 1)),

                    Triggered INTEGER NOT NULL DEFAULT 0
                        CHECK (Triggered IN (0, 1)),

                    FOREIGN KEY (TaskId)
                        REFERENCES StudyTasks(Id)
                        ON DELETE CASCADE
                );
                """;

            command.ExecuteNonQuery();
        }

        public static void SetAutoStart(
            long taskId,
            DateTime scheduledAt,
            bool enabled)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO ScheduledSessions
                (TaskId, ScheduledAt, AutoStart, Triggered)

                VALUES ($id, $time, $enabled, 0)

                ON CONFLICT(TaskId) DO UPDATE SET
                    ScheduledAt = excluded.ScheduledAt,
                    AutoStart = excluded.AutoStart,
                    Triggered = 0;
                """;

            command.Parameters.AddWithValue(
                "$id",
                taskId
            );

            command.Parameters.AddWithValue(
                "$time",
                scheduledAt.ToString(
                    "yyyy-MM-dd HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture
                )
            );

            command.Parameters.AddWithValue(
                "$enabled",
                enabled ? 1 : 0
            );

            command.ExecuteNonQuery();
        }

        public static HashSet<long> GetAutoStartTasks()
        {
            HashSet<long> ids = new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT s.TaskId
                FROM ScheduledSessions s

                INNER JOIN StudyTasks t
                    ON s.TaskId = t.Id

                WHERE s.AutoStart = 1
                    AND s.Triggered = 0
                    AND t.IsCompleted = 0
                    AND s.ScheduledAt = t.ScheduledAt;
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                ids.Add(reader.GetInt64(0));
            }

            return ids;
        }

        public static void MarkScheduleTriggered(long taskId)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE ScheduledSessions

                SET Triggered = 1

                WHERE TaskId = $id;
                """;

            command.Parameters.AddWithValue(
                "$id",
                taskId
            );

            command.ExecuteNonQuery();
        }
    }
}