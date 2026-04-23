using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Platform;

public interface IDeviceMethods
{
    unsafe HbError GetDevice(DeviceId* pInDeviceId, DeviceData.Unmanaged* pInDeviceData);

    unsafe HbError ConnectDevice(DeviceId* pInDeviceId);
    unsafe HbError DisconnectDevice(DeviceId* pInDeviceId);
    unsafe HbError PairDevice(DeviceId* pInDeviceId, int timeoutMs);
    unsafe HbError CancelPairDevice(DeviceId* pInDeviceId);
    unsafe HbError RemoveDevice(DeviceId* pInDeviceId);
}
