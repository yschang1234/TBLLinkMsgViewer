using System.IO.Ports;
using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;
using TblLinkMsgViewer.Core.ViewModels;

namespace TblLinkMsgViewer.Tests.ViewModelTests;

// ── Fake serial service for testing ──────────────────────────────────────────

internal sealed class FakeSerialPortService : ISerialPortService
{
    private bool _isOpen;
    public bool IsOpen => _isOpen;
    public event EventHandler<string>? HexDataReceived;
    public SerialPortSettings? LastSettings { get; private set; }

    public void Open(SerialPortSettings settings)
    {
        if (_isOpen) throw new InvalidOperationException("Already open.");
        LastSettings = settings;
        _isOpen = true;
    }

    public void Close() => _isOpen = false;

    public string[] GetAvailablePorts() => ["COM1", "COM2", "COM3"];

    /// <summary>Simulates data arriving from the serial port.</summary>
    public void SimulateData(string hexData) => HexDataReceived?.Invoke(this, hexData);

    public void Dispose() => Close();
}

// ── Tests ─────────────────────────────────────────────────────────────────────

public class SerialPortViewModelTests
{
    private static SerialPortViewModel CreateVm(FakeSerialPortService? svc = null)
        => new(svc ?? new FakeSerialPortService());

    // ── initial state ─────────────────────────────────────────────────────

    [Fact]
    public void InitialState_IsConnectedIsFalse()
    {
        using var vm = CreateVm();
        Assert.False(vm.IsConnected);
    }

    [Fact]
    public void InitialState_AvailablePortsPopulated()
    {
        using var vm = CreateVm();
        Assert.Equal(3, vm.AvailablePorts.Count);
    }

    [Fact]
    public void InitialState_SelectedPortIsFirstAvailable()
    {
        using var vm = CreateVm();
        Assert.Equal("COM1", vm.SelectedPort);
    }

    // ── ConnectCommand ────────────────────────────────────────────────────

    [Fact]
    public void ConnectCommand_WhenPortSelected_CanExecute()
    {
        using var vm = CreateVm();
        vm.SelectedPort = "COM1";
        Assert.True(vm.ConnectCommand.CanExecute(null));
    }

    [Fact]
    public void ConnectCommand_WhenPortEmpty_CannotExecute()
    {
        using var vm = CreateVm();
        vm.SelectedPort = string.Empty;
        Assert.False(vm.ConnectCommand.CanExecute(null));
    }

    [Fact]
    public void ConnectCommand_SetsIsConnectedTrue()
    {
        using var vm = CreateVm();
        vm.ConnectCommand.Execute(null);
        Assert.True(vm.IsConnected);
    }

    [Fact]
    public void ConnectCommand_PassesCorrectSettingsToService()
    {
        var svc = new FakeSerialPortService();
        using var vm = new SerialPortViewModel(svc);
        vm.SelectedPort = "COM2";
        vm.SelectedBaudRate = 115200;
        vm.SelectedParity = Parity.Even;
        vm.SelectedDataBits = 7;
        vm.SelectedStopBits = StopBits.Two;

        vm.ConnectCommand.Execute(null);

        Assert.NotNull(svc.LastSettings);
        Assert.Equal("COM2", svc.LastSettings!.PortName);
        Assert.Equal(115200, svc.LastSettings.BaudRate);
        Assert.Equal(Parity.Even, svc.LastSettings.Parity);
        Assert.Equal(7, svc.LastSettings.DataBits);
        Assert.Equal(StopBits.Two, svc.LastSettings.StopBits);
    }

    [Fact]
    public void ConnectCommand_StatusMessageContainsPortName()
    {
        using var vm = CreateVm();
        vm.SelectedPort = "COM1";
        vm.ConnectCommand.Execute(null);
        Assert.Contains("COM1", vm.StatusMessage);
    }

    [Fact]
    public void ConnectCommand_ServiceThrows_SetsErrorStatusMessage()
    {
        var svc = new FakeSerialPortService();
        using var vm = new SerialPortViewModel(svc);
        svc.Open(new SerialPortSettings { PortName = "COM1" }); // pre-open to force error

        vm.ConnectCommand.Execute(null);

        Assert.Contains("error", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
        Assert.False(vm.IsConnected);
    }

    // ── DisconnectCommand ─────────────────────────────────────────────────

    [Fact]
    public void DisconnectCommand_WhenNotConnected_CannotExecute()
    {
        using var vm = CreateVm();
        Assert.False(vm.DisconnectCommand.CanExecute(null));
    }

    [Fact]
    public void DisconnectCommand_WhenConnected_CanExecute()
    {
        using var vm = CreateVm();
        vm.ConnectCommand.Execute(null);
        Assert.True(vm.DisconnectCommand.CanExecute(null));
    }

    [Fact]
    public void DisconnectCommand_SetsIsConnectedFalse()
    {
        using var vm = CreateVm();
        vm.ConnectCommand.Execute(null);
        vm.DisconnectCommand.Execute(null);
        Assert.False(vm.IsConnected);
    }

    // ── RefreshPortsCommand ───────────────────────────────────────────────

    [Fact]
    public void RefreshPortsCommand_ReloadsPortList()
    {
        using var vm = CreateVm();
        vm.AvailablePorts.Clear();
        vm.RefreshPortsCommand.Execute(null);
        Assert.Equal(3, vm.AvailablePorts.Count);
    }

    // ── HexDataReceived event ─────────────────────────────────────────────

    [Fact]
    public void HexDataReceived_ForwardedFromService()
    {
        var svc = new FakeSerialPortService();
        using var vm = new SerialPortViewModel(svc);

        string? received = null;
        vm.HexDataReceived += (_, hex) => received = hex;

        svc.SimulateData("12 34 A5 0F 3C C0");

        Assert.Equal("12 34 A5 0F 3C C0", received);
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────

    [Fact]
    public void IsConnected_ChangedOnConnect_RaisesPropertyChanged()
    {
        using var vm = CreateVm();
        var raised = new List<string?>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        vm.ConnectCommand.Execute(null);

        Assert.Contains(nameof(vm.IsConnected), raised);
    }
}
