using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Models;
using Proto.Promises;

namespace HBluetoothLib.Base.Sockets;

public interface ISocket : IDisposable
{
    DeviceId Id { get; }

    int Mtu { get; }

    event Action<bool> ConnectionStatusEvent;
    bool CanSubscribeToEvents { get; }

    ISocketStreamReader Reader { get; }
    ISocketStreamWriter Writer { get; }

    Promise<HbError> ConnectAsync();
}
