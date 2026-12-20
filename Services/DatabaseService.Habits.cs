using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using ColdBlocker.Models;

namespace ColdBlocker.Services
{
    public static partial class DatabaseService
    {
        public static void InitializeHabits()
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS Habits
                (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL,
                    IsArchived INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS HabitDays
                (
                    HabitId INTEGER NOT NULL,
                    CompletionDate TEXT NOT NULL,

                    PRIMARY KEY (HabitId, CompletionDate),

                    FOREIGN KEY (HabitId)
                        REFERENCES Habits(Id)
                        ON DELETE CASCADE
                );

                CREATE UNIQUE INDEX IF NOT EXISTS
                    IX_Habits_ActiveName
                    ON Habits(Name COLLATE NOCASE)
                    WHERE IsArchived = 0;
                """;

            command.ExecuteNonQuery();
        }

        public static bool AddHabit(string name)
        {
            name = name.Trim();

            if (name.Length == 0 || name.Length > 100)
            {
                return false;
            }

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                INSERT INTO Habits (Name)
                VALUES ($name)
                ON CONFLICT DO NOTHING;
                """;

            command.Parameters.AddWithValue(
                "$name",
                name
            );

            return command.ExecuteNonQuery() > 0;
        }

        public static void SetHabitCompletion(
            long habitId,
            bool completed)
        {
            string today = DateTime.Today.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            );

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = completed
                ? """
                    INSERT INTO HabitDays
                    (HabitId, CompletionDate)
                    VALUES ($id, $date)
                    ON CONFLICT DO NOTHING;
                    """
                : """
                    DELETE FROM HabitDays
                    WHERE HabitId = $id
                    AND CompletionDate = $date;
                    """;

            command.Parameters.AddWithValue(
                "$id",
                habitId
            );

            command.Parameters.AddWithValue(
                "$date",
                today
            );

            command.ExecuteNonQuery();
        }

        public static void ArchiveHabit(long habitId)
        {
            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                UPDATE Habits
                SET IsArchived = 1
                WHERE Id = $id;
                """;

            command.Parameters.AddWithValue(
                "$id",
                habitId
            );

            command.ExecuteNonQuery();
        }

        public static List<Habit> GetHabits()
        {
            List<Habit> habits = new();

            Dictionary<long, HashSet<DateTime>> history =
                new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    h.Id,
                    h.Name,
                    d.CompletionDate
                FROM Habits h
                LEFT JOIN HabitDays d
                    ON h.Id = d.HabitId
                WHERE h.IsArchived = 0
                ORDER BY h.Id;
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                long id = reader.GetInt64(0);

                if (!history.ContainsKey(id))
                {
                    history[id] = new HashSet<DateTime>();

                    habits.Add(new Habit
                    {
                        Id = id,
                        Name = reader.GetString(1)
                    });
                }

                if (!reader.IsDBNull(2))
                {
                    if (DateTime.TryParseExact(
                        reader.GetString(2),
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime date))
                    {
                        history[id].Add(date.Date);
                    }
                }
            }

            DateTime today = DateTime.Today;

            foreach (Habit habit in habits)
            {
                HashSet<DateTime> dates =
                    history[habit.Id];

                habit.CompletedToday =
                    dates.Contains(today);

                habit.TotalCompletions = dates.Count;

                DateTime cursor = habit.CompletedToday
                    ? today
                    : today.AddDays(-1);

                int streak = 0;

                while (dates.Contains(cursor))
                {
                    streak++;

                    cursor = cursor.AddDays(-1);
                }

                habit.Streak = streak;
            }

            return habits;
        }
    }
}