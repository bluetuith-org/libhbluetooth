using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Obex.Global;
using HBluetoothLib.Obex.Packet;

namespace HBluetoothLib.Obex.Profiles.Opp;

public static class ObjectPush
{
    internal const ushort MinimumClientPacketSize = 256;

    internal static readonly ObexService Id = new OppService();

    internal static ulong GlobalSessionNumber => Interlocked.Increment(ref field);

    public static void PublishNativeEvent(INativeEventHandler eventHandler, OppData data)
    {
        var unmanagedData = data.ToUnmanaged();

        ObexEventHandler.PublishNativeObexEvent(eventHandler, data.Action, ref unmanagedData);
    }
}
