using System.Text.Json;
using DiscussionBoard.Models;

namespace DiscussionBoard.Services
{

    public class JsonLogReader : ILogReader
    {
        private readonly string _logDirectory;
        private readonly ILogger<JsonLogReader> _logger;

        public JsonLogReader(IWebHostEnvironment environment, ILogger<JsonLogReader> logger)
        {
            _logDirectory = Path.Combine(environment.ContentRootPath, "Logs");
            _logger = logger;
        }

        public IEnumerable<LogEntry> Read()
        {
            var entries = new List<LogEntry>();

            if (!Directory.Exists(_logDirectory))
            {
                return entries;
            }

            string[] logFiles = Directory.GetFiles(_logDirectory, "*.json");

            foreach (string logFile in logFiles)
            {
                string[] lines;
                try
                {
                    lines = File.ReadAllLines(logFile);
                }
                catch (IOException)
                {
                    continue;
                }

                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    LogEntry? entry;
                    try
                    {
                        entry = JsonSerializer.Deserialize<LogEntry>(line);
                    }
                    catch (JsonException)
                    {
                        continue;
                    }

                    if (entry is null)
                    {
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(entry.Level))
                    {
                        entry.Level = "Information";
                    }

                    entries.Add(entry);
                }
            }

            return entries;
        }

        private FileStream GetFileStream(string logFile)
        {
            FileStream stream;

            try
            {
                stream = new(
                    logFile,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
            }
            catch (IOException e)
            {
                _logger.LogError(e, "Could not read log file {LogFile}", logFile);
                throw;
            }

            return stream;
        }

        private void LoadLogs(StreamReader reader, string logFile, List<LogEntry> logs)
        {
            while (reader.ReadLine() is { } line)
            {
                try
                {
                    LogEntry? entry = JsonSerializer.Deserialize<LogEntry>(line);
                    if (entry != null)
                    {
                        logs.Add(entry);
                    }
                }
                catch (Exception e) when (e is ArgumentNullException or JsonException or NotSupportedException)
                {
                    _logger.LogWarning(
                        e,
                        "Could not read log entry {line} in file {LogFile}",
                        line,
                        logFile);
                }
            }
        }
    }
}
