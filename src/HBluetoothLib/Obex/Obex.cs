using HBluetoothLib.Obex.Global;

namespace HBluetoothLib.Obex;

public class Obex
{
    internal static readonly ObexProfileManager ProfileManager = new(
        CurrentPlatform.Methods.ObexManager
    );
}
