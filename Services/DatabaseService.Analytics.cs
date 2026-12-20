using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace ColdBlocker.Services
{
    public static partial class DatabaseService
    {
        public static Dictionary<DateTime, long>
            GetDailyFocusTime()
        {
            Dictionary<DateTime, long> results = new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    date(CompletedAt, 'localtime'),
                    SUM(DurationSeconds)
                FROM FocusSessions
                GROUP BY date(CompletedAt, 'localtime')
                ORDER BY date(CompletedAt, 'localtime');
                """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                if (reader.IsDBNull(0))
                {
                    continue;
                }

                DateTime date = DateTime.ParseExact(
                    reader.GetString(0),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture
                );

                results[date] = reader.GetInt64(1);
            }

            return results;
        }

        public static List<SessionHistory>
            GetRecentSessions(int limit = 20)
        {
            List<SessionHistory> sessions = new();

            using var connection =
                new SqliteConnection(ConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    Objective,
                    DurationSeconds,
                    datetime(CompletedAt, 'localtime')
                FROM FocusSessions
                ORDER BY CompletedAt DESC, Id DESC
                LIMIT $limit;
                """;

            command.Parameters.AddWithValue(
                "$limit",
                Math.Clamp(limit, 1, 500)
            );

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                sessions.Add(new SessionHistory
                {
                    Objective = reader.GetString(0),

                    DurationSeconds = reader.GetInt64(1),

                    CompletedAt = reader.GetString(2)
                });
            }

            return sessions;
        }
    }

    public class SessionHistory
    {
        public string Objective { get; set; } = "";

        public long DurationSeconds { get; set; }

        public string CompletedAt { get; set; } = "";

        public string DurationText =>
            $"{DurationSeconds / 3600}h " +
            $"{DurationSeconds % 3600 / 60:00}m " +
            $"{DurationSeconds % 60:00}s";
    }
}