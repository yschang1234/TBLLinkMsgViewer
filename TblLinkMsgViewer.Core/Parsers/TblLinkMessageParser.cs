using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Parsers;

/// <summary>
/// Parses a fixed-length 15-byte TBL Link output message.
/// Values are restored with low-nibble-first logic because high nibbles can include processing traces.
/// </summary>
public class TblLinkMessageParser : IMessageParser
{
    public const int RequiredLength = 15;
    public const byte RequiredHeader = 0x6C;

    // Generic data-bit labels (Bit0..Bit7)
    private static readonly string[] GenericBitLabels =
        Enumerable.Range(0, 8).Select(i => $"Bit{i}").ToArray();

    // -------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------

    public TblLinkMessage ParseHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            throw new ArgumentException("HEX input must not be empty.", nameof(hex));

        // Accept both spaced and compact hex.
        string normalized = hex.Replace(" ", "").Replace("-", "").Trim();

        if (normalized.Length == 0)
            throw new ArgumentException("HEX input contains no valid characters.", nameof(hex));

        if (normalized.Length % 2 != 0)
            throw new ArgumentException("HEX string has an odd number of characters.", nameof(hex));

        byte[] bytes;
        try
        {
            bytes = Convert.FromHexString(normalized);
        }
        catch (FormatException ex)
        {
            throw new ArgumentException($"HEX string contains invalid characters: {ex.Message}", nameof(hex), ex);
        }

        return Parse(bytes);
    }

    public TblLinkMessage Parse(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length < RequiredLength)
            throw new ArgumentException(
                $"Message too short. Expected at least {RequiredLength} bytes, got {data.Length}.",
                nameof(data));

        if (data[0] != RequiredHeader)
            throw new ArgumentException(
                $"Invalid frame header. Expected 0x{RequiredHeader:X2}, got 0x{data[0]:X2}.",
                nameof(data));

        byte codeByteA = (byte)(((data[2] & 0x03) << 4) | (data[1] & 0x0F));
        byte codeByteB = (byte)(data[3] & 0x0F);

        byte scanMask = RestoreLowNibbleByte(data[4], data[5]);
        byte scanConfig = RestoreLowNibbleByte(data[8], data[9]);
        byte dataHi = RestoreLowNibbleByte(data[10], data[11]);
        byte dataLo = (byte)(((data[13] & 0x01) << 4) | (data[12] & 0x0F));

        byte runtimeFlags = (byte)((((data[13] >> 2) & 0x07) << 2) | ((data[2] >> 6) & 0x03));

        return new TblLinkMessage
        {
            TfmAddress = BuildField(
                "TFM Address",
                codeByteA,
                "CodeByteA restored from B1 low nibble and B2 low 2 bits.",
                GenericBitLabels),

            TfmConfiguration = BuildField(
                "TFM Configuration",
                codeByteB,
                $"CodeByteB restored from B3 low nibble. ScanConfig=0x{scanConfig:X2}.",
                GenericBitLabels),

            SsiReceiveDataBits = BuildField(
                "SSI RX Data Bits",
                dataHi,
                "DataHi restored from B10/B11 low nibbles.",
                GenericBitLabels),

            SsiReceiveStatusBits = BuildField(
                "SSI RX Status Bits",
                dataLo,
                "DataLo restored from B12 low nibble plus B13 bit0 extension.",
                GenericBitLabels),

            SsiTransmitDataBits = BuildField(
                "SSI TX Data Bits",
                scanMask,
                "ScanMask restored from B4/B5 low nibbles.",
                GenericBitLabels),

            SsiTransmitStatusBits = BuildField(
                "SSI TX Status Bits",
                runtimeFlags,
                "RuntimeFlags partial field restored from B2 bits6-7 and B13 bits2-4.",
                GenericBitLabels),
        };
    }

    // -------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------

    private static byte RestoreLowNibbleByte(byte lowNibbleSource, byte highNibbleSource) =>
        (byte)(((highNibbleSource & 0x0F) << 4) | (lowNibbleSource & 0x0F));

    private static ParsedField BuildField(string name, byte value, string description, string[] bitLabels)
    {
        var bits = new List<BitInfo>(8);
        for (int i = 0; i < 8; i++)
        {
            bits.Add(new BitInfo
            {
                BitIndex = i,
                IsOn = (value & (1 << i)) != 0,
                Label = bitLabels.Length > i ? bitLabels[i] : $"Bit{i}",
                Description = bitLabels.Length > i ? bitLabels[i] : $"Bit{i}",
            });
        }

        return new ParsedField
        {
            Name = name,
            RawValue = value,
            Description = description,
            Bits = bits,
        };
    }
}
