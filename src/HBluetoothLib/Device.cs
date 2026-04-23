using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib;

public static class Device
{
    [UnmanagedCallersOnly(EntryPoint = nameof(hbc_get_device), CallConvs = [typeof(CallConvCdecl)])]
    public static unsafe HbStatusCode hbc_get_device(
        DeviceId* pInDeviceId,
        DeviceData.Unmanaged* pInDeviceData,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null || pInDeviceData == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.DeviceMethods.GetDevice(pInDeviceId, pInDeviceData)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_connect),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_device_connect(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.DeviceMethods.ConnectDevice(pInDeviceId)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_disconnect),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_device_disconnect(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.DeviceMethods.DisconnectDevice(pInDeviceId)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_pair),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_device_pair(
        DeviceId* pInDeviceId,
        int timeoutMs,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        const int defaultTimeoutMs = 10000;
        if (timeoutMs <= 0)
        {
            timeoutMs = defaultTimeoutMs;
        }

        return CurrentPlatform
            .Methods.DeviceMethods.PairDevice(pInDeviceId, timeoutMs)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_pair_cancel),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_device_pair_cancel(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.DeviceMethods.CancelPairDevice(pInDeviceId)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_remove),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_device_remove(
        DeviceId* pInDeviceId,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInDeviceId == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInDeviceId->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.DeviceMethods.RemoveDevice(pInDeviceId)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_free),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe void hbc_device_free(DeviceData.Unmanaged* pInDeviceData)
    {
        if (pInDeviceData == null)
        {
            return;
        }

        pInDeviceData->Free();
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_device_iterator_free),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe void hbc_device_iterator_free(
        UnmanagedCollection<DeviceData.Unmanaged>* pInIterator
    )
    {
        if (pInIterator == null)
        {
            return;
        }

        pInIterator->Free();
    }
}
