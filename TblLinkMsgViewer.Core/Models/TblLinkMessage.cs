namespace TblLinkMsgViewer.Core.Models;

/// <summary>
/// Contains GUI-focused parsed fields restored from a 15-byte TBL Link frame.
/// </summary>
public class TblLinkMessage
{
    public ParsedField TfmAddress { get; init; } = new();
    public ParsedField TfmConfiguration { get; init; } = new();
    public ParsedField SsiReceiveDataBits { get; init; } = new();
    public ParsedField SsiReceiveStatusBits { get; init; } = new();
    public ParsedField SsiTransmitDataBits { get; init; } = new();
    public ParsedField SsiTransmitStatusBits { get; init; } = new();

    public IReadOnlyList<ParsedField> AllFields =>
    [
        TfmAddress,
        TfmConfiguration,
        SsiReceiveDataBits,
        SsiReceiveStatusBits,
        SsiTransmitDataBits,
        SsiTransmitStatusBits,
    ];
}
