using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Obex.Global;
using HBluetoothLib.Platform.Windows.Adapters;
using HBluetoothLib.Platform.Windows.Devices;
using HBluetoothLib.Platform.Windows.EventMonitors;
using HBluetoothLib.Platform.Windows.Obex;

namespace HBluetoothLib.Platform.Windows;

public sealed class MainMethods : INativeMethods
{
    internal readonly WindowsEventMonitor MonitorInstance = new();

    public EventMonitor EventMonitor => MonitorInstance;

    public IAdapterMethods AdapterMethods { get; }

    public IDeviceMethods DeviceMethods { get; }

    public IObexManager ObexManager { get; }

    public MainMethods()
    {
        AdapterMethods = new AdapterMethods(this);
        DeviceMethods = new DeviceMethods(this);
        ObexManager = new WindowsObexManager(this);
    }

    public HbError Initialize() => MonitorInstance.Start();

    public HbError Release() => MonitorInstance.Stop();

    public unsafe (int, HbError) RunMain(delegate* unmanaged[Cdecl]<int> mainFunc)
    {
        if (mainFunc == null)
        {
            return (0, UserErrors.NoMainFunc);
        }

        try
        {
            var err = MonitorInstance.Start();
            if (err != HbSuccess.Ok)
            {
                return (0, err);
            }

            var ret = mainFunc();

            return (ret, MonitorInstance.Stop());
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);

            return (0, LibraryErrors.UnknownError.WithException(ex));
        }
    }

    public FeatureFlags GetFeatureFlags() =>
        FeatureFlags.FeatureConnection
        | FeatureFlags.FeaturePairing
        | FeatureFlags.FeatureSendFile
        | FeatureFlags.FeatureReceiveFile;
}
