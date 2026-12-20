using System;
using System.IO;
using System.Text.Json;
using ColdBlocker.Models;

namespace ColdBlocker.Services
{
    public static class SessionService
    {
        private static readonly string FolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "ColdBlocker"
            );

        private static readonly string SessionPath =
            Path.Combine(FolderPath, "session.json");

        public static void Save(SessionState state)
        {
            Directory.CreateDirectory(FolderPath);

            string json = JsonSerializer.Serialize(
                state,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }
            );

            string temporaryPath = SessionPath + ".tmp";

            File.WriteAllText(temporaryPath, json);

            File.Move(
                temporaryPath,
                SessionPath,
                true
            );
        }

        public static SessionState? Load()
        {
            if (!File.Exists(SessionPath))
            {
                return null;
            }

            string json = File.ReadAllText(SessionPath);

            var state =
                JsonSerializer.Deserialize<SessionState>(
                    json
                );

            if (state == null)
            {
                throw new InvalidDataException(
                    "Invalid session configuration."
                );
            }

            if (state.DurationSeconds < 1 ||
                state.DurationSeconds > 86400 ||
                state.Objective == null ||
                state.Objective.Length > 150)
            {
                throw new InvalidDataException(
                    "Invalid session values."
                );
            }

            if (state.PausedSeconds.HasValue)
            {
                if (state.IsHardBlock ||
                    state.PausedSeconds.Value <= 0 ||
                    state.PausedSeconds.Value >
                        state.DurationSeconds)
                {
                    throw new InvalidDataException(
                        "Invalid paused session."
                    );
                }

                return state;
            }

            long now =
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            if (state.EndsAt <= now ||
                (state.RecoveryEndsAt.HasValue &&
                 state.RecoveryEndsAt.Value <= now))
            {
                Clear();

                return null;
            }

            if (state.EndsAt >
                now + state.DurationSeconds * 1000L)
            {
                throw new InvalidDataException(
                    "Session deadline is invalid."
                );
            }

            if (state.RecoveryEndsAt.HasValue &&
                (!state.IsHardBlock ||
                 state.RecoveryEndsAt.Value >
                    now + 10800000L))
            {
                throw new InvalidDataException(
                    "Recovery deadline is invalid."
                );
            }

            return state;
        }

        public static void Clear()
        {
            if (File.Exists(SessionPath))
            {
                File.Delete(SessionPath);
            }
        }
    }
}