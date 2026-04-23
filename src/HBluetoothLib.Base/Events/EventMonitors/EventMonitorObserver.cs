using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Base.Events.EventMonitors;

public abstract class EventMonitorObserver(EventMonitor eventMonitorInstance) : IDisposable
{
    private static int _idCounter;

    protected EventMonitor GlobalEventMonitor => eventMonitorInstance;

    protected static int NextId() => Interlocked.Increment(ref _idCounter);

    public virtual void Initialize() { }

    public virtual void Stop() { }

    public virtual void AdapterEventHandler(
        EventAction action,
        ref readonly AdapterData adapterEvent
    ) { }

    public virtual void DeviceEventHandler(
        EventAction action,
        ref readonly DeviceData deviceEvent
    ) { }

    public abstract void Dispose();
}
