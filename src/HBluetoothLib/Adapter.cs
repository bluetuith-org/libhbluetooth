using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib;

public static class Adapter
{
    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_get_adapter),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_get_adapter(
        BluetoothAddress* pInAddr,
        AdapterData.Unmanaged* pOutAdapter,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pOutAdapter == null || pInAddr == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInAddr->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.GetAdapter(pInAddr, pOutAdapter)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_get_adapters),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_get_adapters(
        UnmanagedCollection<AdapterData.Unmanaged>* pInIterator,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInIterator == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.GetAdapters(pInIterator)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_get_paired_devices),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_adapter_get_paired_devices(
        BluetoothAddress* pInAddr,
        UnmanagedCollection<DeviceData.Unmanaged>* pInIterator,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInIterator == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.GetPairedDevices(pInAddr, pInIterator)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_start_discovery),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_adapter_start_discovery(
        BluetoothAddress* pInAddr,
        int timeoutMs,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAddr == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInAddr->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.StartDiscovery(pInAddr, timeoutMs)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_stop_discovery),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_adapter_stop_discovery(
        BluetoothAddress* pInAddr,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAddr == null)
        {
            return UserErrors.InvalidHandle.SetUserError(ppOutError);
        }

        if (!pInAddr->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.StopDiscovery(pInAddr)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_set_powered_state),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_adapter_set_powered_state(
        BluetoothAddress* pInAddr,
        bool state,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAddr == null || !pInAddr->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.SetPoweredState(pInAddr, state)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_set_discoverable_state),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_adapter_set_discoverable_state(
        BluetoothAddress* pInAddr,
        bool state,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAddr == null || !pInAddr->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.SetDiscoverableState(pInAddr, state)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_set_pairable_state),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe HbStatusCode hbc_adapter_set_pairable_state(
        BluetoothAddress* pInAddr,
        bool state,
        HbErrorUnmanaged** ppOutError
    )
    {
        if (pInAddr == null || !pInAddr->IsValid)
        {
            return UserErrors.InvalidAddress.SetUserError(ppOutError);
        }

        return CurrentPlatform
            .Methods.AdapterMethods.SetPairableState(pInAddr, state)
            .SetUserError(ppOutError);
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_free),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe void hbc_adapter_free(AdapterData.Unmanaged* pInAdapter)
    {
        if (pInAdapter == null)
        {
            return;
        }

        pInAdapter->Free();
    }

    [UnmanagedCallersOnly(
        EntryPoint = nameof(hbc_adapter_iterator_free),
        CallConvs = [typeof(CallConvCdecl)]
    )]
    public static unsafe void hbc_adapter_iterator_free(
        UnmanagedCollection<AdapterData.Unmanaged>* pInIterator
    )
    {
        if (pInIterator == null)
        {
            return;
        }

        pInIterator->Free();
    }
}
