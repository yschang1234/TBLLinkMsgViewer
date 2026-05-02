using TblLinkMsgViewer.Core.Parsers;

namespace TblLinkMsgViewer.Tests.ParserTests;

public class TblLinkMessageParserTests
{
    private readonly TblLinkMessageParser _parser = new();
    private const string ValidFrameHex = "6C 2D CC 1E FF FF 00 00 00 00 FF FF 00 E1 00";

    [Fact]
    public void ParseHex_ReferenceFrame_RestoresExpectedGuiValues()
    {
        var msg = _parser.ParseHex(ValidFrameHex);

        Assert.Equal(0x0D, msg.TfmAddress.RawValue);
        Assert.Equal(0x0E, msg.TfmConfiguration.RawValue);
        Assert.Equal(0xFF, msg.SsiReceiveDataBits.RawValue);
        Assert.Equal(0x10, msg.SsiReceiveStatusBits.RawValue);
        Assert.Equal(0xFF, msg.SsiTransmitDataBits.RawValue);
        Assert.Equal(0x03, msg.SsiTransmitStatusBits.RawValue);
    }

    [Fact]
    public void ParseHex_Compact_ReturnsRestoredFields()
    {
        var msg = _parser.ParseHex("6C2DCC1EFFFF00000000FFFF00E100");

        Assert.Equal(0x0D, msg.TfmAddress.RawValue);
        Assert.Equal(0x03, msg.SsiTransmitStatusBits.RawValue);
    }

    [Fact]
    public void ParseHex_LowerCase_ReturnsRestoredFields()
    {
        var msg = _parser.ParseHex("6c2dcc1effff00000000ffff00e100");

        Assert.Equal(0x10, msg.SsiReceiveStatusBits.RawValue);
    }

    [Fact]
    public void ParseHex_AllFields_ReturnsSixGuiFields()
    {
        var msg = _parser.ParseHex(ValidFrameHex);
        Assert.Equal(6, msg.AllFields.Count);
    }

    [Fact]
    public void ParseHex_SsiReceiveStatusBits_CorrectBits()
    {
        var msg = _parser.ParseHex(ValidFrameHex);
        var bits = msg.SsiReceiveStatusBits.Bits;

        Assert.Equal(8, bits.Count);
        Assert.False(bits[0].IsOn);
        Assert.False(bits[1].IsOn);
        Assert.False(bits[2].IsOn);
        Assert.False(bits[3].IsOn);
        Assert.True(bits[4].IsOn);
        Assert.False(bits[5].IsOn);
        Assert.False(bits[6].IsOn);
        Assert.False(bits[7].IsOn);
    }

    [Fact]
    public void ParseHex_TfmConfigurationDescription_ContainsScanConfig()
    {
        var msg = _parser.ParseHex(ValidFrameHex);
        Assert.Contains("ScanConfig=0x00", msg.TfmConfiguration.Description);
    }

    [Fact]
    public void ParseHex_HexValueProperty_FormattedCorrectly()
    {
        var msg = _parser.ParseHex(ValidFrameHex);
        Assert.Equal("0x0D", msg.TfmAddress.HexValue);
        Assert.Equal("0x10", msg.SsiReceiveStatusBits.HexValue);
    }

    [Fact]
    public void ParseHex_BinaryValueProperty_FormattedCorrectly()
    {
        var msg = _parser.ParseHex(ValidFrameHex);
        Assert.Equal("00010000", msg.SsiReceiveStatusBits.BinaryValue);
    }

    [Fact]
    public void ParseHex_DecimalValueProperty_Correct()
    {
        var msg = _parser.ParseHex(ValidFrameHex);
        Assert.Equal(13, msg.TfmAddress.DecimalValue);
        Assert.Equal(3, msg.SsiTransmitStatusBits.DecimalValue);
    }

    // -------------------------------------------------------------------
    // Error cases
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_EmptyString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex(string.Empty));
    }

    [Fact]
    public void ParseHex_WhitespaceOnly_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("   "));
    }

    [Fact]
    public void ParseHex_InvalidCharacters_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("GG 25 82 34 56 78 00 00 1A 2B 3C 4D 5E 19 00"));
    }

    [Fact]
    public void ParseHex_OddLength_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("123"));
    }

    [Fact]
    public void ParseHex_TooShort_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("6C 25 82 34"));
    }

    [Fact]
    public void ParseHex_InvalidHeader_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("00 25 82 34 56 78 00 00 1A 2B 3C 4D 5E 19 00"));
    }

    [Fact]
    public void Parse_NullData_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _parser.Parse(null!));
    }

    [Fact]
    public void Parse_TooShortArray_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.Parse([0x01, 0x02]));
    }
}
