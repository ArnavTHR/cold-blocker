using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

// Locate ColdBlocker's blocking state

string statePath = Path.Combine(
    Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData
    ),
    "ColdBlocker",
    "blocking-state.json"
);

// Open communication streams

using Stream input = Console.OpenStandardInput();

using Stream output = Console.OpenStandardOutput();

using var cancellation = new CancellationTokenSource();

var token = cancellation.Token;

// Monitor the blocking configuration

var monitor = Task.Run(async () =>
{
    string? previousState = null;

    try
    {
        while (!token.IsCancellationRequested)
        {
            string currentState = ReadState(statePath);

            if (currentState != previousState)
            {
                await SendMessage(
                    output,
                    currentState,
                    token
                );

                previousState = currentState;
            }

            await Task.Delay(1000, token);
        }
    }
    catch (OperationCanceledException)
    {
        // Normal termination
    }
    catch (IOException)
    {
        // Browser disconnected
    }
});

// Keep the bridge alive while Chrome is connected

try
{
    byte[] buffer = new byte[1024];

    while (await input.ReadAsync(buffer) > 0)
    {
        // This bridge accepts no commands from Chrome.
    }
}
finally
{
    cancellation.Cancel();

    await monitor;
}

// Read and validate the current blocking state

static string ReadState(string path)
{
    const string inactive =
        """{"active":false,"websites":[],"endsAt":0}""";

    try
    {
        if (!File.Exists(path))
        {
            return inactive;
        }

        using var file = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete
        );

        if (file.Length > 512000)
        {
            return inactive;
        }

        using var document = JsonDocument.Parse(file);

        var root = document.RootElement;

        bool active =
            root.GetProperty("active").GetBoolean();

        long endsAt =
            root.GetProperty("endsAt").GetInt64();

        long currentTime =
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (!active || endsAt <= currentTime)
        {
            return inactive;
        }

        var websites = root.GetProperty("websites");

        if (websites.ValueKind != JsonValueKind.Array)
        {
            return inactive;
        }

        return JsonSerializer.Serialize(new
        {
            active = true,
            websites,
            endsAt
        });
    }
    catch (Exception ex) when (
        ex is IOException ||
        ex is JsonException ||
        ex is UnauthorizedAccessException ||
        ex is InvalidOperationException ||
        ex is KeyNotFoundException ||
        ex is FormatException)
    {
        return inactive;
    }
}

// Send a message using Chrome's native messaging protocol

static async Task SendMessage(
    Stream output,
    string json,
    CancellationToken token)
{
    byte[] message = Encoding.UTF8.GetBytes(json);

    byte[] length = BitConverter.GetBytes(
        message.Length
    );

    await output.WriteAsync(length, token);

    await output.WriteAsync(message, token);

    await output.FlushAsync(token);
}