using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Platform.Windows.Adapters;
using Nefarius.Utilities.Bluetooth;
using Proto.Promises;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Networking.Sockets;

namespace HBluetoothLib.Platform.Windows.WinRT.Sockets;

public partial class WindowsSocket : ISocket
{
    private StreamSocket _socket;
    private readonly Guid _serviceUuid;
    private readonly bool _isConnected;

    private BluetoothDevice _device;

    private bool _disposed;

    private BluetoothDevice Device
    {
        get
        {
            if (_device != null)
            {
                return _device;
            }

            try
            {
                _device = BluetoothDevice
                    .FromBluetoothAddressAsync(Id.DeviceAddress.Value)
                    .RunSync();
                _device.ConnectionStatusChanged += DeviceOnConnectionStatusChanged;
            }
            catch
            {
                _device = null;
            }

            return _device;
        }
        set => _device = value;
    }

    public int Mtu => 0;
    public event Action<bool> ConnectionStatusEvent;
    public bool CanSubscribeToEvents => Device != null;

    public DeviceId Id { get; }
    public ISocketStreamReader Reader { get; private set; }
    public ISocketStreamWriter Writer { get; private set; }

    public WindowsSocket(SocketOptions options)
    {
        Id = options.Id;
        _serviceUuid = options.ServiceUuid;
        _socket = new StreamSocket();
    }

    public WindowsSocket(StreamSocket socket, Guid serviceUuid)
    {
        _socket = socket;
        _serviceUuid = serviceUuid;

        var rawName = socket.Information.RemoteAddress.RawName;

        if (
            !BluetoothAddress.TryParse(
                rawName.AsSpan()[1..(rawName.Length - 1)],
                out var deviceAddress
            )
        )
        {
            throw new System.InvalidOperationException("No Device Address");
        }

        if (!HostRadio.GetAddress(out var adapterAddress))
        {
            throw new System.InvalidOperationException("No Adapter Address");
        }

        _ = DeviceId.FromValues(deviceAddress.Value, adapterAddress, out var deviceId);
        Id = deviceId;

        Reader = new WindowsSocketStreamReader(_socket.InputStream);
        Writer = new WindowsSocketStreamWriter(_socket.OutputStream);

        _isConnected = true;
    }

    public async Promise<HbError> ConnectAsync()
    {
        if (_isConnected)
        {
            return DeviceErrors.AlreadyConnected;
        }

        try
        {
            if (Device == null)
            {
                return DeviceErrors.NotFound;
            }

            var services = await Device.GetRfcommServicesAsync();
            if (services == null || services.Services.Count == 0)
            {
                return SocketErrors.ServiceNotExist;
            }

            var service = services.Services.FirstOrDefault(s => s.ServiceId.Uuid == _serviceUuid);
            if (service == null)
            {
                return SocketErrors.ServiceNotExist;
            }

            var access = await service.RequestAccessAsync();
            if (access != DeviceAccessStatus.Allowed)
            {
                return SocketErrors.NotAuthorized;
            }

            await _socket.ConnectAsync(
                service.ConnectionHostName,
                service.ConnectionServiceName,
                SocketProtectionLevel.BluetoothEncryptionAllowNullAuthentication
            );

            Reader = new WindowsSocketStreamReader(_socket.InputStream);
            Writer = new WindowsSocketStreamWriter(_socket.OutputStream);
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return LibraryErrors.UnknownError.WithException(ex);
        }

        return HbSuccess.Ok;
    }

    private void DeviceOnConnectionStatusChanged(BluetoothDevice sender, object args) =>
        ConnectionStatusEvent?.Invoke(
            sender.ConnectionStatus == BluetoothConnectionStatus.Connected
        );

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
            if (Device != null)
            {
                Device.ConnectionStatusChanged -= DeviceOnConnectionStatusChanged;
            }

            if (disposing)
            {
                Device?.Dispose();
                Device = null!;

                Writer?.Dispose();
                Writer = null!;

                Reader?.Dispose();
                Reader = null;

                _socket?.Dispose();
                _socket = null!;
            }
        }
        catch
        {
            // ignored
        }
    }
}
