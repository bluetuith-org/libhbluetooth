using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using IOBluetooth;
using IOBluetooth.Shim;

namespace HBluetoothLib.Platform.macOS.Adapters;

public sealed class AdapterMethods(MainMethods main) : IAdapterMethods
{
    private readonly Discovery _discovery = new(main.EventMonitor);

    public unsafe HbError GetAdapter(BluetoothAddress* pInAddr, AdapterData.Unmanaged* pAdapter)
    {
        if (!CheckAdapterAddress(pInAddr, out var hostController, out var error))
            return error;

        var data = hostController.ToAdapterData(default, _discovery.Started.Value);
        pAdapter->Marshal(ref data);

        return HbSuccess.Ok;
    }

    public unsafe HbError GetAdapters(UnmanagedCollection<AdapterData.Unmanaged>* pInIterator)
    {
        var hostController = HostController.DefaultController;
        if (hostController == null)
            return AdapterErrors.NotFound;

        var adapter = HostController.DefaultController.ToAdapterData(
            default,
            _discovery.Started.Value
        );

        pInIterator->Value = [adapter.ToUnmanaged()];

        return HbSuccess.Ok;
    }

    public unsafe HbError GetPairedDevices(
        BluetoothAddress* pInAddr,
        UnmanagedCollection<DeviceData.Unmanaged>* pInIterator
    )
    {
        if (!CheckAdapterAddress(pInAddr, out _, out var error))
            return error;

        try
        {
            var devicesResult = BluetoothShim.GetPairedDevices();
            if (devicesResult.Error != null)
                return AdapterErrors.NoPairedDevices.WithAdditionalInformation(
                    devicesResult.Error.Description
                );

            var list = new List<DeviceData.Unmanaged>();
            var addr = *pInAddr;

            foreach (var device in devicesResult.Value)
            {
                list.Add(device.ToDeviceData(ref addr, true).ToUnmanaged());
            }

            pInIterator->Value = list.ToArray();
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return AdapterErrors.NoPairedDevices.WithException(e);
        }

        return HbSuccess.Ok;
    }

    public unsafe HbError StartDiscovery(BluetoothAddress* pInAddr, int timeoutMs)
    {
        if (!CheckAdapterAddress(pInAddr, out _, out var error))
            return error;

        return _discovery.StartDiscovery(TimeSpan.FromMilliseconds(timeoutMs));
    }

    public unsafe HbError StopDiscovery(BluetoothAddress* pInAddr)
    {
        if (!CheckAdapterAddress(pInAddr, out _, out var error))
            return error;

        return _discovery.StopDiscovery();
    }

    public unsafe HbError SetPoweredState(BluetoothAddress* pInAddr, bool state)
    {
        if (!CheckAdapterAddress(pInAddr, out _, out var error))
            return error;

        HostController.SetPowerState(state ? 1 : 0);

        return HbSuccess.Ok;
    }

    public unsafe HbError SetDiscoverableState(BluetoothAddress* pInAddr, bool state)
    {
        if (!CheckAdapterAddress(pInAddr, out _, out var error))
            return error;

        HostController.SetDiscoverableState(state ? 1 : 0);

        return HbSuccess.Ok;
    }

    public unsafe HbError SetPairableState(BluetoothAddress* pInAddr, bool state)
    {
        return LibraryErrors.UnsupportedOperation;
    }

    private static unsafe bool CheckAdapterAddress(
        BluetoothAddress* pInAddr,
        out HostController hostController,
        out HbError error
    )
    {
        error = HbSuccess.Ok;
        hostController = HostController.DefaultController;

        if (
            HostController.DefaultController == null
            || !HostController.GetAddress(out var address)
            || !pInAddr->IsEqual(address)
        )
            error = AdapterErrors.NotFound;

        return error.IsSuccess;
    }
}
