using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiscussionBoard.Models
{
    public class LogEntry
    {
        [JsonPropertyName("@t")]
        public DateTimeOffset Timestamp { get; set; }

        [JsonPropertyName("@l")]
        public string? Level { get; set; } = "Information";

        [JsonPropertyName("@m")]
        public string? Message { get; set; } = string.Empty;

        [JsonPropertyName("@x")]
        public string? Exception { get; set; } = string.Empty;
    }
}
