using System.IO.Ports;
using System.Text;
using TblLinkMsgViewer.Core.Interfaces;
using TblLinkMsgViewer.Core.Models;

namespace TblLinkMsgViewer.Core.Services;

/// <summary>
/// Wraps <see cref="System.IO.Ports.SerialPort"/> and converts received bytes into
/// space-separated HEX strings that are forwarded via <see cref="HexDataReceived"/>.
/// </summary>
public sealed class SerialPortService : ISerialPortService
{
    private SerialPort? _port;
    private readonly List<byte> _buffer = [];

    public bool IsOpen => _port?.IsOpen ?? false;

    public event EventHandler<string>? HexDataReceived;

    public void Open(SerialPortSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (IsOpen)
            throw new InvalidOperationException("Port is already open.");

        if (string.IsNullOrWhiteSpace(settings.PortName))
            throw new ArgumentException("Port name must not be empty.", nameof(settings));

        SerialPort? candidate = null;
        try
        {
            candidate = new SerialPort(
                settings.PortName,
                settings.BaudRate,
                settings.Parity,
                settings.DataBits,
                settings.StopBits)
            {
                Handshake = settings.Handshake,
                ReadTimeout = SerialPort.InfiniteTimeout,
                WriteTimeout = 500,
            };

            candidate.DataReceived += OnDataReceived;
            candidate.Open();
            _port = candidate;
        }
        catch
        {
            if (candidate is not null)
            {
                candidate.DataReceived -= OnDataReceived;
                candidate.Dispose();
            }

            throw;
        }
    }

    public void Close()
    {
        if (_port is null) return;
        _port.DataReceived -= OnDataReceived;
        if (_port.IsOpen)
            _port.Close();
        _port.Dispose();
        _port = null;
        _buffer.Clear();
    }

    public string[] GetAvailablePorts() => SerialPort.GetPortNames();

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (_port is null || !_port.IsOpen) return;

        try
        {
            int bytesToRead = _port.BytesToRead;
            var chunk = new byte[bytesToRead];
            _port.Read(chunk, 0, bytesToRead);
            _buffer.AddRange(chunk);

            // Emit all complete bytes accumulated so far as a hex string.
            if (_buffer.Count > 0)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < _buffer.Count; i++)
                {
                    if (i > 0) sb.Append(' ');
                    sb.Append(_buffer[i].ToString("X2"));
                }
                _buffer.Clear();

                // Never let subscriber exceptions tear down the process from a background serial thread.
                try
                {
                    HexDataReceived?.Invoke(this, sb.ToString());
                }
                catch
                {
                    // Ignore subscriber errors to keep serial I/O loop alive.
                }
            }
        }
        catch (IOException)
        {
            // Swallow I/O errors that can occur when the port is closed mid-read.
        }
        catch (InvalidOperationException)
        {
            // Swallow errors that occur if the port is disposed while we are reading.
        }
        catch
        {
            // Defensive catch: serial drivers can throw non-IO exceptions on unstable links.
        }
    }

    public void Dispose() => Close();
}
