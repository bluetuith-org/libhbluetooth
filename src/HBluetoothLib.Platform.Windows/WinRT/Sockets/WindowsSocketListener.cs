using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Sockets;
using Proto.Promises;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Networking.Sockets;

namespace HBluetoothLib.Platform.Windows.WinRT.Sockets;

public partial class WindowsSocketListener(SocketListenerOptions options) : ISocketListener
{
    private StreamSocketListener _socketListener = new();
    private RfcommServiceProvider _serviceProvider;

    private bool _disposed;

    public event Action<ISocket> OnConnected;

    public async Promise<HbError> StartAdvertisingAsync()
    {
        try
        {
            _socketListener.ConnectionReceived += SocketListenerOnConnectionReceived;
            _serviceProvider = await RfcommServiceProvider.CreateAsync(
                RfcommServiceId.FromUuid(options.ServiceUuid)
            );

            await _socketListener.BindServiceNameAsync(
                _serviceProvider.ServiceId.AsString(),
                SocketProtectionLevel.BluetoothEncryptionWithAuthentication
            );
            _serviceProvider.StartAdvertising(_socketListener);
        }
        catch (Exception ex)
        {
            Dispose();

            ExceptionLogger.Log(ex);
            return LibraryErrors.UnknownError.WithException(ex);
        }

        return HbSuccess.Ok;
    }

    private void SocketListenerOnConnectionReceived(
        StreamSocketListener sender,
        StreamSocketListenerConnectionReceivedEventArgs args
    ) => OnConnected?.Invoke(new WindowsSocket(args.Socket, options.ServiceUuid));

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            _serviceProvider?.StopAdvertising();
            _serviceProvider = null;

            if (_socketListener != null)
            {
                _socketListener.ConnectionReceived -= SocketListenerOnConnectionReceived;
            }

            if (disposing)
            {
                _socketListener?.Dispose();
                _socketListener = null;
            }
        }
        catch
        {
            // ignored
        }
    }
}
