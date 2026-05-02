using System.Windows;
using System.Windows.Threading;
using System.Threading;

namespace TblLinkMsgViewer.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
	private static int _isUnhandledDialogOpen;

	protected override void OnStartup(StartupEventArgs e)
	{
		ShutdownMode = ShutdownMode.OnMainWindowClose;
		DispatcherUnhandledException += OnDispatcherUnhandledException;
		AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
		TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
		base.OnStartup(e);
	}

	protected override void OnExit(ExitEventArgs e)
	{
		DispatcherUnhandledException -= OnDispatcherUnhandledException;
		AppDomain.CurrentDomain.UnhandledException -= OnCurrentDomainUnhandledException;
		TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
		base.OnExit(e);

		// Ensure no lingering foreground thread keeps the process alive and locking build outputs.
		Environment.Exit(e.ApplicationExitCode);
	}

	private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
	{
		if (Interlocked.Exchange(ref _isUnhandledDialogOpen, 1) == 1)
		{
			e.Handled = true;
			return;
		}

		try
		{
			var details = e.Exception.InnerException?.Message;
			var text = string.IsNullOrWhiteSpace(details)
				? $"Unexpected error: {e.Exception.Message}"
				: $"Unexpected error: {e.Exception.Message}\nInner: {details}";

			MessageBox.Show(
				text,
				"Application Error",
				MessageBoxButton.OK,
				MessageBoxImage.Error);
		}
		finally
		{
			Interlocked.Exchange(ref _isUnhandledDialogOpen, 0);
		}

		e.Handled = true;
	}

	private static void OnCurrentDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
	{
		if (e.ExceptionObject is Exception ex)
		{
			try
			{
				MessageBox.Show(
					$"Unhandled error: {ex.Message}",
					"Application Error",
					MessageBoxButton.OK,
					MessageBoxImage.Error);
			}
			catch
			{
				// Ignore secondary UI failures while reporting fatal exceptions.
			}
		}
	}

	private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		e.SetObserved();
	}
}
