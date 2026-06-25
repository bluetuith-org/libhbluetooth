using System.Timers;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using IOBluetooth;
using Proto.Promises;
using Lock = DotNext.Threading.Lock;
using Timer = System.Timers.Timer;

namespace HBluetoothLib.Platform.macOS.Adapters;

public sealed class Discovery : EventMonitorObserver
{
    private AtomicValue<int> _scanCount;
    public AtomicValue<bool> Started;

    private DeviceInquiry _inquiryMonitor;
    private DiscoveryDelegate _delegate;

    private readonly Dictionary<DeviceId, DeviceInformation> _currentDevices;

    private readonly Lock _discoveryLock = Lock.Monitor();
    private readonly QueuedLock _eventLock = new();

    private readonly Timer _removedDevicesCheckTimer;
    private readonly Timer _stopDiscoveryTimer;

    public Discovery(EventMonitor monitor)
        : base(monitor)
    {
        monitor.AddObserver(this);

        _currentDevices = new Dictionary<DeviceId, DeviceInformation>();

        _removedDevicesCheckTimer = new Timer(TimeSpan.FromSeconds(15));
        _removedDevicesCheckTimer.Elapsed += RemovedDevicesCheckTimerOnElapsed;
        _removedDevicesCheckTimer.AutoReset = true;

        _stopDiscoveryTimer = new Timer(TimeSpan.FromSeconds(60));
        _stopDiscoveryTimer.Elapsed += StopDiscoveryTimerOnElapsed;
        _stopDiscoveryTimer.AutoReset = false;

        _removedDevicesCheckTimer.Stop();
        _stopDiscoveryTimer.Stop();
    }

    public HbError StartDiscovery(TimeSpan timeout)
    {
        using var _ = _discoveryLock.Acquire();

        if (Started.Value)
            return AdapterErrors.DeviceDiscoveryStarted;

        try
        {
            if (HostController.DefaultController.PowerState == HciPowerState.Off)
                return AdapterErrors.NotPoweredOn;

            _inquiryMonitor ??= new DeviceInquiry();
            _delegate ??= new DiscoveryDelegate(this);

            _inquiryMonitor.Delegate = _delegate;

            var ret = _inquiryMonitor.Start();
            if (ret != 0)
            {
                return AdapterErrors.DeviceDiscovery.WithAdditionalInformation(
                    $"IOBluetooth Inquiry start returned {ret}"
                );
            }

            _removedDevicesCheckTimer.Start();
            _stopDiscoveryTimer.Stop();

            PublishAdapterEvent(true);
            PublishDiscoveryEventAllDevices(EventAction.Added);

            if (timeout.TotalMilliseconds > 0)
            {
                AsyncTaskHelper.RunAndForget(
                    (instance: this, timeout: timeout),
                    static async v =>
                    {
                        await Promise.Delay(v.timeout);
                        v.instance.StopDiscovery();
                    }
                );
            }

            Started.Value = true;

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return AdapterErrors.DeviceDiscovery.WithException(ex);
        }
    }

    public HbError StopDiscovery()
    {
        using var _ = _discoveryLock.Acquire();

        if (!Started.Value)
            return AdapterErrors.DeviceDiscoveryStopped;

        try
        {
            PublishAdapterEvent(false);
            PublishDiscoveryEventAllDevices(EventAction.Removed);

            Started.Value = false;
            _scanCount.Value = 0;

            _inquiryMonitor?.Stop();
            _inquiryMonitor?.ClearFoundDevices();
            _currentDevices.Clear();

            _removedDevicesCheckTimer.Stop();
            _stopDiscoveryTimer.Start();

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return AdapterErrors.DeviceDiscovery.WithException(ex);
        }
    }

    public override void AdapterEventHandler(
        EventAction action,
        ref readonly AdapterData adapterEvent
    )
    {
        if (Started.Value && adapterEvent.IsPowered == false)
        {
            StopDiscovery();
        }
    }

