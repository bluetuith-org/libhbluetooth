using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Sockets;

namespace HBluetoothLib.Obex.Global;

public interface IObexManager : IObexSettings
{
    EventMonitor Monitor { get; }

    (ISocket, HbError) CreateSocket(SocketOptions options);
    (ISocketListener, HbError) CreateSocketListener(SocketListenerOptions options);
}
