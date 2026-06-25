using System.Timers;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.Adapters;
using HBluetoothLib.Platform.Windows.Devices;
using HBluetoothLib.Platform.Windows.EventMonitors.Watchers;
using HBluetoothLib.Platform.Windows.PnP;
using HBluetoothLib.Platform.Windows.WinRT;
using Microsoft.Win32;
using Nefarius.Utilities.Bluetooth;
using Nefarius.Utilities.DeviceManagement.PnP;
using Proto.Promises;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
using Windows.Win32;
using WmiLight;
using Timer = System.Timers.Timer;

namespace HBluetoothLib.Platform.Windows.EventMonitors;

internal sealed partial class WindowsEventMonitor : EventMonitor
{
    private readonly StateMonitor _stateMonitor;

    internal WindowsEventMonitor() => _stateMonitor = new StateMonitor(this);

    protected override bool StartInternal(out HbError error)
    {
        error = HbSuccess.Ok;

        AsyncTaskHelper.RunAndForget(_stateMonitor, static (s) => s.Initialize());

        return true;
    }

    protected override bool StopInternal(out HbError error)
    {
        error = HbSuccess.Ok;

        try
        {
            _stateMonitor.Dispose();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }

        return true;
    }

    internal void PushDiscoverableEvent() => _stateMonitor?.PushDiscoverableEvent();

    private sealed partial class StateMonitor(WindowsEventMonitor globalEventMonitor) : IDisposable
    {
        private BluetoothAdapter _adapter;
        private Radio _radio;

        private Timer _timer;

        private DevicesWatcher _monitor;
        private RegistryWatcher _batteryStatusWatcher;
        private DeviceNotificationListener _listener;

        private AtomicValue<EventAction> _currentEventAction;
        private AtomicValue<bool> _isPowered;
        private AtomicValue<bool> _isDiscoverable;

        private readonly QueuedLock _queuedLock = new();
        private readonly QueuedLock _eventLock = new();
        private readonly Lock _lock = new();

        internal void Initialize()
        {
            _timer = new Timer(TimeSpan.FromSeconds(1)) { AutoReset = true };
            _timer.Elapsed += OnAdapterDiscoverableStateChanged;

            _listener = new DeviceNotificationListener();

            _listener.RegisterDeviceArrived(
                OnAdapterAttached,
                PnPInformation.BluetoothRadiosInterfaceGuid
            );
            _listener.RegisterDeviceRemoved(
                OnAdapterDetached,
                PnPInformation.BluetoothRadiosInterfaceGuid
            );

            _listener.StartListen(PnPInformation.BluetoothRadiosInterfaceGuid);
            StartAdapterMonitor();

            using var key = Registry.LocalMachine.OpenSubKey(
                PnPInformation.HfEnumeratorRegistryKey
            );
            if (key != null)
            {
                _batteryStatusWatcher = new RegistryWatcher(
                    "HKEY_LOCAL_MACHINE",
                    PnPInformation.HfEnumeratorRegistryKey,
                    OnDeviceBatteryStatusChanged
                );
                _ = _batteryStatusWatcher.Start();
            }
        }

        internal void PushDiscoverableEvent() => OnAdapterDiscoverableStateChanged(null, null);

        private void StartAdapterMonitor()
        {
            using var holder = _queuedLock.Acquire();

            Retry:
            try
            {
                if (_radio != null)
                {
                    return;
                }

                if (!HostRadio.IsAvailable)
                {
                    Promise.Delay(TimeSpan.FromSeconds(1)).Wait();
                    goto Retry;
                }

                var adapter = BluetoothAdapter.GetDefaultAsync().RunSync();
                var radio = adapter.GetRadioAsync().RunSync();

                _adapter = adapter;
                _radio = radio;

                _radio.StateChanged += OnAdapterPowerStateChanged;

                _ = BluetoothAddress.FromValue(adapter.BluetoothAddress, out var addr);
                globalEventMonitor.AdapterAddress = addr;

                _isPowered.Value = HostRadio.IsOperable;
                _isDiscoverable.Value = PInvoke.BluetoothIsDiscoverable(null) > 0;

                _timer.Start();

                StartDeviceMonitor();
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);

                _radio?.StateChanged -= OnAdapterPowerStateChanged;

                _adapter = null;
                _radio = null;

                Promise.Delay(TimeSpan.FromSeconds(1)).Wait();
                goto Retry;
            }
        }

        private void StopAdapterMonitor()
        {
            using var _ = _queuedLock.Acquire();

            try
            {
                if (_radio == null)
                {
                    return;
                }

                _radio.StateChanged -= OnAdapterPowerStateChanged;
                _radio = null;
                _adapter = null;

                globalEventMonitor.AdapterAddress = default;

                _isPowered.Value = false;
                _isDiscoverable.Value = false;

                _timer.Stop();
                StopDeviceMonitor();
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
            }
        }

        private void StartDeviceMonitor()
        {
            lock (_lock)
            {
                try
                {
                    if (_monitor != null)
                    {
                        return;
                    }

                    _monitor = new DevicesWatcher(
                        globalEventMonitor,
                        BluetoothDevice.GetDeviceSelectorFromPairingState(true),
                        OnDeviceEvent,
                        true
                    );

                    _ = _monitor.Start();
                }
                catch (Exception ex)
                {
                    ExceptionLogger.Log(ex);

                    _monitor?.Dispose();
                    _monitor = null;
                }
            }
        }

