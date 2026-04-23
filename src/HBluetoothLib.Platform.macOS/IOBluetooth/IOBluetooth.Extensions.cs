using System.Buffers.Binary;

namespace IOBluetooth;

public static class ServiceUuidExtensions { }

// ReSharper disable once InconsistentNaming
public static class IOBluetoothExtensions
{
    extension(ref Guid serviceUuid)
    {
        public unsafe SdpUuid ToNativeUuid()
        {
            var uuidBytes = serviceUuid.ToByteArray(true);
            fixed (byte* uuidPtr = uuidBytes)
            {
                return SdpUuid.FromBytes(uuidPtr, (uint)(11 + 5));
            }
        }

        public SdpUuid ToShortestNativeUuid()
        {
            var arr = serviceUuid.ToByteArray(true).Take(sizeof(int)).ToArray();
            if (arr.Length != sizeof(int))
                return serviceUuid.ToNativeUuid();

            var uuid32 = BinaryPrimitives.ReadUInt32LittleEndian(arr);

            return SdpUuid.FromUuid32(uuid32);
        }
    }

    extension(ref uint numericValue)
    {
        public unsafe BluetoothPinCode ToNativePinCode(out uint length)
        {
            var pinCodeBytes = BitConverter.GetBytes(numericValue);
            length = (uint)pinCodeBytes.Length;

            var nativePinCode = new BluetoothPinCode();
            fixed (byte* p = pinCodeBytes)
            {
                for (var i = 0; i < pinCodeBytes.Length; i++)
                {
                    nativePinCode.Data[i] = p[i];
                }
            }

            return nativePinCode;
        }
    }
}
