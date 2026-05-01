using System.IO;
using System.Windows;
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

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel(
            new TblLinkMessageParser(),
            new ParseResultExportService());

        _viewModel.OnSaveRequested += OnSaveRequested;
        DataContext = _viewModel;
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