        private void StopDeviceMonitor()
        {
            lock (_lock)
            {
                try
                {
                    if (_monitor == null)
                    {
                        return;
                    }

                    _monitor.Dispose();
                    _monitor = null;
                }
                catch (Exception ex)
                {
                    ExceptionLogger.Log(ex);
                }
            }
        }

        private void PublishAdapterEvent(EventAction action, ref readonly AdapterData adapterData)
        {
            using var _ = _eventLock.Acquire();

            globalEventMonitor.PublishAdapterEvent(action, in adapterData);
        }

        private void OnAdapterAttached(DeviceEventArgs e)
        {
            StartAdapterMonitor();

            _currentEventAction.Value = EventAction.Added;

            if (AdapterData.FromPnPDevice(out var data, out _, false, false, true))
            {
                PublishAdapterEvent(_currentEventAction.Value, ref data);
            }
        }

        private void OnAdapterDetached(DeviceEventArgs _)
        {
            StopAdapterMonitor();

            _currentEventAction.Value = EventAction.Removed;

            var data = new AdapterData() { Address = globalEventMonitor.AdapterAddress };
            PublishAdapterEvent(_currentEventAction.Value, ref data);
        }

        private void OnAdapterPowerStateChanged(Radio sender, object args)
        {
            try
            {
                switch (sender.State)
                {
                    case RadioState.On:
                        _currentEventAction.Value =
                            _currentEventAction.Value == EventAction.Removed
                                ? EventAction.Added
                                : EventAction.Updated;

                        _isPowered.Value = true;

                        StartDeviceMonitor();
                        break;

                    case RadioState.Off:
                        _currentEventAction.Value = EventAction.Updated;

                        _isPowered.Value = false;
                        _isDiscoverable.Value = false;

                        StopDeviceMonitor();
                        break;
                }

                var data = new AdapterData()
                {
                    Address = globalEventMonitor.AdapterAddress,
                    IsPowered = _isPowered.Value,
                };

                PublishAdapterEvent(_currentEventAction.Value, ref data);
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
            }
        }

        private void OnAdapterDiscoverableStateChanged(object sender, ElapsedEventArgs e)
        {
            if (!_isPowered.Value)
            {
                return;
            }

            var discoverable = PInvoke.BluetoothIsDiscoverable(null) > 0;
            if (_isDiscoverable.Value == discoverable)
            {
                return;
            }

            _isDiscoverable.Value = discoverable;

            var data = new AdapterData()
            {
                Address = globalEventMonitor.AdapterAddress,
                IsDiscoverable = discoverable,
            };

            PublishAdapterEvent(EventAction.Updated, ref data);
        }

        private static void OnDeviceEvent(
            EventMonitor eventMonitor,
            EventAction eventAction,
            DeviceInformation deviceInformation
        )
        {
            var appendServices =
                eventAction == EventAction.Added && deviceInformation.Pairing.IsPaired;

            if (
                DeviceData.FromDeviceInformation(
                    deviceInformation,
                    appendServices,
                    out var deviceData,
                    out _
                )
            )
            {
                eventMonitor.PublishDeviceEvent(eventAction, in deviceData);
            }
        }

        private void OnDeviceBatteryStatusChanged(object s, WmiEventArrivedEventArgs e)
        {
            try
            {
                var registryEvent = e.NewEvent.GetPropertyValue("RootPath");
                if (registryEvent is string)
                {
                    var instances = 0;
                    while (
                        Devcon.FindByInterfaceGuid(
                            PnPInformation.HfEnumeratorInterfaceGuid,
                            out var pnpDevice,
                            instances++,
                            HostRadio.IsOperable
                        )
                    )
                    {
                        if (
                            Convert.ToInt32(
                                pnpDevice.GetPropertyValue(PnPInformation.Device.BatteryPercentage)
                            )
                            is var batteryPercentage
                                and > 0
                        )
                        {
                            var aepId = pnpDevice.GetPropertyValue(PnPInformation.Device.AepId);

                            if (!DeviceStatic.ParseAepId(aepId, out var deviceId))
                            {
                                return;
                            }

                            var deviceEvent = new DeviceData()
                            {
                                DeviceId = deviceId,
                                BatteryPercentage = (uint)batteryPercentage,
                            };

                            globalEventMonitor.PublishDeviceEvent(
                                EventAction.Updated,
                                ref deviceEvent
                            );
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
            }
        }

        public void Dispose()
        {
            try
            {
                _batteryStatusWatcher?.Dispose();

                _monitor?.Dispose();

                if (_radio != null)
                {
                    _radio.StateChanged -= OnAdapterPowerStateChanged;
                }

                _timer.Dispose();

                _listener?.StopListen();
                _listener?.UnregisterDeviceArrived(OnAdapterAttached);
                _listener?.UnregisterDeviceRemoved(OnAdapterDetached);
                _listener?.Dispose();
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
            }
        }
    }
}
