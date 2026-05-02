using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Services;

/// <summary>
/// Accumulates log entries in memory and writes them to hourly log files.
/// <para>
/// File naming convention:  <c>TBLLinkMsgViewer_yyyyMMdd_HH_NNN.log</c>
/// where <c>NNN</c> is a three-digit sequence number that increments each
/// time a new file is opened for the same date/hour (e.g. after an app restart).
/// </para>
/// <para>Log files are stored under <see cref="LogDirectory"/>.</para>
/// </summary>
public sealed class LogService : ILogService, IDisposable
{
    private readonly object _fileLock = new();
    private readonly SynchronizationContext? _syncContext;
    private string _currentDateHour = string.Empty;
    private StreamWriter? _writer;

    public LogService(string? logDirectory = null)
    {
        _syncContext = SynchronizationContext.Current;

        LogDirectory = logDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TBLLinkMsgViewer", "Logs");
        Directory.CreateDirectory(LogDirectory);
    }

    /// <summary>Directory where log files are written.</summary>
    public string LogDirectory { get; }

    /// <inheritdoc/>
    public ObservableCollection<LogEntry> Entries { get; } = [];

    /// <inheritdoc/>
    public void AddLog(string message)
    {
        var entry = new LogEntry { Timestamp = DateTime.Now, Message = message };

        if (_syncContext is not null && !ReferenceEquals(_syncContext, SynchronizationContext.Current))
        {
            _syncContext.Send(static state =>
            {
                var (entries, logEntry) = ((ObservableCollection<LogEntry>, LogEntry))state!;
                entries.Add(logEntry);
            }, (Entries, entry));
        }
        else
        {
            Entries.Add(entry);
        }

        WriteToFile(entry);
    }

    // ------------------------------------------------------------------

    private void WriteToFile(LogEntry entry)
    {
        lock (_fileLock)
        {
            string dateHour = entry.Timestamp.ToString("yyyyMMdd_HH");

            // Roll over to a new file when the hour changes.
            if (dateHour != _currentDateHour)
            {
                _writer?.Dispose();
                _writer = null;
                _currentDateHour = dateHour;
            }

            if (_writer is null)
            {
                string filePath = BuildFilePath(entry.Timestamp);
                _writer = new StreamWriter(filePath, append: true, System.Text.Encoding.UTF8)
                {
                    AutoFlush = true
                };
            }

            _writer.WriteLine(entry.FormattedText);
        }
    }

    /// <summary>
    /// Returns a unique file path for the given timestamp.
    /// Scans existing files for the same date/hour and uses the next sequence number.
    /// </summary>
    private string BuildFilePath(DateTime ts)
    {
        string date = ts.ToString("yyyyMMdd");
        string hour = ts.ToString("HH");
        string prefix = $"TBLLinkMsgViewer_{date}_{hour}_";

        // Find the highest existing sequence number for this date+hour.
        int maxSeq = 0;
        foreach (var existingFile in Directory.GetFiles(LogDirectory, $"{prefix}*.log"))
        {
            var stem = Path.GetFileNameWithoutExtension(existingFile);
            if (stem.StartsWith(prefix, StringComparison.Ordinal) &&
                int.TryParse(stem[prefix.Length..], out int seq))
            {
                if (seq > maxSeq) maxSeq = seq;
            }
        }

        return Path.Combine(LogDirectory, $"{prefix}{maxSeq + 1:D3}.log");
    }

    public void Dispose()
    {
        lock (_fileLock)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }
}
