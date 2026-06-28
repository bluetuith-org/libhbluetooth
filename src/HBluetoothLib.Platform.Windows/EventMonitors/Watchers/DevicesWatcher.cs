using System.Timers;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using Windows.Devices.Enumeration;
using Timer = System.Timers.Timer;

namespace HBluetoothLib.Platform.Windows.EventMonitors.Watchers;

internal delegate void DevicesWatcherDelegate(
    EventMonitor eventMonitor,
    EventAction eventAction,
    DeviceInformation deviceInformation
);

internal delegate bool DevicesFilterDelegate(DeviceInformation deviceInformation);

internal sealed partial class DevicesWatcher : IDisposable
{
    private readonly EventMonitor _eventMonitor;
    private readonly DeviceWatcher _watcher;

    private readonly ManualResetEvent _mre = new(true);
    private readonly Timer _stopTimer;

    private readonly DevicesWatcherDelegate _subscriber;
    private readonly DevicesFilterDelegate _filter;
    private readonly Dictionary<string, DeviceInformation> _devices = [];

    private readonly QueuedLock _eventLock = new();

    private readonly bool _skipInitialEnumeration;
    private bool _initialEnumerationComplete;

    private bool ShouldPublishEvent =>
        (!_skipInitialEnumeration || _skipInitialEnumeration && _initialEnumerationComplete);

    internal DevicesWatcher(
        EventMonitor eventMonitor,
        string aqs,
        DevicesWatcherDelegate subscriber,
        bool skipInitialEnumeration = false
    )
    {
        _eventMonitor = eventMonitor;
        _subscriber = subscriber;
        _skipInitialEnumeration = skipInitialEnumeration;

        _stopTimer = new Timer(TimeSpan.FromSeconds(10));
        _stopTimer.Elapsed += StopTimer_Elapsed;
        _stopTimer.AutoReset = false;

        _watcher = DeviceInformation.CreateWatcher(
            aqs,
            new List<string>()
            {
                "System.ItemNameDisplay",
                "System.Devices.Aep.AepId",
                "System.Devices.Aep.IsConnected",
                "System.Devices.Aep.IsPaired",
                "System.Devices.Aep.SignalStrength",
                "System.Devices.Aep.Bluetooth.Cod.Major",
                "System.Devices.Aep.Bluetooth.Cod.Minor",
                "System.Devices.Aep.Bluetooth.Cod.Services.Audio",
                "System.Devices.Aep.Bluetooth.Cod.Services.Capturing",
                "System.Devices.Aep.Bluetooth.Cod.Services.Information",
                "System.Devices.Aep.Bluetooth.Cod.Services.LimitedDiscovery",
                "System.Devices.Aep.Bluetooth.Cod.Services.Networking",
                "System.Devices.Aep.Bluetooth.Cod.Services.ObjectXfer",
                "System.Devices.Aep.Bluetooth.Cod.Services.Positioning",
                "System.Devices.Aep.Bluetooth.Cod.Services.Rendering",
                "System.Devices.Aep.Bluetooth.Cod.Services.Telephony",
            },
            DeviceInformationKind.AssociationEndpointContainer
        );
    }

    internal DevicesWatcher(
        EventMonitor eventMonitor,
        string aqs,
        DevicesWatcherDelegate subscriber,
        DevicesFilterDelegate filter
    )
        : this(eventMonitor, aqs, subscriber)
    {
        _filter = filter;
    }

    internal bool Start()
    {
        if (!_mre.WaitOne(TimeSpan.FromSeconds(1)))
        {
            return false;
        }

        _stopTimer.Stop();

        if (_watcher.Status == DeviceWatcherStatus.Created)
        {
            _watcher.Added += Watcher_Added;
            _watcher.Updated += Watcher_Updated;
            _watcher.Removed += Watcher_Removed;
            _watcher.Stopped += Watcher_Stopped;

            if (_skipInitialEnumeration)
            {
                _watcher.EnumerationCompleted += Watcher_EnumerationCompleted;
            }

            goto StartWatcher;
        }

        if (_watcher.Status is not DeviceWatcherStatus.Stopped and not DeviceWatcherStatus.Aborted)
        {
            return true;
        }

        StartWatcher:
        _watcher.Start();

        return true;
    }

