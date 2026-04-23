using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.PnP;
using Nefarius.Utilities.Bluetooth;
using Nefarius.Utilities.DeviceManagement.PnP;
using Windows.Win32;

namespace HBluetoothLib.Platform.Windows.Adapters;

[Flags]
public enum AdArgs
{
    None = 0,
    AddressOnly = 1 << 1,
    EventOnly = 1 << 2,
    AppendServices = 1 << 3,
    IsOperable = 1 << 4,
}

internal static class AdapterExtensions
{
    extension(HostRadio)
    {
        internal static bool GetAddress(out ulong address) =>
            HostRadio.GetAddressWithPnPDevice(out address, out _, out _, out _);

        internal static bool GetAddressWithPath(out ulong address, out string path) =>
            HostRadio.GetAddressWithPnPDevice(out address, out _, out path, out _);

        internal static bool GetAddressWithPnPDevice(
            out ulong address,
            out PnPDevice pnpDevice,
            out string path,
            out string instanceId
        )
        {
            pnpDevice = null;

            address = 0;
            path = "";

            if (!HostRadio.GetDevicePath(out path, out instanceId))
            {
                return false;
            }

            pnpDevice = PnPDevice.GetDeviceByInstanceId(instanceId);
            address = pnpDevice.GetPropertyValue(PnPInformation.Adapter.Address);

            return true;
        }

        private static bool GetDevicePath(out string path, out string instanceId) =>
            Devcon.FindByInterfaceGuid(HostRadio.DeviceInterface, out path, out instanceId);
    }

    extension(AdapterData)
    {
        internal static bool FromPnPDevice(
            out AdapterData adapterData,
            out HbError error,
            bool checkIfOperable,
            bool isDiscovering,
            bool appendServices
        )
        {
            error = HbSuccess.Ok;
            adapterData = default;

            if (!Devcon.FindByInterfaceGuid(HostRadio.DeviceInterface, out var pnpDevice, 0, true))
            {
                error = AdapterErrors.NotFound;
                return false;
            }

            var isOperable = HostRadio.IsOperable;
            if (checkIfOperable && !isOperable)
            {
                error = AdapterErrors.NotPoweredOn;
                return false;
            }

            return AdapterData.FromExistingPnPDevice(
                out adapterData,
                out error,
                pnpDevice,
                isOperable,
                isDiscovering,
                appendServices
            );
        }

        internal static bool FromExistingPnPDevice(
            out AdapterData adapterData,
            out HbError error,
            PnPDevice device,
            bool isOperable,
            bool isDiscovering,
            bool appendServices
        )
        {
            error = HbSuccess.Ok;
            adapterData = default;

            try
            {
                _ = BluetoothAddress.FromValue(
                    device.GetPropertyValue(PnPInformation.Adapter.Address),
                    out var addr
                );

                var services = default(Guid[]);
                if (appendServices)
                {
                    services = AdapterStatic.GetServices();
                }

                var name = device.GetPropertyValue(PnPInformation.Adapter.Name);
                var uniqueId = device.DeviceId;
                var isDiscoverable = PInvoke.BluetoothIsDiscoverable(null) > 0;

                adapterData = new AdapterData()
                {
                    Address = addr,

                    ServiceUuids = services,

                    Name = name,
                    UniqueName = uniqueId,

                    IsPowered = isOperable,
                    IsPairable = isOperable,
                    IsDiscoverable = isDiscoverable,
                    IsDiscovering = isDiscovering,
                };

                return true;
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
                error = LibraryErrors.UnknownError.WithException(ex);

                return false;
            }
        }
    }
}
