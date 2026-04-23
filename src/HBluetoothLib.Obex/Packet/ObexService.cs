using HBluetoothLib.Base.Models;
using HBluetoothLib.Base.Sockets;

namespace HBluetoothLib.Obex.Packet;

public abstract record ObexService
{
    public abstract Guid ServiceGuid { get; }

    public abstract string ServiceName { get; }

    public abstract byte[] ServiceUuidBytes { get; }

    public abstract SocketOptions GetServiceSocketOptions(DeviceId id);

    public abstract SocketListenerOptions GetServiceSocketListenerOptions();
}
