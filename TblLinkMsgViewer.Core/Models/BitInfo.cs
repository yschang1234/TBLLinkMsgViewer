namespace TblLinkMsgViewer.Core.Models;

/// <summary>
/// Represents the state and meaning of a single bit within a byte field.
/// </summary>
public class BitInfo
{
    public int BitIndex { get; init; }       // 0–7
    public bool IsOn { get; init; }
    public string Label { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    public string State => IsOn ? "ON" : "OFF";
}
