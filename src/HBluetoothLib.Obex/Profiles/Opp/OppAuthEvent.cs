using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Obex.Global;

namespace HBluetoothLib.Obex.Profiles.Opp;

public sealed record OppAuthEvent : ObexAuthEvent
{
    protected override AuthEventType EventType => AuthEventType.ObjectPush;
    protected override AuthType AuthType => AuthType.AuthorizeTransfer;
    protected override AuthReplyMethod Method => AuthReplyMethod.ReplyConfirm;

    private readonly OppData _oppData;

    public OppAuthEvent(OppData oppData, INativeEventHandler monitor, TimeSpan timeout)
        : base(monitor, timeout) => _oppData = oppData;

    protected override unsafe void SendRequest() =>
        SendRequestNative(EventType, _oppData.ToUnmanaged());
}
