namespace TblLinkMsgViewer.Core.Models;

/// <summary>
/// Represents a single log entry with a timestamp and message.
/// </summary>
public class LogEntry
{
    public DateTime Timestamp { get; init; }
    public string Message { get; init; } = string.Empty;

    /// <summary>Formatted text shown in the UI and written to the log file.</summary>
    public string FormattedText => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {Message}";
}
