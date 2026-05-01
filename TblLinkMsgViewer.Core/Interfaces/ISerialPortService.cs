using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Interfaces;

/// <summary>
/// Abstraction over a serial port so the ViewModel can be tested without real hardware.
/// </summary>
public interface ISerialPortService : IDisposable
{
    /// <summary>Whether the port is currently open.</summary>
    bool IsOpen { get; }

    /// <summary>
    /// Raised on a background thread whenever a complete hex-encoded byte sequence is received.
    /// The argument is a space-separated HEX string (e.g. "12 34 A5 0F 3C C0").
    /// </summary>
    event EventHandler<string> HexDataReceived;

    /// <summary>Opens the port using <paramref name="settings"/>.</summary>
    /// <exception cref="InvalidOperationException">Port is already open.</exception>
    /// <exception cref="System.IO.IOException">Port could not be opened.</exception>
    void Open(SerialPortSettings settings);

    /// <summary>Closes the port if it is open.</summary>
    void Close();

    /// <summary>Returns the names of available serial ports on the current machine.</summary>
    string[] GetAvailablePorts();
}
