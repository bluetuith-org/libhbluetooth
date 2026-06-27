using System.IO.Pipelines;
using DotNext.Threading.Tasks;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Platform.macOS.Devices;
using IOBluetooth;
using Proto.Promises;
using ArgumentNullException = System.ArgumentNullException;

namespace HBluetoothLib.Platform.macOS.Sockets;

public class MacOsSocket : RfcommChannelDelegate, ISocket
{
    private readonly SocketOptions _options;

    private RfcommChannel _rfcommChannel;
    private Pipe _inputPipe = new();
    private readonly TaskCompletionSource<bool> _socketOpenComplete = new();

    private bool _disposed;

    private Guid Service => _options.ServiceUuid;

    public DeviceId Id => _options.Id;

    public int Mtu { get; private set; } = 256;

    private MacOsStreamReader _reader;
    public ISocketStreamReader Reader =>
        _reader ?? throw new NullReferenceException("Reader is not initialized");

    private MacOsStreamWriter _writer;
    public ISocketStreamWriter Writer =>
        _writer ?? throw new NullReferenceException("Writer is not initialized");

    public bool CanSubscribeToEvents => Reader != null && Writer != null;
    public event Action<bool> ConnectionStatusEvent;

    public MacOsSocket(SocketOptions options)
    {
        _options = options;
        _rfcommChannel = null!;
    }

    internal MacOsSocket(RfcommChannel channel, Guid serviceUuid, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(channel);

        var device = channel.Device;
        if (device is not { IsPaired: true, IsConnected: true })
            throw new ArgumentException($"{nameof(device)} is not connected");

        _options = new SocketOptions
        {
            Id = device.GetDeviceId(),
            ServiceUuid = serviceUuid,
            ServiceName = serviceName,
        };

        _rfcommChannel = channel;
        _reader = new MacOsStreamReader(_inputPipe.Reader);
        _writer = new MacOsStreamWriter(_rfcommChannel);
        _rfcommChannel.Delegate = this;

        Mtu = channel.Mtu < 256 ? 256 : channel.Mtu;
    }

    public async Promise<HbError> ConnectAsync()
    {
        var service = Service;
        var nativeUuid = service.ToNativeUuid();

        if (!BluetoothDevice.FromDeviceId(Id, out var device))
            return DeviceErrors.NotFound;

        if (!device.IsPaired)
            return DeviceErrors.NotPaired;

        if (!device.IsConnected)
        {
            var callBack = new ConnectionAsyncCallBack();
            var openConnectionResult = device.OpenConnection(callBack);

            var error = callBack.ResolveConnectionStatus(openConnectionResult);
            if (error != HbSuccess.Ok)
                return error;
        }

        var serviceRecord = device.GetServiceRecordForUuid(nativeUuid);
        if (serviceRecord == null)
        {
            return SocketErrors.ServiceNotExist;
        }

        var ret = serviceRecord.GetRFCOMMChannelID(out var channelId);
        if (ret != 0)
        {
            return SocketErrors.ServiceChannelNotFound.WithAdditionalInformation(
                $"Channel ID: {channelId}, Result: {ret}"
            );
        }

        ret = device.OpenRfcommChannelAsync(out _rfcommChannel, channelId, this);
        if (ret != 0 || !await _socketOpenComplete.Task)
        {
            return SocketErrors.ServiceChannelOpenError.WithAdditionalInformation(
                $"RFCOMM channel open result: {ret}"
            );
        }

        Mtu = _rfcommChannel.Mtu;
        _reader = new MacOsStreamReader(_inputPipe.Reader);
        _writer = new MacOsStreamWriter(_rfcommChannel);

        return HbSuccess.Ok;
    }

    private void ConnectionStatus(bool connected)
    {
        ConnectionStatusEvent?.Invoke(connected);
    }

    public override void RfcommChannelOpenComplete(RfcommChannel rfcommChannel, int error)
    {
        if (!_socketOpenComplete.Task.IsCompleted)
            _socketOpenComplete.TrySetResult(error == 0);
    }

    public override void RfcommChannelClosed(RfcommChannel rfcommChannel)
    {
        Dispose(true);
    }

    public override void RfcommChannelData(
        RfcommChannel rfcommChannel,
        IntPtr dataPointer,
        UIntPtr dataLength
    )
    {
        try
        {
            unsafe
            {
                var span = new Span<byte>(dataPointer.ToPointer(), (int)dataLength);

                var memory = _inputPipe.Writer.GetSpan(span.Length);
                span.CopyTo(memory);

                _inputPipe.Writer.Advance(span.Length);

                _inputPipe.Writer.FlushAsync().Wait();
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            Dispose(true);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            _rfcommChannel?.CloseChannel();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }

        if (disposing)
        {
            ConnectionStatus(false);
            ConnectionStatusEvent = null;

            _inputPipe?.Reader.Complete();
            _inputPipe?.Writer.Complete();
            _inputPipe = null!;

            _rfcommChannel?.Dispose();
            _rfcommChannel = null!;

            _reader?.Dispose();
            _reader = null;

            _writer?.Dispose();
            _writer = null;
        }

        base.Dispose(disposing);
    }
}
