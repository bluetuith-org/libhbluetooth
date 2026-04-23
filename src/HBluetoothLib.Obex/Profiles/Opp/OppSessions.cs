using HBluetoothLib.Obex.Global;
using HBluetoothLib.Obex.Global.Session;

namespace HBluetoothLib.Obex.Profiles.Opp;

public sealed class OppSessions(IObexManager stack)
    : ObexSessions<
        OppClientSession,
        OppClientSessionProperties,
        OppServerSession,
        OppSubServerSession,
        OppServerSessionProperties
    >(stack);
