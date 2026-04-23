using HBluetoothLib.Base.Models;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Obex.Packet;

namespace HBluetoothLib.Obex.Profiles.Opp;

public sealed record OppService : ObexService
{
    private const byte ChannelId = 0x0a;

    private static readonly Guid OppServiceUuid = new("00001105-0000-1000-8000-00805F9B34FB");

    public override Guid ServiceGuid => OppServiceUuid;
    public override string ServiceName => "Object Push Service";

    public override byte[] ServiceUuidBytes { get; } = [];

    public override SocketOptions GetServiceSocketOptions(DeviceId id) =>
        new()
        {
            Id = id,
            ServiceUuid = OppServiceUuid,
            ServiceName = ServiceName,
        };

    public override SocketListenerOptions GetServiceSocketListenerOptions() =>
        new()
        {
            ServiceUuid = OppServiceUuid,
            ServiceName = ServiceName,
            ChannelId = ChannelId,
        };
}
