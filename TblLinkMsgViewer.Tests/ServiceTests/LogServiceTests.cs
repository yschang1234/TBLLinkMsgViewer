using System.IO;
using TblLinkMsgViewer.Core.Services;

namespace TblLinkMsgViewer.Tests.ServiceTests;

public class LogServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly LogService _sut;

    public LogServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"LogServiceTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _sut = new LogService(_tempDir);
    }

    public void Dispose()
    {
        _sut.Dispose();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    // ── AddLog adds to Entries ────────────────────────────────────────────

    [Fact]
    public void AddLog_SingleMessage_AddsOneEntry()
    {
        _sut.AddLog("Hello");

        Assert.Single(_sut.Entries);
    }

    [Fact]
    public void AddLog_MultipleMessages_AllAppearInEntries()
    {
        _sut.AddLog("msg1");
        _sut.AddLog("msg2");
        _sut.AddLog("msg3");

        Assert.Equal(3, _sut.Entries.Count);
    }

    [Fact]
    public void AddLog_Entry_HasCorrectMessage()
    {
        _sut.AddLog("test message");

        Assert.Equal("test message", _sut.Entries[0].Message);
    }

    [Fact]
    public void AddLog_Entry_TimestampIsRecent()
    {
        var before = DateTime.Now.AddSeconds(-1);
        _sut.AddLog("ts check");
        var after = DateTime.Now.AddSeconds(1);

        Assert.InRange(_sut.Entries[0].Timestamp, before, after);
    }

    // ── FormattedText ────────────────────────────────────────────────────

    [Fact]
    public void LogEntry_FormattedText_ContainsTimestampAndMessage()
    {
        _sut.AddLog("formatted");

        var text = _sut.Entries[0].FormattedText;
        Assert.Contains("formatted", text);
        Assert.StartsWith("[", text);
    }

    // ── File creation ────────────────────────────────────────────────────

    [Fact]
    public void AddLog_CreatesLogFileInDirectory()
    {
        _sut.AddLog("file test");
        _sut.Dispose();

        var files = Directory.GetFiles(_tempDir, "*.log");
        Assert.Single(files);
    }

    [Fact]
    public void AddLog_LogFileName_MatchesNamingConvention()
    {
        _sut.AddLog("naming");
        _sut.Dispose();

        var file = Directory.GetFiles(_tempDir, "*.log").Single();
        var name = Path.GetFileNameWithoutExtension(file);
        // Expected pattern: TBLLinkMsgViewer_yyyyMMdd_HH_NNN
        Assert.Matches(@"^TBLLinkMsgViewer_\d{8}_\d{2}_\d{3}$", name);
    }

    [Fact]
    public void AddLog_FileContainsFormattedEntry()
    {
        _sut.AddLog("written to file");
        _sut.Dispose();

        var content = File.ReadAllText(Directory.GetFiles(_tempDir, "*.log").Single());
        Assert.Contains("written to file", content);
    }

    [Fact]
    public void AddLog_MultipleMessages_AllWrittenToSameFile()
    {
        _sut.AddLog("a");
        _sut.AddLog("b");
        _sut.AddLog("c");
        _sut.Dispose();

        var content = File.ReadAllText(Directory.GetFiles(_tempDir, "*.log").Single());
        Assert.Contains("a", content);
        Assert.Contains("b", content);
        Assert.Contains("c", content);
    }

    // ── Sequence numbering ───────────────────────────────────────────────

    [Fact]
    public void NewInstance_ExistingFile_CreatesNextSequenceFile()
    {
        // First instance writes a file.
        _sut.AddLog("first run");
        _sut.Dispose();

        // Second instance should find the existing file and create a new one.
        using var sut2 = new LogService(_tempDir);
        sut2.AddLog("second run");
        sut2.Dispose();

        var files = Directory.GetFiles(_tempDir, "*.log");
        Assert.Equal(2, files.Length);
    }
}
