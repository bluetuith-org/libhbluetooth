using HBluetoothLib.Base.Models;

namespace IOBluetooth;

public static class BluetoothAddressExtensions
{
    private const int ArrLength = BluetoothAddress.MaxLength;

    extension(BluetoothDeviceAddress address)
    {
        private void CopyAsBigEndian(Span<byte> addr)
        {
            for (var i = 0; i < ArrLength; i++)
            {
                addr[(ArrLength - 1) - i] = address.Data[i];
            }
        }

        public BluetoothAddress ToManaged()
        {
            var bdaddr = new BluetoothAddress();

            address.CopyAsBigEndian(bdaddr.DataValue);

            return bdaddr;
        }
    }

    extension(BluetoothAddress bdaddr)
    {
        private void CopyAsLittleEndian(Span<byte> addr)
        {
            for (var i = 0; i < ArrLength; i++)
            {
                addr[i] = bdaddr.DataValue[(ArrLength - 1) - i];
            }
        }

        public BluetoothDeviceAddress ToNative()
        {
            var nativeAddress = new BluetoothDeviceAddress();
            Span<byte> addrSpan = nativeAddress.Data;

            bdaddr.CopyAsLittleEndian(addrSpan);

            return nativeAddress;
        }

        public bool IsEqual(BluetoothDeviceAddress nativeAddress)
        {
            for (var i = 0; i < ArrLength; i++)
            {
                if (bdaddr.DataValue[(ArrLength - 1) - i] != nativeAddress.Data[i])
                    return false;
            }

            return true;
        }
    }
}
