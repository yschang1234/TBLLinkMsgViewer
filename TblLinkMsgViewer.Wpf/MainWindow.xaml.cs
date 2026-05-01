using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TblLinkMsgViewer.Core.Parsers;
using TblLinkMsgViewer.Core.Services;
using TblLinkMsgViewer.Core.ViewModels;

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

    private const string Channel1Label = "Channel 1";
    private const string Channel2Label = "Channel 2";

    public MainWindow()
    {
        InitializeComponent();

        // Shared log service – both channels write to the same log.
        _logService = new LogService();

        // ── Channel 1 ──────────────────────────────────────────────────────
        _serialPort1 = new SerialPortViewModel(new SerialPortService());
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

        // Auto-scroll unified log panel whenever a new entry is added.
        _logService.Entries.CollectionChanged += OnLogEntriesChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        _logService.Entries.CollectionChanged -= OnLogEntriesChanged;
        _serialPort1.Dispose();
        _serialPort2.Dispose();
        _logService.Dispose();
        base.OnClosed(e);
    }

    private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add && LogListBox.Items.Count > 0)
            LogListBox.ScrollIntoView(LogListBox.Items[^1]);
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
}
