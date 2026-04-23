using HBluetoothLib.Obex.Profiles.Opp;

namespace HBluetoothLib.Obex.Global;

public class ObexProfileManager(IObexManager stack)
{
    public OppSessionManager OppManager { get; } = new(stack);
}