    internal void Stop()
    {
        _stopTimer.Stop();
        _stopTimer.Start();
    }

    internal CacheHolder CurrentDevicesCache() => new(_devices, _filter, _eventLock);

    private void Watcher_Added(DeviceWatcher sender, DeviceInformation args)
    {
        using var _ = _eventLock.Acquire();

        _devices[args.Id] = args;

        if (!ShouldPublishEvent)
            return;

        if (MustFilter(args))
            return;

        PushEvents(EventAction.Added, args);
    }

    private void Watcher_Updated(DeviceWatcher sender, DeviceInformationUpdate args)
    {
        using var _ = _eventLock.Acquire();

        if (!_devices.TryGetValue(args.Id, out var currentInfo))
        {
            return;
        }

        currentInfo.Update(args);

        if (!ShouldPublishEvent)
            return;

        if (MustFilter(currentInfo))
            return;

        PushEvents(EventAction.Updated, currentInfo);
    }

    private void Watcher_Removed(DeviceWatcher sender, DeviceInformationUpdate args)
    {
        using var _ = _eventLock.Acquire();

        if (!_devices.Remove(args.Id, out var currentInfo))
        {
            return;
        }

        if (!ShouldPublishEvent)
            return;

        if (MustFilter(currentInfo))
            return;

        PushEvents(EventAction.Removed, currentInfo);
    }

    private void Watcher_EnumerationCompleted(DeviceWatcher sender, object args)
    {
        using var _ = _eventLock.Acquire();

        _initialEnumerationComplete = true;
        sender.EnumerationCompleted -= Watcher_EnumerationCompleted;
    }

    private void Watcher_Stopped(DeviceWatcher sender, object args)
    {
        using var _holder = _eventLock.Acquire();

        _devices.Clear();
        _ = _mre.Set();
    }

    private void StopTimer_Elapsed(object sender, ElapsedEventArgs e)
    {
        if (
            _watcher.Status
            is not DeviceWatcherStatus.Started
                and not DeviceWatcherStatus.EnumerationCompleted
        )
        {
            return;
        }

        _ = _mre.Reset();

        _watcher.Stop();
    }

    private void PushEvents(EventAction eventAction, DeviceInformation deviceInformation)
    {
        if (deviceInformation == default)
        {
            return;
        }

        _subscriber(_eventMonitor, eventAction, deviceInformation);
    }

    private bool MustFilter(DeviceInformation deviceInformation)
    {
        if (_filter == null)
        {
            return false;
        }

        return _filter(deviceInformation);
    }

    public void Dispose()
    {
        try
        {
            _stopTimer.Elapsed -= StopTimer_Elapsed;
            _stopTimer.Stop();

            _watcher.Added -= Watcher_Added;
            _watcher.Updated -= Watcher_Updated;
            _watcher.Removed -= Watcher_Removed;
            _watcher.EnumerationCompleted -= Watcher_EnumerationCompleted;
            _watcher.Stopped -= Watcher_Stopped;

            _watcher.Stop();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
        finally
        {
            _stopTimer.Dispose();
        }
    }

    internal readonly ref struct CacheHolder(
        Dictionary<string, DeviceInformation> devices,
        DevicesFilterDelegate filterDelegate,
        QueuedLock queuedLock
    ) : IDisposable
    {
        private readonly QueuedLock.Holder _holder = queuedLock.Acquire();
        private readonly DevicesFilterDelegate _filter = filterDelegate;

        internal IEnumerable<DeviceInformation> GetCurrentDevices()
        {
            return GetInfo(_filter, devices);

            static IEnumerable<DeviceInformation> GetInfo(
                DevicesFilterDelegate filter,
                Dictionary<string, DeviceInformation> devices
            )
            {
                foreach ((var _, var info) in devices)
                {
                    if (filter != null && filter(info))
                        continue;

                    yield return info;
                }
            }
        }

        public void Dispose() => _holder.Dispose();
    }
}
