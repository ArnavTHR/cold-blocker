using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using ColdBlocker.Models;

namespace ColdBlocker.Services
{
    public static partial class DatabaseService
    {
        // Add a new study task

        public static void AddStudyTask(StudyTask task)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                INSERT INTO StudyTasks
                (
                    Subject,
                    Objective,
                    ScheduledAt,
                    DurationMinutes,
                    Priority,
                    IsHardBlock
                )
                VALUES
                (
                    $subject,
                    $objective,
                    $scheduledAt,
                    $duration,
                    $priority,
                    $hard
                );
                """;

            command.Parameters.AddWithValue(
                "$subject",
                task.Subject
            );

            command.Parameters.AddWithValue(
                "$objective",
                task.Objective
            );

            command.Parameters.AddWithValue(
                "$scheduledAt",
                task.ScheduledAt.ToString(
                    "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture
                )
            );

            command.Parameters.AddWithValue(
                "$duration",
                task.DurationMinutes
            );

            command.Parameters.AddWithValue(
                "$priority",
                task.Priority
            );

            command.Parameters.AddWithValue(
                "$hard",
                task.IsHardBlock ? 1 : 0
            );

            command.ExecuteNonQuery();
        }

        // Retrieve tasks for a selected day
        // or retrieve all pending tasks

        public static List<StudyTask> GetStudyTasks(
            DateTime date,
            bool pendingOnly = false)
        {
            List<StudyTask> tasks = new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command =
                connection.CreateCommand();

            if (pendingOnly)
            {
                command.CommandText = """
                    SELECT
                        Id,
                        Subject,
                        Objective,
                        ScheduledAt,
                        DurationMinutes,
                        Priority,
                        IsHardBlock,
                        IsCompleted
                    FROM StudyTasks
                    WHERE IsCompleted = 0
                    ORDER BY ScheduledAt ASC;
                    """;
            }
            else
            {
                command.CommandText = """
                    SELECT
                        Id,
                        Subject,
                        Objective,
                        ScheduledAt,
                        DurationMinutes,
                        Priority,
                        IsHardBlock,
                        IsCompleted
                    FROM StudyTasks
                    WHERE ScheduledAt >= $start
                    AND ScheduledAt < $end
                    ORDER BY ScheduledAt ASC;
                    """;

                command.Parameters.AddWithValue(
                    "$start",
                    date.Date.ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture
                    )
                );

                command.Parameters.AddWithValue(
                    "$end",
                    date.Date.AddDays(1).ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture
                    )
                );
            }

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                tasks.Add(
                    new StudyTask
                    {
                        Id = reader.GetInt64(0),

                        Subject = reader.GetString(1),

                        Objective = reader.GetString(2),

                        ScheduledAt = DateTime.ParseExact(
                            reader.GetString(3),
                            "yyyy-MM-dd HH:mm",
                            CultureInfo.InvariantCulture
                        ),

                        DurationMinutes =
                            reader.GetInt32(4),

                        Priority = reader.GetString(5),

                        IsHardBlock =
                            reader.GetInt32(6) == 1,

                        IsCompleted =
                            reader.GetInt32(7) == 1
                    }
                );
            }

            return tasks;
        }

        // Update completion status

        public static void SetTaskCompleted(
            long id,
            bool completed)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                UPDATE StudyTasks
                SET IsCompleted = $completed
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue(
                "$completed",
                completed ? 1 : 0
            );

            command.Parameters.AddWithValue(
                "$id",
                id
            );

            command.ExecuteNonQuery();
        }

        // Delete a task

        public static void DeleteStudyTask(long id)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command =
                connection.CreateCommand();

            command.CommandText = """
                DELETE FROM StudyTasks
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue(
                "$id",
                id
            );

            command.ExecuteNonQuery();
        }
    }
}