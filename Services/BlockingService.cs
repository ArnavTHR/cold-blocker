using System;
using System.IO;
using System.Text.Json;

namespace ColdBlocker.Services
{
    public static class BlockingService
    {
        private static readonly string FolderPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "ColdBlocker"
            );

        private static readonly string StatePath =
            Path.Combine(FolderPath, "blocking-state.json");
            private static void SaveState(object state)
{
    Directory.CreateDirectory(FolderPath);

    string json = JsonSerializer.Serialize(
        state,
        new JsonSerializerOptions
        {
            WriteIndented = true
        }
    );

    string temporaryPath = StatePath + ".tmp";

    File.WriteAllText(temporaryPath, json);

    File.Move(
        temporaryPath,
        StatePath,
        true
    );
}

public static void StartBlocking(int remainingSeconds)
{
    var websites =
        DatabaseService.GetBlockedWebsites();

    var state = new
    {
        active = true,
        websites = websites,
        endsAt = DateTimeOffset.UtcNow
            .AddSeconds(remainingSeconds)
            .ToUnixTimeMilliseconds()
    };

    SaveState(state);
}
public static void StopBlocking()
{
    var state = new
    {
        active = false,
        websites = Array.Empty<string>(),
        endsAt = 0L
    };

    SaveState(state);
}
    }
}