using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Parsers;

/// <summary>
/// Parses a fixed-length 6-byte TBL Link output message using the temporary
/// byte-mapping defined in the specification.
///
/// Byte layout:
///   0 – TFM Address
///   1 – TFM Configuration
///   2 – Data Bits Received From SSI
///   3 – Status Bits Received From SSI
///   4 – Data Bits To Send To SSI
///   5 – Status Bits To Send To SSI
/// </summary>
public class TblLinkMessageParser : IMessageParser
{
    public const int RequiredLength = 6;

    // Bit labels for "Status Bits Received From SSI" (Byte 3)
    private static readonly string[] SsiReceivedStatusBitLabels =
    [
        "Command Valid",       // Bit0
        "Link-A RX OK",        // Bit1
        "Link-B RX OK",        // Bit2
        "Control Permitted",   // Bit3
        "Reserved",            // Bit4
        "Reserved",            // Bit5
        "Reserved",            // Bit6
        "Reserved",            // Bit7
    ];

    // Bit labels for "Status Bits To Send To SSI" (Byte 5)
    private static readonly string[] SsiSendStatusBitLabels =
    [
        "TFM Normal",          // Bit0
        "Field Device OK",     // Bit1
        "Link-A TX OK",        // Bit2
        "Link-B TX OK",        // Bit3
        "Config Error",        // Bit4
        "Comm Error",          // Bit5
        "Internal Diag Error", // Bit6
        "Fail-Safe Active",    // Bit7
    ];

    // Generic data-bit labels (Bit7..Bit0)
    private static readonly string[] GenericBitLabels =
        Enumerable.Range(0, 8).Select(i => $"Bit{i}").ToArray();

    // -------------------------------------------------------------------
    // Public API
    // -------------------------------------------------------------------

    public TblLinkMessage ParseHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            throw new ArgumentException("HEX input must not be empty.", nameof(hex));

        // Accept both "12 34 A5 0F 3C C0" and "1234A50F3CC0"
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

        return new TblLinkMessage
        {
            TfmAddress = BuildField("TFM Address", data[0],
                "Currently operating TFM configuration address", GenericBitLabels),

            TfmConfiguration = BuildField("TFM Configuration", data[1],
                "TFM configuration state set via Config Board", GenericBitLabels),

            SsiReceivedDataBits = BuildField("SSI Received Data Bits", data[2],
                "Actual control command data sent from SSI to this TFM", GenericBitLabels),

            SsiReceivedStatusBits = BuildField("SSI Received Status Bits", data[3],
                "Status information sent together with control command from SSI",
                SsiReceivedStatusBitLabels),

            SsiSendDataBits = BuildField("SSI Send Data Bits", data[4],
                "Field-device status response that TFM reports back to SSI", GenericBitLabels),

            SsiSendStatusBits = BuildField("SSI Send Status Bits", data[5],
                "TFM health / link diagnostic status reported to SSI",
                SsiSendStatusBitLabels),
        };
    }

    // -------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------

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
