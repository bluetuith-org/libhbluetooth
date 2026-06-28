using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.Devices;
using HBluetoothLib.Platform.Windows.EventMonitors;
using HBluetoothLib.Platform.Windows.EventMonitors.Watchers;
using HBluetoothLib.Platform.Windows.WinRT;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Lock = DotNext.Threading.Lock;

namespace HBluetoothLib.Platform.Windows.Adapters.Discovery;

internal sealed partial class DeviceDiscovery : EventMonitorObserver
{
    internal AtomicValue<bool> IsStarted;

    private readonly EventMonitor _eventMonitor;
    private DevicesWatcher _watcher;

    private readonly Lock _lock = Lock.Monitor();

    internal DeviceDiscovery(WindowsEventMonitor eventMonitor)
        : base(eventMonitor)
    {
        eventMonitor.AddObserver(this);

        _eventMonitor = eventMonitor;
    }

    internal HbError StartDiscovery()
    {
        if (IsStarted.Value)
        {
            return AdapterErrors.DeviceDiscoveryStarted;
        }

        using var _ = _lock.Acquire();

        try
        {
            var aqs = AqsBuilder.CreateForAnyBluetoothDevice();

            _watcher ??= new(_eventMonitor, aqs, OnDeviceEvent, DeviceEventFilter);

            if (!_watcher.Start())
            {
                return AdapterErrors.DeviceDiscovery.WithAdditionalInformation(
                    "The device discovery service is being reset"
                );
            }

            PublishAdapterEvent(true);
            PublishDiscoveryEventAllDevices(EventAction.Added);

            IsStarted.Value = true;

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            _watcher?.Dispose();
            _watcher = null;

            ExceptionLogger.Log(ex);
            return AdapterErrors.DeviceDiscovery.WithException(ex);
        }
    }

    internal HbError StopDiscovery()
    {
        if (!IsStarted.Value)
        {
            return AdapterErrors.DeviceDiscoveryStopped;
        }

        using var _ = _lock.Acquire();

        try
        {
            if (_watcher != null)
            {
                PublishDiscoveryEventAllDevices(EventAction.Removed);
                PublishAdapterEvent(false);

                _watcher.Stop();
            }

            _watcher.Dispose();
            _watcher = null;

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return AdapterErrors.DeviceDiscovery.WithException(ex);
        }
        finally
        {
            IsStarted.Value = false;
        }
    }

    private void PublishAdapterEvent(bool isDiscovering)
    {
        var data = new AdapterData()
        {
            Address = GlobalEventMonitor.AdapterAddress,
            IsDiscovering = isDiscovering,
        };
        GlobalEventMonitor.PublishAdapterEvent(EventAction.Updated, in data);
    }

    private void PublishDiscoveryEventAllDevices(EventAction action)
    {
        if (_watcher == null)
        {
            return;
        }

        using var cachedDevices = _watcher.CurrentDevicesCache();

        foreach (var device in cachedDevices.GetCurrentDevices())
        {
            if (
                DeviceData.FromDeviceInformation(
                    device,
                    action == EventAction.Added,
                    out var deviceData,
                    out _
                )
            )
            {
                GlobalEventMonitor.PublishDeviceEvent(action, in deviceData);
            }
        }
    }

    private static void OnDeviceEvent(
        EventMonitor eventMonitor,
        EventAction eventAction,
        DeviceInformation deviceInformation
    )
    {
        if (
            DeviceData.FromDeviceInformation(
                deviceInformation,
                eventAction == EventAction.Added,
                out var deviceData,
                out _
            )
        )
        {
            eventMonitor.PublishDeviceEvent(eventAction, in deviceData);
        }
    }

    private static bool DeviceEventFilter(DeviceInformation deviceInformation) =>
        deviceInformation.Pairing.IsPaired;

    public override void AdapterEventHandler(
        EventAction action,
        ref readonly AdapterData adapterEvent
    )
    {
        if (action == EventAction.Removed || adapterEvent.IsPowered == false)
        {
            _ = StopDiscovery();
        }
    }

    public override void Dispose()
    {
        _watcher.Dispose();
        GC.SuppressFinalize(this);
    }
}
