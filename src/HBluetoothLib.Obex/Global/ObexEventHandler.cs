using System.Runtime.InteropServices;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;

namespace HBluetoothLib.Obex.Global;

public static class ObexEventHandler
{
    public static unsafe void PublishNativeObexEvent<T>(
        INativeEventHandler eventHandler,
        EventAction eventAction,
        ref T unmanagedData
    )
        where T : unmanaged, IUnmanagedHandle
    {
        using var scope = eventHandler.GetScopedPublisher(ref unmanagedData);

        scope.Execute(
            (eventType: ObexProfileTypes.ObjectPush, action: eventAction),
            static (props, ref obexData, ref table) =>
            {
                fixed (T* ptr = &obexData)
                {
                    var data = new ObexNativeEvent<T> { Data = ptr };

                    if (table.ObexEventCb != null)
                    {
                        table.ObexEventCb((uint)props.eventType, props.action, &data);
                    }
                }
            }
        );
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe ref struct ObexNativeEvent<T>
        where T : unmanaged, IUnmanagedHandle
    {
        public T* Data;
    }
}
