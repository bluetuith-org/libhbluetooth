using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Obex.Global;
using HBluetoothLib.Platform.Windows.WinRT.Sockets;
using Nefarius.Utilities.Bluetooth;

namespace HBluetoothLib.Platform.Windows.Obex;

internal class WindowsObexManager(MainMethods main) : IObexManager
{
    public EventMonitor Monitor => main.EventMonitor;

    public string RootCacheDirectory =>
        Environment.GetFolderPath(Environment.SpecialFolder.InternetCache);

    public (ISocket, HbError) CreateSocket(SocketOptions options)
    {
        if (!HostRadio.IsOperable)
        {
            return (null, AdapterErrors.NotPoweredOn);
        }

        return (new WindowsSocket(options), HbSuccess.Ok);
    }

    public (ISocketListener, HbError) CreateSocketListener(SocketListenerOptions options)
    {
        if (!HostRadio.IsOperable)
        {
            return (null, AdapterErrors.NotPoweredOn);
        }

        return (new WindowsSocketListener(options), HbSuccess.Ok);
    }
}
