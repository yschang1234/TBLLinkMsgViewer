using System.Collections.ObjectModel;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.ViewModels;

/// <summary>
/// Top-level ViewModel for a dual-channel layout.
/// Holds two independent <see cref="MainViewModel"/> channels that share a single log.
/// </summary>
public class DualChannelViewModel : ViewModelBase
{
    /// <summary>Channel 1 (left panel).</summary>
    public MainViewModel Channel1 { get; }

    /// <summary>Channel 2 (right panel).</summary>
    public MainViewModel Channel2 { get; }

    /// <summary>
    /// Shared log entries shown in the unified log panel at the bottom.
    /// Both channels write to the same <see cref="ILogService"/> so their entries
    /// appear here interleaved in chronological order.
    /// </summary>
    public ObservableCollection<LogEntry> LogEntries { get; }

    public DualChannelViewModel(
        MainViewModel channel1,
        MainViewModel channel2,
        ObservableCollection<LogEntry> sharedLogEntries)
    {
        Channel1 = channel1 ?? throw new ArgumentNullException(nameof(channel1));
        Channel2 = channel2 ?? throw new ArgumentNullException(nameof(channel2));
        LogEntries = sharedLogEntries ?? throw new ArgumentNullException(nameof(sharedLogEntries));
    }
}
