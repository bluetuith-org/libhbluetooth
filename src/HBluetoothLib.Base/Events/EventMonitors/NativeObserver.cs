using System.Collections.Concurrent;
using DotNext.Collections.Generic;
using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Base.Events.EventMonitors;

public interface INativeEventHandler
{
    ScopedNativePublisher<TUnmanaged> GetScopedPublisher<TUnmanaged>(ref TUnmanaged data)
        where TUnmanaged : unmanaged, IUnmanagedHandle;
}

public readonly ref struct ScopedNativePublisher<TUnmanaged> : IDisposable
    where TUnmanaged : unmanaged, IUnmanagedHandle
{
    private readonly ref TUnmanaged _data;
    private readonly NativeObserver _nativeObserver;
    private readonly RwSpinLock.Holder _holder;

    internal ScopedNativePublisher(NativeObserver obs, ref TUnmanaged data)
    {
        _nativeObserver = obs;

        _data = ref data;
        _holder = obs.Lock.AcquireReaderLock();
    }

    public unsafe delegate void ScopedDelegate<in TArg>(
        TArg arg,
        ref TUnmanaged data,
        ref UnmanagedCallbackTable table
    );

    public unsafe void Execute<TArg>(TArg arg, ScopedDelegate<TArg> action)
    {
        foreach (var handle in _nativeObserver.Values())
        {
            action(arg, ref _data, ref handle.Callbacks());
        }
    }

    public void Dispose()
    {
        _data.Dispose();
        _holder.Dispose();
    }
}

internal sealed class NativeObserver : EventMonitorObserver, INativeEventHandler
{
    private readonly ConcurrentDictionary<int, Handle<UnmanagedCallbackTable>> _handles;
    internal readonly Func<IEnumerable<Handle<UnmanagedCallbackTable>>> Values;

    internal readonly RwSpinLock Lock = new();

    public NativeObserver(EventMonitor eventMonitor)
        : base(eventMonitor)
    {
        _handles = new ConcurrentDictionary<int, Handle<UnmanagedCallbackTable>>();
        Values = ((IDictionary<int, Handle<UnmanagedCallbackTable>>)_handles).ValuesGetter;
    }

    public int Register(ref UnmanagedCallbackTable callbackTable)
    {
        var id = NextId();
        AddOne(id, new Handle<UnmanagedCallbackTable>(ref callbackTable));

        return id;
    }

    public void Unregister(int id) => DisposeOne(id);

    public ScopedNativePublisher<TUnmanaged> GetScopedPublisher<TUnmanaged>(ref TUnmanaged data)
        where TUnmanaged : unmanaged, IUnmanagedHandle => new(this, ref data);

    public override unsafe void AdapterEventHandler(
        EventAction action,
        ref readonly AdapterData adapterEvent
    )
    {
        using var holder = Lock.AcquireReaderLock();

        try
        {
            using var scope = ScopedValue<AdapterData.Unmanaged>.Create(adapterEvent.ToUnmanaged());

            fixed (AdapterData.Unmanaged* ptr = &scope.ValueRef)
            {
                foreach (var handle in Values())
                {
                    ref var table = ref handle.Callbacks();
                    if (table.AdapterEventCb != null)
                    {
                        table.AdapterEventCb(action, ptr);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    public override unsafe void DeviceEventHandler(
        EventAction action,
        ref readonly DeviceData deviceEvent
    )
    {
        using var holder = Lock.AcquireReaderLock();

        try
        {
            using var scope = ScopedValue<DeviceData.Unmanaged>.Create(deviceEvent.ToUnmanaged());

            fixed (DeviceData.Unmanaged* ptr = &scope.ValueRef)
            {
                foreach (var handle in Values())
                {
                    ref var table = ref handle.Callbacks();
                    if (table.DeviceEventCb != null)
                    {
                        table.DeviceEventCb(action, ptr);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    public unsafe void PublishAuthEvent(AuthEventType eventType, void* data)
    {
        using var holder = Lock.AcquireReaderLock();

        try
        {
            foreach (var handle in Values())
            {
                ref var table = ref handle.Callbacks();
                if (table.AuthEventCb != null)
                {
                    table.AuthEventCb(eventType, data);
                }
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    public unsafe void PublishObexEvent(uint eventType, EventAction action, void* data)
    {
        using var holder = Lock.AcquireReaderLock();

        try
        {
            foreach (var handle in Values())
            {
                ref var table = ref handle.Callbacks();
                if (table.ObexEventCb != null)
                {
                    table.ObexEventCb(eventType, action, data);
                }
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    private void AddOne(int id, Handle<UnmanagedCallbackTable> handle)
    {
        using var holder = Lock.AcquireWriterLock();

        try
        {
            _ = _handles.TryAdd(id, handle);
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    private void DisposeOne(int id)
    {
        using var holder = Lock.AcquireWriterLock();

        try
        {
            _ = _handles.TryRemove(id, out var handle);
            handle?.Dispose();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    public override void Dispose()
    {
        using var holder = Lock.AcquireWriterLock();

        try
        {
            foreach (var handle in Values())
            {
                handle.Dispose();
            }

            _handles.Clear();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    internal class Handle<TCallbackTable>(ref TCallbackTable callbackTable) : IUnmanagedHandle
        where TCallbackTable : unmanaged, IUnmanagedCallbackTable
    {
        private TCallbackTable _callbackTable = callbackTable;

        public ref TCallbackTable Callbacks() => ref _callbackTable;

        public void Free() => _callbackTable.Free();

        public void Dispose() => Free();
    }
}
