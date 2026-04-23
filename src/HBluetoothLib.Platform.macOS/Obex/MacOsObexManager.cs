using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Obex.Global;
using HBluetoothLib.Platform.macOS.Sockets;
using IOBluetooth;

namespace HBluetoothLib.Platform.macOS.Obex;

public class MacOsObexManager(MainMethods methods) : IObexManager
{
    public EventMonitor Monitor => methods.EventMonitor;
    public string RootCacheDirectory =>
        Environment.GetFolderPath(Environment.SpecialFolder.InternetCache);

    public (ISocket, HbError) CreateSocket(SocketOptions options)
    {
        if (
            HostController.DefaultController == null
            || HostController.DefaultController.PowerState != HciPowerState.On
        )
            return (null, AdapterErrors.NotPoweredOn);

        return (new MacOsSocket(options), HbSuccess.Ok);
    }

    public (ISocketListener, HbError) CreateSocketListener(SocketListenerOptions options)
    {
        if (
            HostController.DefaultController == null
            || HostController.DefaultController.PowerState != HciPowerState.On
        )
            return (null, AdapterErrors.NotPoweredOn);

        return (new MacOsSocketListener(options), HbSuccess.Ok);
    }
}
