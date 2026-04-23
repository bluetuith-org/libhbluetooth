using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Obex.Profiles.Opp;

namespace HBluetoothLib.Obex.Opp;

public static class Opp
{
    private static readonly OppSessionManager SessionManager = Obex.ProfileManager.OppManager;

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_opp_start_session),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_opp_start_session(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null || !pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        var error = AsyncTaskHelper.RunSync(
            (manager: SessionManager, id: *pInDeviceId),
            static t => t.manager.StartFileTransferSessionAsync(t.id)
        );

        return error.SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_opp_queue_file_path),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_opp_queue_file_path(
        DeviceId* pInDeviceId,
        byte* pInFilePath,
        OppData.Unmanaged* pOutQueuedFile,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null || !pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        if (pInFilePath == null)
        {
            return UserErrors
                .InvalidHandle.WithAdditionalInformation("The file path was NULL")
                .SetUserError(ppOutError);
        }

        var filepath = Marshal.PtrToStringUTF8((nint)pInFilePath);

        (var data, var error) = SessionManager.QueueFileSend(*pInDeviceId, filepath);
        if (error == HbSuccess.Ok)
        {
            data.MarshalTo(pOutQueuedFile);
        }

        return error.SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_opp_stop_session),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_opp_stop_session(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null || !pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        var error = AsyncTaskHelper.RunSync(
            (manager: SessionManager, id: *pInDeviceId),
            static t => t.manager.StopFileTransferSessionAsync(t.id)
        );

        return error.SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_opp_cancel_transfer),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_opp_cancel_transfer(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null || !pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        var error = AsyncTaskHelper.RunSync(
            (manager: SessionManager, id: *pInDeviceId),
            static t => t.manager.CancelFileTransferSessionAsync(t.id)
        );

        return error.SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_opp_start_server),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_opp_start_server(
        BluetoothAddress* pInAdapterAddress,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAdapterAddress == null || !pInAdapterAddress->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        var error = AsyncTaskHelper.RunSync(
            (manager: SessionManager, addr: *pInAdapterAddress),
            static t => t.manager.StartFileTransferServerAsync(t.addr)
        );

        return error.SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_opp_stop_server),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_opp_stop_server(
        BluetoothAddress* pInAdapterAddress,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAdapterAddress == null || !pInAdapterAddress->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        var error = AsyncTaskHelper.RunSync(
            (manager: SessionManager, addr: *pInAdapterAddress),
            static t => t.manager.StopFileTransferServerAsync(t.addr)
        );

        return error.SetUserError(ppOutError);
    }
}
