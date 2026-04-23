using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Base.Events;

public unsafe interface IUnmanagedCallbackTable : IUnmanagedHandle
{
    delegate* unmanaged[Cdecl]<
        EventAction,
        AdapterData.Unmanaged*,
        void> AdapterEventCb { get; set; }

    delegate* unmanaged[Cdecl]<EventAction, DeviceData.Unmanaged*, void> DeviceEventCb { get; set; }

    delegate* unmanaged[Cdecl]<AuthEventType, void*, void> AuthEventCb { get; set; }

    delegate* unmanaged[Cdecl]<uint, EventAction, void*, void> ObexEventCb { get; set; }
}

public unsafe struct UnmanagedCallbackTable : IUnmanagedCallbackTable
{
    public delegate* unmanaged[Cdecl]<
        EventAction,
        AdapterData.Unmanaged*,
        void> AdapterEventCb { get; set; }

    public delegate* unmanaged[Cdecl]<
        EventAction,
        DeviceData.Unmanaged*,
        void> DeviceEventCb { get; set; }

    public delegate* unmanaged[Cdecl]<AuthEventType, void*, void> AuthEventCb { get; set; }

    public delegate* unmanaged[Cdecl]<uint, EventAction, void*, void> ObexEventCb { get; set; }

    public void Free()
    {
        AdapterEventCb = null;
        DeviceEventCb = null;

        AuthEventCb = null;
        ObexEventCb = null;
    }

    public void Dispose() => Free();
}
