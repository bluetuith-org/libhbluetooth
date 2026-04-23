using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Base.Sockets;

public record SocketOptions : SocketOptionsBase
{
    public required DeviceId Id;
}
