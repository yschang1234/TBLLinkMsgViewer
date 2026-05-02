using System.IO;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using Microsoft.Win32;
using TblLinkMsgViewer.Core.Parsers;
using TblLinkMsgViewer.Core.Services;
using TblLinkMsgViewer.Core.ViewModels;
using TblLinkMsgViewer.Wpf.Services;

namespace TblLinkMsgViewer.Wpf;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// Code-behind is intentionally minimal – only View-specific concerns live here.
/// </summary>
public partial class MainWindow : Window
{
    private readonly DualChannelViewModel _viewModel;
    private readonly SerialPortViewModel _serialPort1;
    private readonly SerialPortViewModel _serialPort2;
    private readonly LogService _logService;
    private readonly AppSettingsStore _settingsStore;
    private readonly object _logEntriesSyncRoot = new();

    private const string Channel1Label = "Channel 1";
    private const string Channel2Label = "Channel 2";

    public MainWindow()
    {
        InitializeComponent();

        _settingsStore = new AppSettingsStore();
        var persistedSettings = _settingsStore.Load();

        // Shared log service – both channels write to the same log.
        _logService = new LogService();
        BindingOperations.EnableCollectionSynchronization(_logService.Entries, _logEntriesSyncRoot);

        // ── Channel 1 ──────────────────────────────────────────────────────
        _serialPort1 = new SerialPortViewModel(new SerialPortService());
        _serialPort1.ApplySettings(persistedSettings.Channel1);
        var channel1 = new MainViewModel(
            new TblLinkMessageParser(),
            new ParseResultExportService(),
            _serialPort1,
            action => Dispatcher.Invoke(action),
            _logService)
        {
            ChannelLabel = Channel1Label
        };
        channel1.OnSaveRequested += OnSaveRequested;

        // ── Channel 2 ──────────────────────────────────────────────────────
        _serialPort2 = new SerialPortViewModel(new SerialPortService());
        _serialPort2.ApplySettings(persistedSettings.Channel2);
        var channel2 = new MainViewModel(
            new TblLinkMessageParser(),
            new ParseResultExportService(),
            _serialPort2,
            action => Dispatcher.Invoke(action),
            _logService)
        {
            ChannelLabel = Channel2Label
        };
        channel2.OnSaveRequested += OnSaveRequested;

        _viewModel = new DualChannelViewModel(channel1, channel2, _logService.Entries);
        DataContext = _viewModel;

        _viewModel.LogEntries.CollectionChanged += OnLogEntriesChanged;
        Loaded += (_, _) => ScrollLogToBottom();
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.LogEntries.CollectionChanged -= OnLogEntriesChanged;
        BindingOperations.DisableCollectionSynchronization(_logService.Entries);

        try
        {
            _settingsStore.Save(new PersistedAppSettings
            {
                Channel1 = _serialPort1.GetCurrentSettings(),
                Channel2 = _serialPort2.GetCurrentSettings(),
            });
        }
        catch
        {
            // Do not fail window shutdown if settings cannot be persisted.
        }

        try { _serialPort1.Dispose(); } catch { }
        try { _serialPort2.Dispose(); } catch { }
        try { _logService.Dispose(); } catch { }
        base.OnClosed(e);
    }

    private void OnSaveRequested(object? sender, SaveRequestedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            DefaultExt = $".{e.Extension}",
            Filter = e.Extension == "json"
                ? "JSON files (*.json)|*.json|All files (*.*)|*.*"
                : "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            FileName = $"TblLinkResult.{e.Extension}",
        };

        if (dlg.ShowDialog() == true)
        {
            File.WriteAllText(dlg.FileName, e.Content, System.Text.Encoding.UTF8);
            MessageBox.Show($"Saved to:\n{dlg.FileName}", "Save Successful",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Reset)
            ScrollLogToBottom();
    }

    private void ScrollLogToBottom()
    {
        if (_viewModel.LogEntries.Count == 0)
            return;

        Dispatcher.BeginInvoke(() =>
        {
            var lastItem = _viewModel.LogEntries[^1];
            LogListBox.ScrollIntoView(lastItem);
        }, DispatcherPriority.Background);
    }
}
