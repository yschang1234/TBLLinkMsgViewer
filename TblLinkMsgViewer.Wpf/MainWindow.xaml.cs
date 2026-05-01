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
    private readonly MainViewModel _viewModel;
    private readonly SerialPortViewModel _serialPortViewModel;
    private readonly LogService _logService;

    public MainWindow()
    {
        InitializeComponent();

        var serialService = new SerialPortService();
        _serialPortViewModel = new SerialPortViewModel(serialService);
        _logService = new LogService();

        _viewModel = new MainViewModel(
            new TblLinkMessageParser(),
            new ParseResultExportService(),
            _serialPortViewModel,
            action => Dispatcher.Invoke(action),
            _logService);

        _viewModel.OnSaveRequested += OnSaveRequested;
        DataContext = _viewModel;

        // Auto-scroll log panel whenever a new entry is added.
        _logService.Entries.CollectionChanged += OnLogEntriesChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        _logService.Entries.CollectionChanged -= OnLogEntriesChanged;
        _serialPortViewModel.Dispose();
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
