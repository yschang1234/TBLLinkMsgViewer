using System.Collections.ObjectModel;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Interfaces;

/// <summary>
/// Accumulates log entries in memory and persists them to hourly log files.
/// </summary>
public interface ILogService
{
    /// <summary>All log entries accumulated since the service was created.</summary>
    ObservableCollection<LogEntry> Entries { get; }

    /// <summary>
    /// Appends a new log entry with the current timestamp and the given <paramref name="message"/>.
    /// </summary>
    void AddLog(string message);
}
