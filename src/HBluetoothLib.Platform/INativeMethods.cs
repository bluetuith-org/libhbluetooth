using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Obex.Global;

namespace HBluetoothLib.Platform;

public interface INativeMethods
{
    EventMonitor EventMonitor { get; }
    IAdapterMethods AdapterMethods { get; }
    IDeviceMethods DeviceMethods { get; }

    IObexManager ObexManager { get; }

    HbError Initialize();

    unsafe (int, HbError) RunMain(delegate* unmanaged[Cdecl]<int> mainFunc);

    HbError Release();

    FeatureFlags GetFeatureFlags();

    int RegisterEventCallbacks(ref UnmanagedCallbackTable callbackTable) =>
        EventMonitor.RegisterCallbacks(ref callbackTable);

    void UnregisterEventCallbacks(int id) => EventMonitor.UnregisterCallbacks(id);
}
