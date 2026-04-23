using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;

namespace HBluetoothLib.Obex.Global;

public abstract record ObexAuthEvent(INativeEventHandler Monitor, TimeSpan TimeoutValue)
    : AuthenticationEvent(Monitor, TimeoutValue)
{
    protected override unsafe HbError ProcessResponse(void* response)
    {
        var resp = (ObexAuthConfirmation*)response;

        try
        {
            if (resp->Confirm)
            {
                return HbSuccess.Ok;
            }

            return LibraryErrors.NotAuthorized;
        }
        finally
        {
            resp->Free();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct ObexAuthConfirmation(bool confirm) : IUnmanagedHandle
    {
        public readonly bool Confirm = confirm;

        public void Free() { }

        public void Dispose() => Free();
    }
}
