using Nefarius.Utilities.DeviceManagement.PnP;

namespace HBluetoothLib.Platform.Windows.PnP;

internal static class PnPDeviceExtensions
{
    extension(PnPDevice pnpDevice)
    {
        internal T GetPropertyValue<T>(PnPDevicePropertyKey<T> key) =>
            key.GetValueFromDevice(pnpDevice);
    }
}
