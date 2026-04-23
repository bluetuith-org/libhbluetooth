using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Platform;

public interface IAdapterMethods
{
    unsafe HbError GetAdapter(BluetoothAddress* pInAddr, AdapterData.Unmanaged* pAdapter);

    unsafe HbError GetAdapters(UnmanagedCollection<AdapterData.Unmanaged>* pInIterator);
    unsafe HbError GetPairedDevices(
        BluetoothAddress* pInAddr,
        UnmanagedCollection<DeviceData.Unmanaged>* pInIterator
    );

    unsafe HbError StartDiscovery(BluetoothAddress* pInAddr, int timeoutMs);
    unsafe HbError StopDiscovery(BluetoothAddress* pInAddr);

    unsafe HbError SetPoweredState(BluetoothAddress* pInAddr, bool state);
    unsafe HbError SetDiscoverableState(BluetoothAddress* pInAddr, bool state);
    unsafe HbError SetPairableState(BluetoothAddress* pInAddr, bool state);
}
