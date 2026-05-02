using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows.Input;
using TblLinkMsgViewer.Core.Commands;
using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.ViewModels;

/// <summary>
/// ViewModel for the serial-port settings panel.
/// Manages connection lifecycle and exposes settings for the View to bind to.
/// </summary>
public class SerialPortViewModel : ViewModelBase, IDisposable
{
    private readonly ISerialPortService _service;

    // ── settings ──────────────────────────────────────────────────────────
    private string _selectedPort = string.Empty;
    private int _selectedBaudRate = 9600;
    private int _selectedDataBits = 8;
    private StopBits _selectedStopBits = StopBits.One;
    private Parity _selectedParity = Parity.None;
    private Handshake _selectedHandshake = Handshake.None;

    // ── state ─────────────────────────────────────────────────────────────
    private bool _isConnected;
    private string _statusMessage = string.Empty;

    public SerialPortViewModel(ISerialPortService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _service.HexDataReceived += OnHexDataReceived;

        AvailablePorts = new ObservableCollection<string>(_service.GetAvailablePorts());
        _selectedPort = AvailablePorts.FirstOrDefault() ?? string.Empty;

        ConnectCommand = new RelayCommand(ExecuteConnect, () => !IsConnected && !string.IsNullOrEmpty(SelectedPort));
        DisconnectCommand = new RelayCommand(ExecuteDisconnect, () => IsConnected);
        RefreshPortsCommand = new RelayCommand(ExecuteRefreshPorts);
    }

    // ── option lists (for ComboBox binding) ───────────────────────────────

    public ObservableCollection<string> AvailablePorts { get; }

    public static IReadOnlyList<int> BaudRates { get; } =
        [300, 600, 1200, 2400, 4800, 9600, 14400, 19200, 38400, 57600, 115200, 230400];

    public static IReadOnlyList<int> DataBitsList { get; } = [5, 6, 7, 8];

    public static IReadOnlyList<StopBits> StopBitsList { get; } =
        [StopBits.One, StopBits.OnePointFive, StopBits.Two];

    public static IReadOnlyList<Parity> ParityList { get; } =
        [Parity.None, Parity.Odd, Parity.Even, Parity.Mark, Parity.Space];

    public static IReadOnlyList<Handshake> HandshakeList { get; } =
        [Handshake.None, Handshake.XOnXOff, Handshake.RequestToSend, Handshake.RequestToSendXOnXOff];

    // ── settings properties ───────────────────────────────────────────────

    public string SelectedPort
    {
        get => _selectedPort;
        set
        {
            if (SetField(ref _selectedPort, value))
                ((RelayCommand)ConnectCommand).RaiseCanExecuteChanged();
        }
    }

    public int SelectedBaudRate
    {
        get => _selectedBaudRate;
        set => SetField(ref _selectedBaudRate, value);
    }

    public int SelectedDataBits
    {
        get => _selectedDataBits;
        set => SetField(ref _selectedDataBits, value);
    }

    public StopBits SelectedStopBits
    {
        get => _selectedStopBits;
        set => SetField(ref _selectedStopBits, value);
    }

    public Parity SelectedParity
    {
        get => _selectedParity;
        set => SetField(ref _selectedParity, value);
    }

    public Handshake SelectedHandshake
    {
        get => _selectedHandshake;
        set => SetField(ref _selectedHandshake, value);
    }

    // ── state properties ──────────────────────────────────────────────────

    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (SetField(ref _isConnected, value))
            {
                ((RelayCommand)ConnectCommand).RaiseCanExecuteChanged();
                ((RelayCommand)DisconnectCommand).RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    // ── commands ──────────────────────────────────────────────────────────

    public ICommand ConnectCommand { get; }
    public ICommand DisconnectCommand { get; }
    public ICommand RefreshPortsCommand { get; }

    // ── events ────────────────────────────────────────────────────────────

    /// <summary>
    /// Raised (potentially on a background thread) when a hex string is received over serial.
    /// </summary>
    public event EventHandler<string>? HexDataReceived;

    // ── implementation ────────────────────────────────────────────────────

    private void ExecuteConnect()
    {
        try
        {
            var settings = new SerialPortSettings
            {
                PortName = SelectedPort,
                BaudRate = SelectedBaudRate,
                DataBits = SelectedDataBits,
                StopBits = SelectedStopBits,
                Parity = SelectedParity,
                Handshake = SelectedHandshake,
            };

            _service.Open(settings);
            IsConnected = true;
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] Connected to {SelectedPort} @ {SelectedBaudRate} baud.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] Connect error: {ex.Message}";
        }
    }

    private void ExecuteDisconnect()
    {
        _service.Close();
        IsConnected = false;
        StatusMessage = $"[{DateTime.Now:HH:mm:ss}] Disconnected from {SelectedPort}.";
    }

    private void ExecuteRefreshPorts()
    {
        AvailablePorts.Clear();
        foreach (var p in _service.GetAvailablePorts())
            AvailablePorts.Add(p);

        if (!AvailablePorts.Contains(SelectedPort))
            SelectedPort = AvailablePorts.FirstOrDefault() ?? string.Empty;
    }

    private void OnHexDataReceived(object? sender, string hexData)
        => HexDataReceived?.Invoke(this, hexData);

    /// <summary>
    /// Returns a snapshot of the current serial-port settings.
    /// </summary>
    public SerialPortSettings GetCurrentSettings()
        => new()
        {
            PortName = SelectedPort,
            BaudRate = SelectedBaudRate,
            DataBits = SelectedDataBits,
            StopBits = SelectedStopBits,
            Parity = SelectedParity,
            Handshake = SelectedHandshake,
        };

    /// <summary>
    /// Applies saved serial-port settings to this ViewModel.
    /// </summary>
    public void ApplySettings(SerialPortSettings settings)
    {
        if (settings is null)
            return;

        // Keep previously selected port visible even if it is currently disconnected.
        if (!string.IsNullOrWhiteSpace(settings.PortName) && !AvailablePorts.Contains(settings.PortName))
            AvailablePorts.Add(settings.PortName);

        SelectedPort = settings.PortName;
        SelectedBaudRate = BaudRates.Contains(settings.BaudRate) ? settings.BaudRate : 9600;
        SelectedDataBits = DataBitsList.Contains(settings.DataBits) ? settings.DataBits : 8;
        SelectedStopBits = StopBitsList.Contains(settings.StopBits) ? settings.StopBits : StopBits.One;
        SelectedParity = ParityList.Contains(settings.Parity) ? settings.Parity : Parity.None;
        SelectedHandshake = HandshakeList.Contains(settings.Handshake) ? settings.Handshake : Handshake.None;
    }

    public void Dispose()
    {
        _service.HexDataReceived -= OnHexDataReceived;
        _service.Dispose();
    }
}
