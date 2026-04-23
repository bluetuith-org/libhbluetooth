namespace HBluetoothLib.Base.Sockets;

public record SocketOptionsBase
{
    public required Guid ServiceUuid;
    public required string ServiceName;
}
