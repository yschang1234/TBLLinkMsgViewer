using TblLinkMsgViewer.Core.Parsers;

namespace TblLinkMsgViewer.Tests.ParserTests;

public class TblLinkMessageParserTests
{
    private readonly TblLinkMessageParser _parser = new();

    // -------------------------------------------------------------------
    // Happy path – space-separated HEX
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_SpaceSeparated_ReturnsCorrectFields()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");

        Assert.Equal(0x12, msg.TfmAddress.RawValue);
        Assert.Equal(0x34, msg.TfmConfiguration.RawValue);
        Assert.Equal(0xA5, msg.SsiReceivedDataBits.RawValue);
        Assert.Equal(0x0F, msg.SsiReceivedStatusBits.RawValue);
        Assert.Equal(0x3C, msg.SsiSendDataBits.RawValue);
        Assert.Equal(0xC0, msg.SsiSendStatusBits.RawValue);
    }

    // -------------------------------------------------------------------
    // Happy path – compact (no spaces) HEX
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_Compact_ReturnsCorrectFields()
    {
        var msg = _parser.ParseHex("1234A50F3CC0");

        Assert.Equal(0x12, msg.TfmAddress.RawValue);
        Assert.Equal(0xC0, msg.SsiSendStatusBits.RawValue);
    }

    // -------------------------------------------------------------------
    // Lower-case HEX
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_LowerCase_ReturnsCorrectFields()
    {
        var msg = _parser.ParseHex("1234a50f3cc0");

        Assert.Equal(0xA5, msg.SsiReceivedDataBits.RawValue);
    }

    // -------------------------------------------------------------------
    // AllFields count
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_AllFields_ReturnsSixFields()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        Assert.Equal(6, msg.AllFields.Count);
    }

    // -------------------------------------------------------------------
    // Bit decomposition
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_SsiReceivedDataBits_CorrectBits()
    {
        // 0xA5 = 1010_0101
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        var bits = msg.SsiReceivedDataBits.Bits;

        Assert.Equal(8, bits.Count);
        Assert.True(bits[0].IsOn);   // Bit0 = 1
        Assert.False(bits[1].IsOn);  // Bit1 = 0
        Assert.True(bits[2].IsOn);   // Bit2 = 1
        Assert.False(bits[3].IsOn);  // Bit3 = 0
        Assert.False(bits[4].IsOn);  // Bit4 = 0
        Assert.True(bits[5].IsOn);   // Bit5 = 1
        Assert.False(bits[6].IsOn);  // Bit6 = 0
        Assert.True(bits[7].IsOn);   // Bit7 = 1
    }

    [Fact]
    public void ParseHex_SsiReceivedStatusBits_BitLabels()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        var bits = msg.SsiReceivedStatusBits.Bits;

        Assert.Equal("Command Valid", bits[0].Label);
        Assert.Equal("Link-A RX OK", bits[1].Label);
        Assert.Equal("Link-B RX OK", bits[2].Label);
        Assert.Equal("Control Permitted", bits[3].Label);
    }

    [Fact]
    public void ParseHex_SsiSendStatusBits_BitLabels()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        var bits = msg.SsiSendStatusBits.Bits;

        Assert.Equal("TFM Normal", bits[0].Label);
        Assert.Equal("Field Device OK", bits[1].Label);
        Assert.Equal("Link-A TX OK", bits[2].Label);
        Assert.Equal("Link-B TX OK", bits[3].Label);
        Assert.Equal("Config Error", bits[4].Label);
        Assert.Equal("Comm Error", bits[5].Label);
        Assert.Equal("Internal Diag Error", bits[6].Label);
        Assert.Equal("Fail-Safe Active", bits[7].Label);
    }

    // -------------------------------------------------------------------
    // Formatted value properties
    // -------------------------------------------------------------------

    [Fact]
    public void ParseHex_HexValueProperty_FormattedCorrectly()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        Assert.Equal("0x12", msg.TfmAddress.HexValue);
        Assert.Equal("0xA5", msg.SsiReceivedDataBits.HexValue);
    }

    [Fact]
    public void ParseHex_BinaryValueProperty_FormattedCorrectly()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        // 0xA5 = 165 = 1010_0101
        Assert.Equal("10100101", msg.SsiReceivedDataBits.BinaryValue);
    }

    [Fact]
    public void ParseHex_DecimalValueProperty_Correct()
    {
        var msg = _parser.ParseHex("12 34 A5 0F 3C C0");
        Assert.Equal(0x12, msg.TfmAddress.DecimalValue);
        Assert.Equal(0xC0, msg.SsiSendStatusBits.DecimalValue);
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
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("GG HH II JJ KK LL"));
    }

    [Fact]
    public void ParseHex_OddLength_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("123"));
    }

    [Fact]
    public void ParseHex_TooShort_ThrowsArgumentException()
    {
        // Only 3 bytes – needs 6
        Assert.Throws<ArgumentException>(() => _parser.ParseHex("12 34 A5"));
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
