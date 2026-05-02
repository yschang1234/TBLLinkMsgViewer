using System.Collections.ObjectModel;
using System.Windows.Input;
using TblLinkMsgViewer.Core.Commands;
using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;
using TblLinkMsgViewer.Core.Services;

namespace TblLinkMsgViewer.Core.ViewModels;

/// <summary>
/// Primary ViewModel.  Exposes HEX input, parse/export commands, and the parsed-field collection.
/// </summary>
public class MainViewModel : ViewModelBase
{
    private readonly IMessageParser _parser;
    private readonly ParseResultExportService _exportService;
    private readonly Action<Action> _dispatcher;
    private readonly ILogService? _logService;

    private string _hexInput = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isParseSuccessful;
    private TblLinkMessage? _currentMessage;

    // Sample frame aligned with nibble-restored decoding rules.
    public const string SampleHex = "6C 2D CC 1E FF FF 00 00 00 00 FF FF 00 E1 00";

    /// <param name="dispatcher">
    /// Optional delegate used to marshal calls onto the UI thread.
    /// When null, actions are executed inline (suitable for unit tests).
    /// Pass <c>action =&gt; Application.Current.Dispatcher.Invoke(action)</c> from WPF.
    /// </param>
    /// <param name="logService">
    /// Optional log service for recording operations.  When null, logging is silently skipped.
    /// </param>
    public MainViewModel(IMessageParser parser,
                         ParseResultExportService? exportService = null,
                         SerialPortViewModel? serialPortViewModel = null,
                         Action<Action>? dispatcher = null,
                         ILogService? logService = null)
    {
        _parser = parser ?? throw new ArgumentNullException(nameof(parser));
        _exportService = exportService ?? new ParseResultExportService();
        _dispatcher = dispatcher ?? (action => action());
        _logService = logService;

        ParseCommand = new RelayCommand(ExecuteParse, () => !string.IsNullOrWhiteSpace(HexInput));
        LoadSampleCommand = new RelayCommand(ExecuteLoadSample);
        SaveJsonCommand = new RelayCommand(ExecuteSaveJson, () => _currentMessage is not null);
        SaveTextCommand = new RelayCommand(ExecuteSaveText, () => _currentMessage is not null);

        SerialPort = serialPortViewModel;
        if (SerialPort is not null)
            SerialPort.HexDataReceived += OnSerialHexDataReceived;
    }

    // -------------------------------------------------------------------
    // Properties
    // -------------------------------------------------------------------

    /// <summary>
    /// Optional serial-port sub-ViewModel. Null when no serial service is injected.
    /// The View binds to this to show/hide the serial-port settings panel.
    /// </summary>
    public SerialPortViewModel? SerialPort { get; }

    /// <summary>
    /// Display label for this channel (e.g. "Channel 1").
    /// Used by the ChannelView header.
    /// </summary>
    public string ChannelLabel { get; init; } = string.Empty;

