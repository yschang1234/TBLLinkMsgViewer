using System.Collections.ObjectModel;
using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;
using TblLinkMsgViewer.Core.Parsers;
using TblLinkMsgViewer.Core.ViewModels;

namespace TblLinkMsgViewer.Tests.ViewModelTests;

// ── Fake log service for testing ──────────────────────────────────────────────

internal sealed class FakeLogService : ILogService
{
    public ObservableCollection<LogEntry> Entries { get; } = [];
    public void AddLog(string message) =>
        Entries.Add(new LogEntry { Timestamp = DateTime.Now, Message = message });
}

// ── Tests ─────────────────────────────────────────────────────────────────────

public class MainViewModelTests
{
    private static MainViewModel CreateVm() => new(new TblLinkMessageParser());

    private static (MainViewModel vm, FakeLogService log) CreateVmWithLog()
    {
        var log = new FakeLogService();
        var vm = new MainViewModel(new TblLinkMessageParser(), logService: log);
        return (vm, log);
    }

    // -------------------------------------------------------------------
    // Initial state
    // -------------------------------------------------------------------

    [Fact]
    public void InitialState_ParsedFieldsIsEmpty()
    {
        var vm = CreateVm();
        Assert.Empty(vm.ParsedFields);
    }

    [Fact]
    public void InitialState_StatusMessageIsEmpty()
    {
        var vm = CreateVm();
        Assert.Equal(string.Empty, vm.StatusMessage);
    }

    [Fact]
    public void InitialState_IsParseSuccessfulIsFalse()
    {
        var vm = CreateVm();
        Assert.False(vm.IsParseSuccessful);
    }

    // -------------------------------------------------------------------
    // ParseCommand – success
    // -------------------------------------------------------------------

    [Fact]
    public void ParseCommand_ValidHex_FillsParsedFields()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5 0F 3C C0";

        vm.ParseCommand.Execute(null);

