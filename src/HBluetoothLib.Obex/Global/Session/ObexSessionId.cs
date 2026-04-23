using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Obex.Global.Session;

public readonly record struct ObexSessionId
{
    private enum IdType : uint
    {
        Adapter,
        Device,
    }

    private readonly IdType _type;

    private readonly ulong _adapterAddressValue;
    private readonly ulong _deviceAddressValue;

    public BluetoothAddress AdapterAddress
    {
        get
        {
            if (_type != IdType.Adapter)
            {
                throw new InvalidOperationException();
            }

            _ = BluetoothAddress.FromValue(_adapterAddressValue, out var adapterAddress);
            return adapterAddress;
        }
    }

    public DeviceId DeviceId
    {
        get
        {
            if (_type != IdType.Device)
            {
                throw new InvalidOperationException();
            }

            _ = DeviceId.FromValues(_deviceAddressValue, _adapterAddressValue, out var deviceId);
            return deviceId;
        }
    }

    public ObexSessionId(BluetoothAddress adapterAddress)
    {
        _type = IdType.Adapter;

        _adapterAddressValue = adapterAddress.Value;
    }

    public ObexSessionId(DeviceId deviceId)
    {
        _type = IdType.Device;

        _adapterAddressValue = deviceId.AdapterAddress.Value;
        _deviceAddressValue = deviceId.DeviceAddress.Value;
    }

    public static ObexSessionId CreateFromDeviceId(DeviceId id) => new(id);

    public static ObexSessionId CreateFromAdapterAddress(BluetoothAddress address) => new(address);
}
