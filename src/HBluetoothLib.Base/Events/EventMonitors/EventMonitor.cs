using DotNext.Threading;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Base.Events.EventMonitors;

public abstract class EventMonitor
{
    private bool _isRunning;

    private readonly NativeObserver _unmanagedMonitor;

    protected readonly List<EventMonitorObserver> Observers = [];

    public INativeEventHandler NativeEventHandler => _unmanagedMonitor;

    private Atomic<BluetoothAddress> _address;
    public BluetoothAddress AdapterAddress
    {
        get
        {
            _address.Read(out var address);
            return address;
        }
        protected set => _address.Write(value);
    }

    protected EventMonitor()
    {
        _unmanagedMonitor = new NativeObserver(this);

        AddObserver(_unmanagedMonitor);
    }

    public void AddObserver(EventMonitorObserver observer) => Observers.Add(observer);

    protected abstract bool StartInternal(out HbError error);
    protected abstract bool StopInternal(out HbError error);

    public HbError Start()
    {
        if (_isRunning)
        {
            return HbSuccess.Ok;
        }

        try
        {
            if (!StartInternal(out var error))
            {
                return error;
            }

            _isRunning = true;

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return LibraryErrors.MonitorNotStarted.WithException(ex);
        }
    }

    public HbError Stop()
    {
        if (!_isRunning)
        {
            return HbSuccess.Ok;
        }

        try
        {
            _isRunning = false;

            return !StopInternal(out var error) ? error : HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return LibraryErrors.MonitorNotStopped.WithException(ex);
        }
    }

    public int RegisterCallbacks(ref UnmanagedCallbackTable callbackTable) =>
        _unmanagedMonitor.Register(ref callbackTable);

    public void UnregisterCallbacks(int id) => _unmanagedMonitor.Unregister(id);

    public void PublishAdapterEvent(EventAction action, ref readonly AdapterData adapterEvent)
    {
        foreach (var monitor in Observers)
        {
            monitor.AdapterEventHandler(action, in adapterEvent);
        }
    }

    public void PublishDeviceEvent(EventAction action, ref readonly DeviceData deviceEvent)
    {
        foreach (var monitor in Observers)
        {
            monitor.DeviceEventHandler(action, in deviceEvent);
        }
    }
}
