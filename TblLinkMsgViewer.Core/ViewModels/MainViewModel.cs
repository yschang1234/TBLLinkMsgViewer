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

    private string _hexInput = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isParseSuccessful;
    private TblLinkMessage? _currentMessage;

    // Sample that matches the spec example
    public const string SampleHex = "12 34 A5 0F 3C C0";

    /// <param name="dispatcher">
    /// Optional delegate used to marshal calls onto the UI thread.
    /// When null, actions are executed inline (suitable for unit tests).
    /// Pass <c>action =&gt; Application.Current.Dispatcher.Invoke(action)</c> from WPF.
    /// </param>
    public MainViewModel(IMessageParser parser,
                         ParseResultExportService? exportService = null,
                         SerialPortViewModel? serialPortViewModel = null,
                         Action<Action>? dispatcher = null)
    {
        _parser = parser ?? throw new ArgumentNullException(nameof(parser));
        _exportService = exportService ?? new ParseResultExportService();
        _dispatcher = dispatcher ?? (action => action());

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
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] Parsed successfully. {ParsedFields.Count} fields found.";
        }
        catch (ArgumentException ex)
        {
            StatusMessage = $"[{DateTime.Now:HH:mm:ss}] Parse error: {ex.Message}";
        }

        ((RelayCommand)SaveJsonCommand).RaiseCanExecuteChanged();
        ((RelayCommand)SaveTextCommand).RaiseCanExecuteChanged();
    }

    private void ExecuteLoadSample()
    {
        HexInput = SampleHex;
        StatusMessage = $"[{DateTime.Now:HH:mm:ss}] Sample HEX loaded.";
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
        // Marshal to the UI thread before touching any observable properties.
        _dispatcher(() =>
        {
            HexInput = hexData;
            ExecuteParse();
        });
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
