using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib;

public static class Library
{
    [UnmanagedCallersOnly(
        EntryPoint = nameof(hb_get_features),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static FeatureFlags hb_get_features()
    {
        return CurrentPlatform.Methods.GetFeatureFlags();
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hb_set_events_cb),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hb_set_events_cb(
        UnmanagedCallbackTable* pInCallbackTable,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInCallbackTable == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        var reference = Unsafe.AsRef<UnmanagedCallbackTable>(pInCallbackTable);
        _ = CurrentPlatform.Methods.RegisterEventCallbacks(ref reference);

        return HbSuccess.Ok.SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(EntryPoint = nameof(hb_run_main), CallConvs = [typeof(CallConvCdecl)])]
    public static unsafe int hb_run_main(
        delegate* unmanaged[Cdecl]<int> pInMainFunc,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInMainFunc == null)
        {
            return (int)UserErrors.NoMainFunc.SetUserError(ppOutError);
        }

        (var mainRet, var hbError) = CurrentPlatform.Methods.RunMain(pInMainFunc);

        _ = hbError.SetUserError(ppOutError);

        return mainRet;
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hb_set_auth_response),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hb_set_auth_response(
        uint id,
        void* pInResponse,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInResponse == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        return AuthenticationEvent.SetResponse(id, pInResponse).SetUserError(ppOutError);
    }
}
