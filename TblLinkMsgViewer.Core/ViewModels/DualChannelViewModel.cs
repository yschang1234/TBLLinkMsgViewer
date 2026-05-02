using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using TblLinkMsgViewer.Core.Commands;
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

    public string UnifiedConnectionStatus
    {
        get
        {
            int connectedCount = 0;
            if (Channel1.SerialPort?.IsConnected == true) connectedCount++;
            if (Channel2.SerialPort?.IsConnected == true) connectedCount++;
            return connectedCount switch
            {
                0 => "Disconnected",
                1 => "Partially Connected (1/2)",
                _ => "Connected (2/2)",
            };
        }
    }

    public ICommand ConnectAllCommand { get; }
    public ICommand DisconnectAllCommand { get; }

    public DualChannelViewModel(
        MainViewModel channel1,
        MainViewModel channel2,
        ObservableCollection<LogEntry> sharedLogEntries)
    {
        Channel1 = channel1 ?? throw new ArgumentNullException(nameof(channel1));
        Channel2 = channel2 ?? throw new ArgumentNullException(nameof(channel2));
        LogEntries = sharedLogEntries ?? throw new ArgumentNullException(nameof(sharedLogEntries));

        ConnectAllCommand = new RelayCommand(ExecuteConnectAll, CanExecuteConnectAll);
        DisconnectAllCommand = new RelayCommand(ExecuteDisconnectAll, CanExecuteDisconnectAll);

        SubscribeSerialEvents(Channel1.SerialPort);
        SubscribeSerialEvents(Channel2.SerialPort);
    }

    private void ExecuteConnectAll()
    {
        TryExecute(Channel1.SerialPort?.ConnectCommand);
        TryExecute(Channel2.SerialPort?.ConnectCommand);
        RaiseConnectionUiChanged();
    }

    private void ExecuteDisconnectAll()
    {
        TryExecute(Channel1.SerialPort?.DisconnectCommand);
        TryExecute(Channel2.SerialPort?.DisconnectCommand);
        RaiseConnectionUiChanged();
    }

    private bool CanExecuteConnectAll() =>
        CanExecute(Channel1.SerialPort?.ConnectCommand) ||
        CanExecute(Channel2.SerialPort?.ConnectCommand);

    private bool CanExecuteDisconnectAll() =>
        CanExecute(Channel1.SerialPort?.DisconnectCommand) ||
        CanExecute(Channel2.SerialPort?.DisconnectCommand);

    private static bool CanExecute(ICommand? command) => command?.CanExecute(null) == true;

    private static void TryExecute(ICommand? command)
    {
        if (command?.CanExecute(null) == true)
            command.Execute(null);
    }

    private void SubscribeSerialEvents(SerialPortViewModel? serialPort)
    {
        if (serialPort is null)
            return;

        serialPort.PropertyChanged += OnSerialPortPropertyChanged;
    }

    private void OnSerialPortPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SerialPortViewModel.IsConnected) ||
            e.PropertyName == nameof(SerialPortViewModel.SelectedPort))
        {
            RaiseConnectionUiChanged();
        }
    }

    private void RaiseConnectionUiChanged()
    {
        OnPropertyChanged(nameof(UnifiedConnectionStatus));
        ((RelayCommand)ConnectAllCommand).RaiseCanExecuteChanged();
        ((RelayCommand)DisconnectAllCommand).RaiseCanExecuteChanged();
    }
}
