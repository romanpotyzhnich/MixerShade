using System.Text;
using System.Security;
using MixerGLDotNet.lib.mixer;

public static class AppLogger
{
    private const int MaximumRecentEntries = 500;
    private static readonly object Sync = new();
    private static readonly Queue<string> RecentEntries = new();
    private static string? logFilePath;

    public static bool PanelOpen { get; set; }

    public static void Initialize(string applicationRoot)
    {
        try
        {
            string logDirectory = Path.Combine(applicationRoot, "logs");
            Directory.CreateDirectory(logDirectory);
            logFilePath = Path.Combine(logDirectory, "MixerShade.log");
            Info($"Logging to {logFilePath}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            logFilePath = null;
            Write("ERROR", $"Could not initialize file logging: {exception.Message}");
        }
    }

    public static void Info(string message) => Write("INFO", message);

    public static void Warning(string message) => Write("WARNING", message);

    public static void Error(string message) => Write("ERROR", message);

    public static void LogStatus(string message)
    {
        bool isError =
            message.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("could not", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("error", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("must use", StringComparison.OrdinalIgnoreCase);
        Write(isError ? "ERROR" : "INFO", message);
    }

    public static void RenderPanel()
    {
        if (!PanelOpen)
            return;

        ImGui.SetNextWindowSize(720f, 360f, 4);
        bool visible = ImGui.Begin("Log");
        if (visible)
        {
            foreach (string entry in GetRecentEntries())
                ImGui.Text(entry);
        }
        ImGui.End();
    }

    private static string[] GetRecentEntries()
    {
        lock (Sync)
            return [.. RecentEntries];
    }

    private static void Write(string level, string message)
    {
        string entry = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}";
        lock (Sync)
        {
            RecentEntries.Enqueue(entry);
            while (RecentEntries.Count > MaximumRecentEntries)
                RecentEntries.Dequeue();

            if (logFilePath is not null)
            {
                try
                {
                    File.AppendAllText(logFilePath, entry + Environment.NewLine, Encoding.UTF8);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
                {
                    string failedWrite = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [ERROR] Could not write log file: {exception.Message}";
                    RecentEntries.Enqueue(failedWrite);
                    while (RecentEntries.Count > MaximumRecentEntries)
                        RecentEntries.Dequeue();
                    logFilePath = null;
                    Console.Error.WriteLine(failedWrite);
                }
            }
        }

        if (level == "ERROR")
            Console.Error.WriteLine(entry);
    }
}
