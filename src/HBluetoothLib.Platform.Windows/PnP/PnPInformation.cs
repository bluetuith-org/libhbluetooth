using System.Globalization;
using HBluetoothLib.Base.Models;
using Nefarius.Utilities.DeviceManagement.PnP;

namespace HBluetoothLib.Platform.Windows.PnP;

internal static class PnPInformation
{
    internal static readonly Guid BluetoothRadiosInterfaceGuid = Guid.Parse(
        "{92383b0e-f90e-4ac9-8d44-8c2d0d0ebda2}"
    );

    internal static readonly Guid BluetoothDevicesInterfaceGuid = Guid.Parse(
        "{00f40965-e89d-4487-9890-87c3abb211f4}"
    );

    internal static readonly Guid HfEnumeratorInterfaceGuid = Guid.Parse(
        "{bd41df2d-addd-4fc9-a194-b9881d2a2efa}"
    );

    internal static string HfEnumeratorRegistryKey =>
        $@"{DeviceClassesRegistryPath}\{{{HfEnumeratorInterfaceGuid}}}";

    internal static readonly string DeviceClassesRegistryPath =
        @"SYSTEM\CurrentControlSet\Control\DeviceClasses";

    private static readonly PnPDevicePropertyKey<string> PnpDeviceName = new(
        DevicePropertyKey.NAME
    );

    private static readonly PnPDevicePropertyKey<bool> PnpDeviceIsPresent = new(
        DevicePropertyKey.Device_IsPresent
    );

    internal static class Adapter
    {
        internal static readonly string ServicesRegistryPath =
            @"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Services";

        internal static readonly string DiscoverableRegistryKey = "Write Scan Enable";

        internal static readonly string RadioStateRegistryKey = "RadioState";

        internal static PnPDevicePropertyKey<string> Name => PnpDeviceName;
        internal static PnPDevicePropertyKey<bool> IsPresent => PnpDeviceIsPresent;

        internal static readonly PnPDevicePropertyKey<ulong> Address = new(
            Guid.Parse("{A92F26CA-EDA7-4B1D-9DB2-27B68AA5A2EB}"),
            1
        );

        internal static string DeviceParametersRegistryPath(string pnpDeviceId) =>
            $@"SYSTEM\CurrentControlSet\Enum\{pnpDeviceId}\Device Parameters";
    }

    internal static class Device
    {
        internal static readonly Guid DevpkeyBluetoothPropertiesGuid = Guid.Parse(
            "{2bd67d8b-8beb-48d5-87e0-6cda3428040a}"
        );

        internal static PnPDevicePropertyKey<string> Name => PnpDeviceName;

        internal static readonly PnPDevicePropertyKey<string> AepId = new(
            Guid.Parse("{3B2CE006-5E61-4FDE-BAB8-9B8AAC9B26DF}"),
            8
        );

        internal static readonly PnPDevicePropertyKey<uint> Class = new(
            DevpkeyBluetoothPropertiesGuid,
            10
        );

        internal static readonly PnPDevicePropertyKey<bool> IsConnected = new(
            Guid.Parse("{83DA6326-97A6-4088-9453-A1923F573B29}"),
            15
        );

        internal static readonly PnPDevicePropertyKey<byte> BatteryPercentage = new(
            Guid.Parse("{104EA319-6EE2-4701-BD47-8DDBF425BBE5}"),
            2
        );

        internal static string ServicesRegistryPath(DeviceId deviceId)
        {
            var adapterAddr = deviceId.AdapterAddress.Value.ToString("X");
            var deviceAddr = deviceId.DeviceAddress.Value.ToString("X");

            return $@"SYSTEM\CurrentControlSet\Services\BTHPORT\Parameters\Devices\{deviceAddr}\ServicesFor{adapterAddr}";
        }
    }

    internal static bool GetAddressFromInterfaceId(string interfaceId, out ulong addressUlong)
    {
        addressUlong = 0;

        try
        {
            var addr = interfaceId.AsSpan(interfaceId.LastIndexOf('&') + 1)[..12];

            return addr.Length == 12
                && ulong.TryParse(
                    addr,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out addressUlong
                );
        }
        catch
        {
            return false;
        }
    }
}
