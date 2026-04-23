using System.Runtime.CompilerServices;
using HBluetoothLib.Base.Models;
using IOBluetooth.Shim;

namespace IOBluetooth;

public static class BluetoothDeviceExtensions
{
    extension(BluetoothDevice device)
    {
        private string AddressToString => device.AddressString.Replace("-", ":").ToUpperInvariant();

        public unsafe BluetoothDeviceAddress GetAddress() =>
            Unsafe.AsRef<BluetoothDeviceAddress>(device.Address().ToPointer());

        public static bool FromDeviceId(DeviceId deviceId, out BluetoothDevice knownDevice)
        {
            knownDevice = null!;

            var address = deviceId.DeviceAddress;
            var nativeAddress = address.ToNative();

            var isKnown = false;
            knownDevice = BluetoothShim.GetKnownDeviceByAddress(ref nativeAddress, ref isKnown);

            return isKnown;
        }

        private Guid[] GetServices()
        {
            var services = device.Services;
            var serviceList = new List<Guid>();

            foreach (var service in services)
            {
                if (SdpParser.GetServiceFromSdpRecord(service, out var serviceUuid))
                    serviceList.Add(serviceUuid);
            }

            return serviceList.ToArray();
        }

        public DeviceId GetDeviceId(BluetoothAddress controllerAddress = default)
        {
            if (controllerAddress == default)
            {
                HostController.GetAddress(out var address);
                controllerAddress = address.ToManaged();
            }

            var deviceAddress = device.GetAddress();

            var deviceId = new DeviceId
            {
                DeviceAddress = deviceAddress.ToManaged(),
                AdapterAddress = controllerAddress,
            };

            return deviceId;
        }

        public DeviceData ToDeviceData(
            ref BluetoothAddress adapterAddress,
            bool appendServices,
            DeviceEventData data = default
        )
        {
            if (adapterAddress == default && HostController.GetAddress(out var addr))
            {
                adapterAddress = addr.ToManaged();
            }

            uint? percentage = null;
            if (data != default)
            {
                percentage =
                    data.BatteryInfo.BatteryPercentCombined <= 0
                        ? null
                        : (uint)data.BatteryInfo.BatteryPercentCombined;
            }

            return new DeviceData(device.GetAddress().ToManaged(), adapterAddress)
            {
                Name = device.Name,
                DeviceClass = device.ClassOfDevice,
                IsLegacyPairing = false,
                IsConnected = device.IsConnected,
                IsPaired = device.IsPaired,
                Rssi = device.Rssi == 0 ? null : device.Rssi,
                ServiceUuids = appendServices ? device.GetServices() : null,
                BatteryPercentage = percentage,
            };
        }
    }
}