    public string HexInput
    {
        get => _hexInput;
        set
        {
            if (SetField(ref _hexInput, value))
                ((RelayCommand)ParseCommand).RaiseCanExecuteChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetField(ref _statusMessage, value);
    }

    public bool IsParseSuccessful
    {
        get => _isParseSuccessful;
        private set => SetField(ref _isParseSuccessful, value);
    }

    /// <summary>Collection bound to the results list in the View.</summary>
    public ObservableCollection<ParsedField> ParsedFields { get; } = [];

    /// <summary>
    /// Log entries produced during this session.
    /// Bound to the log panel in the View.  Returns <see cref="ILogService.Entries"/>
    /// when a log service is configured, or an empty collection otherwise.
    /// </summary>
    public ObservableCollection<LogEntry> LogEntries =>
        _logService?.Entries ?? _emptyLogEntries;

    private static readonly ObservableCollection<LogEntry> _emptyLogEntries = [];

    // -------------------------------------------------------------------
    // Commands
    // -------------------------------------------------------------------

    public ICommand ParseCommand { get; }
    public ICommand LoadSampleCommand { get; }
    public ICommand SaveJsonCommand { get; }
    public ICommand SaveTextCommand { get; }

    // -------------------------------------------------------------------
    // Command implementations
    // -------------------------------------------------------------------

    private void ExecuteParse()
    {
        ParsedFields.Clear();
        IsParseSuccessful = false;
        _currentMessage = null;

        try
        {
            var msg = _parser.ParseHex(HexInput);
            _currentMessage = msg;

            foreach (var field in msg.AllFields)
                ParsedFields.Add(field);

            IsParseSuccessful = true;
            var successMsg = $"Parsed successfully. {ParsedFields.Count} fields found.";
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] {successMsg}";
            AddLog(successMsg);
        }
        catch (ArgumentException ex)
        {
            var errorMsg = $"Parse error: {ex.Message}";
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] {errorMsg}";
            AddLog(errorMsg);
        }
        catch (Exception ex)
        {
            var errorMsg = $"Unexpected parse error: {ex.Message}";
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] {errorMsg}";
            AddLog(errorMsg);
        }

        ((RelayCommand)SaveJsonCommand).RaiseCanExecuteChanged();
        ((RelayCommand)SaveTextCommand).RaiseCanExecuteChanged();
    }

    private void ExecuteLoadSample()
    {
        HexInput = SampleHex;
        const string msg = "Sample HEX loaded.";
        StatusMessage = $"[{DateTime.Now:HH:mm:ss}] {msg}";
        AddLog(msg);
    }

    private void ExecuteSaveJson()
    {
        if (_currentMessage is null) return;
        OnSaveRequested?.Invoke(this, new SaveRequestedEventArgs("json", _exportService.ToJson(_currentMessage)));
    }

    private void ExecuteSaveText()
    {
        if (_currentMessage is null) return;
        OnSaveRequested?.Invoke(this, new SaveRequestedEventArgs("txt", _exportService.ToText(_currentMessage)));
    }

    private void OnSerialHexDataReceived(object? sender, string hexData)
    {
        try
        {
            // Marshal to the UI thread before touching any observable properties.
            _dispatcher(() =>
            {
                AddLog($"Serial data received: {hexData}");
                HexInput = hexData;
                ExecuteParse();
            });
        }
        catch (Exception ex)
        {
            var errorMsg = $"Serial receive handling error: {ex.Message}";

            // Error path can run on a background serial thread, so marshal before touching UI-bound state.
            try
            {
                _dispatcher(() =>
                {
                    StatusMessage = $"[{DateTime.Now:HH:mm:ss}] {errorMsg}";
                    AddLog(errorMsg);
                });
            }
            catch
            {
                // Last-resort guard to avoid crashing from secondary exception handling failures.
            }
        }
    }

    /// <summary>Adds a log entry via the injected log service (no-op when no service is set).</summary>
    private void AddLog(string message)
    {
        var channelTag = ResolveChannelTag();
        var prefixed = string.IsNullOrWhiteSpace(channelTag)
            ? message
            : $"[{channelTag}] {message}";

        _logService?.AddLog(prefixed);
    }

    private string ResolveChannelTag()
    {
        if (string.Equals(ChannelLabel, "Channel 1", StringComparison.OrdinalIgnoreCase))
            return "CH1";

        if (string.Equals(ChannelLabel, "Channel 2", StringComparison.OrdinalIgnoreCase))
            return "CH2";

        foreach (var ch in ChannelLabel)
        {
            if (char.IsDigit(ch))
                return $"CH{ch}";
        }

        return string.Empty;
    }

    /// <summary>
    /// Raised when the user requests a file save.  The View subscribes and shows a SaveFileDialog.
    /// </summary>
    public event EventHandler<SaveRequestedEventArgs>? OnSaveRequested;
}

public class SaveRequestedEventArgs : EventArgs
{
    public string Extension { get; }
    public string Content { get; }

    public SaveRequestedEventArgs(string extension, string content)
    {
        Extension = extension;
        Content = content;
    }
}
