using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.PnP;
using Nefarius.Utilities.DeviceManagement.PnP;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace HBluetoothLib.Platform.Windows.Devices;

internal static class DeviceExtensions
{
    extension(BluetoothDevice device)
    {
        internal DeviceId GetDeviceId()
        {
            _ = DeviceStatic.ParseAepId(device.DeviceId, out var deviceId);

            return deviceId;
        }
    }

    extension(DeviceData)
    {
        internal static bool FromDeviceInformation(
            DeviceInformation info,
            bool appendServices,
            out DeviceData data,
            out HbError error
        )
        {
            data = default;
            error = HbSuccess.Ok;

            if (info == null)
            {
                return false;
            }

            (string name, string aepId) = (default, default);
            (bool? isConnected, bool? isPaired) = (default, default);

            var rssi = default(short?);

            (BluetoothMajorClass? classMajor, BluetoothMinorClass? classMinor) = (default, default);
            var capabilities = BluetoothServiceCapabilities.None;

            foreach ((var propKey, var propValue) in info.Properties)
            {
                if (propValue == null)
                {
                    continue;
                }

                switch (propKey)
                {
                    case "System.ItemNameDisplay":
                        name = propValue as string;
                        break;

                    case "System.Devices.Aep.AepId":
                        aepId = propValue as string;
                        break;

                    case "System.Devices.Aep.IsConnected":
                        isConnected = Convert.ToBoolean(propValue);
                        break;

                    case "System.Devices.Aep.IsPaired":
                        isPaired = Convert.ToBoolean(propValue);
                        break;

                    case "System.Devices.Aep.SignalStrength":
                        rssi = Convert.ToInt16(propValue);
                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Major":
                        classMajor = (BluetoothMajorClass)Convert.ToInt32(propValue);
                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Minor":
                        classMinor = (BluetoothMinorClass)Convert.ToInt32(propValue);
                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Audio":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.AudioService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Capturing":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.CapturingService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Information":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.InformationService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.LimitedDiscovery":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.LimitedDiscoverableMode;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Networking":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.NetworkingService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.ObjectXfer":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.ObjectTransferService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Positioning":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.PositioningService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Rendering":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.RenderingService;
                        }

                        break;

                    case "System.Devices.Aep.Bluetooth.Cod.Services.Telephony":
                        if (Convert.ToBoolean(propValue))
                        {
                            capabilities |= BluetoothServiceCapabilities.TelephoneService;
                        }

                        break;
                }
            }

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(aepId))
            {
                error = DeviceErrors.NotFound;
                return false;
            }

            if (!DeviceStatic.ParseAepId(aepId, out var deviceId))
            {
                error = DeviceErrors.NotFound;
                return false;
            }

            var deviceClass = default(uint);
            if (
                classMajor != null
                && classMinor != null
                && capabilities != BluetoothServiceCapabilities.None
            )
            {
                deviceClass = BluetoothClassOfDevice
                    .FromParts(
                        (BluetoothMajorClass)classMajor,
                        (BluetoothMinorClass)classMinor,
                        capabilities
                    )
                    .RawValue;
            }

            var services = default(Guid[]);
            if (appendServices)
            {
                services = DeviceStatic.GetServices(ref deviceId);
            }

            if (isConnected is null or false)
            {
                rssi = null;
            }

            data = new DeviceData()
            {
                DeviceId = deviceId,
                ServiceUuids = services,

                Name = name,
                Alias = aepId,

                DeviceClass = deviceClass,
                IsLegacyPairing = false,

                IsConnected = isConnected,
                IsPaired = isPaired,
                Rssi = rssi,
            };

            return true;
        }

        internal static bool FromPnPDevice(
            PnPDevice pnpDevice,
            out DeviceData data,
            out HbError error
        )
        {
            error = HbSuccess.Ok;
            data = default;

            try
            {
                var aepId = pnpDevice.GetPropertyValue(PnPInformation.Device.AepId);

                if (!DeviceStatic.ParseAepId(aepId, out var deviceId))
                {
                    error = LibraryErrors.UnknownError.WithAdditionalInformation(
                        "The device's AEP ID was not parsed"
                    );
                    return false;
                }

                var name = pnpDevice.GetPropertyValue(PnPInformation.Device.Name);
                var deviceClass = pnpDevice.GetPropertyValue(PnPInformation.Device.Class);
                var isConnected = pnpDevice.GetPropertyValue(PnPInformation.Device.IsConnected);

                data = new DeviceData()
                {
                    DeviceId = deviceId,

                    Name = name,
                    Alias = aepId,

                    DeviceClass = deviceClass,
                    IsLegacyPairing = false,

                    IsConnected = isConnected,
                    IsPaired = true,

                    ServiceUuids = DeviceStatic.GetServices(ref deviceId),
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
