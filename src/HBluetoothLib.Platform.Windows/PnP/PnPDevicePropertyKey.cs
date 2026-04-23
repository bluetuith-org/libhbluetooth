using Nefarius.Utilities.DeviceManagement.PnP;

namespace HBluetoothLib.Platform.Windows.PnP;

internal class PnPDevicePropertyKey<T>
{
    private readonly DevicePropertyKey _propertyKey;

    public PnPDevicePropertyKey(Guid property, uint identifier) =>
        _propertyKey = CustomDeviceProperty.CreateCustomDeviceProperty(
            property,
            identifier,
            typeof(T)
        );

    public PnPDevicePropertyKey(DevicePropertyKey propertyKey) => _propertyKey = propertyKey;

    internal T GetValueFromDevice(PnPDevice device) => device.GetProperty<T>(_propertyKey);
}
