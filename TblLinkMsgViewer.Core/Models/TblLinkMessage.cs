namespace TblLinkMsgViewer.Core.Models;

/// <summary>
/// Contains all parsed fields from a TBL Link output message.
/// </summary>
public class TblLinkMessage
{
    public ParsedField TfmAddress { get; init; } = new();
    public ParsedField TfmConfiguration { get; init; } = new();
    public ParsedField SsiReceivedDataBits { get; init; } = new();
    public ParsedField SsiReceivedStatusBits { get; init; } = new();
    public ParsedField SsiSendDataBits { get; init; } = new();
    public ParsedField SsiSendStatusBits { get; init; } = new();

    public IReadOnlyList<ParsedField> AllFields =>
    [
        TfmAddress,
        TfmConfiguration,
        SsiReceivedDataBits,
        SsiReceivedStatusBits,
        SsiSendDataBits,
        SsiSendStatusBits,
    ];
}
