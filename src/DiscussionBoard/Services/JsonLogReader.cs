using System.Text.Json;
using DiscussionBoard.Models;

namespace DiscussionBoard.Services;

public class JsonLogReader : ILogReader
{
    private readonly string _logDirectory;
    private readonly ILogger<JsonLogReader> _logger;

    public JsonLogReader(
        IWebHostEnvironment environment,
        ILogger<JsonLogReader> logger)
    {
        _logDirectory = Path.Combine(
            environment.ContentRootPath,
            "Logs");

        _logger = logger;
    }

    public IEnumerable<LogEntry> Read()
    {
        var entries = new List<LogEntry>();

        if (!Directory.Exists(_logDirectory))
        {
            return entries;
        }

        string[] logFiles = Directory.GetFiles(
            _logDirectory,
            "*.json");

        foreach (string logFile in logFiles)
        {
            try
            {
                using var stream = GetFileStream(logFile);
                using var reader = new StreamReader(stream);

                LoadLogs(
                    reader,
                    logFile,
                    entries);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not read log file {LogFile}",
                    logFile);
            }
        }

        return entries;
    }

    private FileStream GetFileStream(string logFile)
    {
        return new FileStream(
            logFile,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);
    }

    private void LoadLogs(
        StreamReader reader,
        string logFile,
        List<LogEntry> logs)
    {
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                LogEntry? entry =
                    JsonSerializer.Deserialize<LogEntry>(line);

                if (entry is null)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Level))
                {
                    entry.Level = "Information";
                }

                logs.Add(entry);
            }
            catch (Exception e) when (
                e is ArgumentNullException
                or JsonException
                or NotSupportedException)
            {
                _logger.LogWarning(
                    e,
                    "Could not read a log entry in file {LogFile}",
                    logFile);
            }
        }
    }
}
