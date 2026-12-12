using System.Text;
using System.Security;
using MixerGLDotNet.lib.mixer;

public enum LogLevel
{
    Info,
    Warning,
    Error
}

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
            Write(LogLevel.Error, $"Could not initialize file logging: {exception.Message}");
        }
    }

    public static void Log(LogLevel level, string message) => Write(level, message);

    public static void Info(string message) => Write(LogLevel.Info, message);

    public static void Warning(string message) => Write(LogLevel.Warning, message);

    public static void Error(string message) => Write(LogLevel.Error, message);

    public static void LogStatus(string message, LogLevel level = LogLevel.Info) =>
        Write(level, message);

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

    private static void Write(LogLevel level, string message)
    {
        string levelLabel = level switch
        {
            LogLevel.Info => "INFO",
            LogLevel.Warning => "WARNING",
            LogLevel.Error => "ERROR",
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null)
        };

        string entry = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{levelLabel}] {message}";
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

        if (level == LogLevel.Error)
            Console.Error.WriteLine(entry);
    }
}
