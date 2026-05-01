using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Interfaces;

/// <summary>
/// Abstraction for parsing a raw byte array into a <see cref="TblLinkMessage"/>.
/// Swap this implementation when the real protocol document becomes available.
/// </summary>
public interface IMessageParser
{
    /// <summary>
    /// Parses the supplied byte array and returns a <see cref="TblLinkMessage"/>.
    /// </summary>
    /// <param name="data">Raw bytes of the TBL Link message.</param>
    /// <returns>Parsed message.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="data"/> is too short or otherwise invalid.
    /// </exception>
    TblLinkMessage Parse(byte[] data);

    /// <summary>
    /// Convenience overload: parses a HEX string (space-separated or compact).
    /// </summary>
    TblLinkMessage ParseHex(string hex);
}