    public override void DeviceEventHandler(EventAction action, ref readonly DeviceData deviceEvent)
    {
        if (Started.Value && deviceEvent.IsPaired == true || action == EventAction.Removed)
        {
            RemoveDeviceFromCache(deviceEvent.DeviceId);
        }
    }

    public override void Stop()
    {
        StopDiscovery();
    }

    private void RemovedDevicesCheckTimerOnElapsed(object sender, ElapsedEventArgs e)
    {
        HandleRemovedTimerElapsed();
    }

    private void StopDiscoveryTimerOnElapsed(object sender, ElapsedEventArgs e)
    {
        StopDiscovery();
    }

    private void HandleDeviceDiscovered(BluetoothDevice device)
    {
        using var _ = _eventLock.Acquire();

        var address = device.GetDeviceId(GlobalEventMonitor.AdapterAddress);
        var adapterAddress = GlobalEventMonitor.AdapterAddress;

        if (_currentDevices.TryGetValue(address, out var deviceInfo))
        {
            deviceInfo.Cached = device.ToDeviceData(ref adapterAddress, false);
            deviceInfo.DiscoveredCount = _scanCount.Value + 1;

            PublishDiscoveryEvent(deviceInfo, EventAction.Updated);

            return;
        }

        var discoveredDeviceEvent = device.ToDeviceData(ref adapterAddress, false);

        deviceInfo = new DeviceInformation(discoveredDeviceEvent)
        {
            DiscoveredCount = _scanCount.Value + 1,
        };

        _currentDevices.TryAdd(address, deviceInfo);

        PublishDiscoveryEvent(deviceInfo, EventAction.Added);
    }

    private void HandleRemovedTimerElapsed()
    {
        using var _ = _eventLock.Acquire();

        _inquiryMonitor.ClearFoundDevices();

        _scanCount.Value++;

        var recentCount = -1;
        var devices = _currentDevices.OrderByDescending(pair => pair.Value.DiscoveredCount);

        foreach (var (_, deviceInformation) in devices)
        {
            var discoveredCount = deviceInformation.DiscoveredCount;
            if (recentCount < 0)
                recentCount = discoveredCount;

            if (discoveredCount >= _scanCount.Value && discoveredCount >= recentCount - 1)
            {
                continue;
            }

            _currentDevices.Remove(deviceInformation.Id, out var removedDevice);

            if (removedDevice != null)
                PublishDiscoveryEvent(removedDevice, EventAction.Removed);
        }
    }

    private void RemoveDeviceFromCache(DeviceId deviceId)
    {
        using var _ = _eventLock.Acquire();

        _currentDevices.Remove(deviceId);
    }

    private void PublishAdapterEvent(bool isDiscovering)
    {
        var adapterData = new AdapterData
        {
            Address = GlobalEventMonitor.AdapterAddress,
            IsDiscovering = isDiscovering,
        };

        GlobalEventMonitor.PublishAdapterEvent(EventAction.Updated, in adapterData);
    }

    private void PublishDiscoveryEvent(DeviceInformation deviceInformation, EventAction action)
    {
        var data = deviceInformation.Cached;
        GlobalEventMonitor.PublishDeviceEvent(action, in data);
    }

    private void PublishDiscoveryEventAllDevices(EventAction action)
    {
        foreach (var deviceInfo in _currentDevices.Values)
        {
            PublishDiscoveryEvent(deviceInfo, action);
        }
    }

    public override void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    private record DeviceInformation(DeviceData DeviceData)
    {
        public DeviceData Cached = DeviceData;
        public int DiscoveredCount;
        public DeviceId Id => DeviceData.DeviceId;
    }

    private class DiscoveryDelegate(Discovery discovery) : DeviceInquiryDelegate
    {
        public override void DeviceFound(DeviceInquiry sender, BluetoothDevice device)
        {
            if (device.IsPaired)
                return;

            discovery.HandleDeviceDiscovered(device);
        }
    }
}
