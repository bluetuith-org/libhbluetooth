using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Logging;
using IOBluetooth;
using IOBluetooth.Shim;
using EventAction = HBluetoothLib.Base.Events.EventAction;

namespace HBluetoothLib.Platform.macOS.EventMonitors;

internal sealed class GlobalEventMonitor : EventMonitor
{
    protected override bool StartInternal(out HbError error)
    {
        error = HbSuccess.Ok;

        var res = BluetoothEvents.TryInitWithDelegate(new MonitorDelegate(this));
        if (res.Error != null)
        {
            error = LibraryErrors.MonitorNotStarted;
            return false;
        }

        if (!UpdateHostControllerAddress())
        {
            error = AdapterErrors.NotFound;
            return false;
        }

        foreach (var monitor in Observers)
        {
            monitor.Initialize();
        }

        return true;
    }

    protected override bool StopInternal(out HbError error)
    {
        error = HbSuccess.Ok;

        foreach (var monitor in Observers)
        {
            monitor.Stop();
            monitor.Dispose();
        }

        return true;
    }

    private bool UpdateHostControllerAddress()
    {
        var valid = HostController.GetAddress(out var address);
        if (valid)
            AdapterAddress = address.ToManaged();

        return valid;
    }

    private class MonitorDelegate(GlobalEventMonitor eventMonitor) : BluetoothEventDelegate
    {
        public override void HandleAdapterEvent(AdapterEventData data)
        {
            try
            {
                var adapterAddress = eventMonitor.AdapterAddress;

                var adapterData = data.ToAdapterData(ref adapterAddress);

                eventMonitor.PublishAdapterEvent(EventAction.Updated, in adapterData);
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
            }
        }

        public override void HandleDeviceEvent(
            BluetoothDevice device,
            IOBluetooth.Shim.EventAction action,
            DeviceEventData data
        )
        {
            if (device == null)
                return;

            try
            {
                var addr = eventMonitor.AdapterAddress;

                var deviceData = device.ToDeviceData(
                    ref addr,
                    (EventAction)action == EventAction.Added,
                    data
                );

                eventMonitor.PublishDeviceEvent((EventAction)action, in deviceData);
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
            }
        }
    }
}
