namespace TblLinkMsgViewer.Core.Models;

/// <summary>
/// Represents a single parsed field extracted from the TBL Link message.
/// </summary>
public class ParsedField
{
    public string Name { get; init; } = string.Empty;
    public byte RawValue { get; init; }
    public string HexValue => $"0x{RawValue:X2}";
    public string BinaryValue => Convert.ToString(RawValue, 2).PadLeft(8, '0');
    public int DecimalValue => RawValue;
    public string Description { get; init; } = string.Empty;
    public IReadOnlyList<BitInfo> Bits { get; init; } = [];
}