        Assert.Equal(6, vm.ParsedFields.Count);
    }

    [Fact]
    public void ParseCommand_ValidHex_SetsIsParseSuccessfulTrue()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5 0F 3C C0";

        vm.ParseCommand.Execute(null);

        Assert.True(vm.IsParseSuccessful);
    }

    [Fact]
    public void ParseCommand_ValidHex_StatusMessageContainsParsedSuccessfully()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5 0F 3C C0";

        vm.ParseCommand.Execute(null);

        Assert.Contains("Parsed successfully", vm.StatusMessage);
    }

    [Fact]
    public void ParseCommand_ValidHex_ParsedFieldsHaveExpectedValues()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5 0F 3C C0";

        vm.ParseCommand.Execute(null);

        Assert.Equal("TFM Address", vm.ParsedFields[0].Name);
        Assert.Equal(0x12, vm.ParsedFields[0].RawValue);
    }

    // -------------------------------------------------------------------
    // ParseCommand – failure
    // -------------------------------------------------------------------

    [Fact]
    public void ParseCommand_InvalidHex_ParsedFieldsRemainsEmpty()
    {
        var vm = CreateVm();
        vm.HexInput = "ZZ ZZ ZZ ZZ ZZ ZZ";

        vm.ParseCommand.Execute(null);

        Assert.Empty(vm.ParsedFields);
    }

    [Fact]
    public void ParseCommand_InvalidHex_IsParseSuccessfulRemainseFalse()
    {
        var vm = CreateVm();
        vm.HexInput = "ZZ ZZ ZZ ZZ ZZ ZZ";

        vm.ParseCommand.Execute(null);

        Assert.False(vm.IsParseSuccessful);
    }

    [Fact]
    public void ParseCommand_InvalidHex_StatusMessageContainsError()
    {
        var vm = CreateVm();
        vm.HexInput = "ZZ ZZ ZZ ZZ ZZ ZZ";

        vm.ParseCommand.Execute(null);

        Assert.Contains("error", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseCommand_TooShortHex_ReportsError()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5";

        vm.ParseCommand.Execute(null);

        Assert.Empty(vm.ParsedFields);
        Assert.Contains("error", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    // -------------------------------------------------------------------
    // ParseCommand can-execute guard
    // -------------------------------------------------------------------

    [Fact]
    public void ParseCommand_WhenHexInputEmpty_CannotExecute()
    {
        var vm = CreateVm();
        vm.HexInput = string.Empty;

        Assert.False(vm.ParseCommand.CanExecute(null));
    }

    [Fact]
    public void ParseCommand_WhenHexInputNotEmpty_CanExecute()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5 0F 3C C0";

        Assert.True(vm.ParseCommand.CanExecute(null));
    }

    // -------------------------------------------------------------------
    // Second parse clears previous results
    // -------------------------------------------------------------------

    [Fact]
    public void ParseCommand_CalledTwice_SecondResultReplaceFirst()
    {
        var vm = CreateVm();
        vm.HexInput = "12 34 A5 0F 3C C0";
        vm.ParseCommand.Execute(null);

        vm.HexInput = "FF FF FF FF FF FF";
        vm.ParseCommand.Execute(null);

        Assert.Equal(6, vm.ParsedFields.Count);
        Assert.Equal(0xFF, vm.ParsedFields[0].RawValue);
    }

    // -------------------------------------------------------------------
    // LoadSampleCommand
    // -------------------------------------------------------------------

    [Fact]
    public void LoadSampleCommand_SetsHexInputToSample()
    {
        var vm = CreateVm();
        vm.LoadSampleCommand.Execute(null);

        Assert.Equal(MainViewModel.SampleHex, vm.HexInput);
    }

    // -------------------------------------------------------------------
    // INotifyPropertyChanged
    // -------------------------------------------------------------------

    [Fact]
    public void HexInput_Setter_RaisesPropertyChanged()
    {
        var vm = CreateVm();
        var raised = new List<string?>();
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        vm.HexInput = "AB CD EF 01 23 45";

        Assert.Contains(nameof(vm.HexInput), raised);
    }

    [Fact]
    public void StatusMessage_AfterParse_RaisesPropertyChanged()
    {
        var vm = CreateVm();
        var raised = new List<string?>();
        vm.HexInput = "12 34 A5 0F 3C C0";
        vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        vm.ParseCommand.Execute(null);

        Assert.Contains(nameof(vm.StatusMessage), raised);
    }

    // -------------------------------------------------------------------
    // Logging
    // -------------------------------------------------------------------

    [Fact]
    public void ParseCommand_ValidHex_AddsLogEntry()
    {
        var (vm, log) = CreateVmWithLog();
        vm.HexInput = "12 34 A5 0F 3C C0";

        vm.ParseCommand.Execute(null);

        Assert.NotEmpty(log.Entries);
        Assert.Contains(log.Entries, e => e.Message.Contains("Parsed successfully"));
    }

    [Fact]
    public void ParseCommand_InvalidHex_AddsErrorLogEntry()
    {
        var (vm, log) = CreateVmWithLog();
        vm.HexInput = "ZZ ZZ ZZ ZZ ZZ ZZ";

        vm.ParseCommand.Execute(null);

        Assert.NotEmpty(log.Entries);
        Assert.Contains(log.Entries, e => e.Message.Contains("Parse error"));
    }

    [Fact]
    public void LoadSampleCommand_AddsLogEntry()
    {
        var (vm, log) = CreateVmWithLog();

        vm.LoadSampleCommand.Execute(null);

        Assert.NotEmpty(log.Entries);
        Assert.Contains(log.Entries, e => e.Message.Contains("Sample HEX loaded"));
    }

    [Fact]
    public void WithoutLogService_LogEntries_ReturnsEmptyCollection()
    {
        var vm = CreateVm();

        Assert.Empty(vm.LogEntries);
    }

    [Fact]
    public void WithLogService_LogEntries_ReturnsServiceEntries()
    {
        var (vm, log) = CreateVmWithLog();
        vm.HexInput = "12 34 A5 0F 3C C0";
        vm.ParseCommand.Execute(null);

        Assert.Same(log.Entries, vm.LogEntries);
    }
}
