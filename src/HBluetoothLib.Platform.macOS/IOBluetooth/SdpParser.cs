using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using DotNext.Numerics;
using HBluetoothLib.Base.Generic;

namespace IOBluetooth;

public abstract class SdpParser
{
    public static unsafe bool GetServiceFromSdpRecord(NSObject? sdpObject, out Guid service)
    {
        service = Guid.Empty;

        try
        {
            if (
                sdpObject is not SdpServiceRecord record
                || record.GetAttributeDataElement(1) is not { } element
            )
            {
                return false;
            }

            var uuid = element.UuidValue;
            const uint sizeofUInt128 = sizeof(ulong) * 2;

            switch (element.TypeDescriptor)
            {
                case SdpDataElementType.DataElementSequence:
                    if (element.ArrayValue is not { } elemArray || elemArray.Length == 0)
                        return false;

                    uuid = elemArray[0].UuidValue;
                    goto case SdpDataElementType.Uuid;

                case SdpDataElementType.Uuid:
                    if (uuid == null)
                        return false;

                    var span = new Span<byte>(uuid.Bytes.ToPointer(), (int)uuid.Length);
                    switch (uuid.Length)
                    {
                        case sizeof(ushort):
                            var uuidShort = BinaryPrimitives.ReadUInt16BigEndian(span);
                            service = CreateBluetoothUuidShort(uuidShort);

                            break;

                        case sizeof(uint):
                            var uuidInt = BinaryPrimitives.ReadUInt32BigEndian(span);
                            service = CreateBluetoothUuid(uuidInt);

                            break;

                        case sizeofUInt128:
                            var uuidBig = BinaryPrimitives.ReadUInt128BigEndian(span);
                            service = CreateBluetoothUuidBig(ref uuidBig);

                            break;
                    }

                    break;

                case SdpDataElementType.Nil:
                case SdpDataElementType.UnsignedInt:
                case SdpDataElementType.SignedInt:
                case SdpDataElementType.String:
                case SdpDataElementType.Boolean:
                case SdpDataElementType.DataElementAlternative:
                case SdpDataElementType.Url:
                default:
                    return false;
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return false;
        }

        return true;
    }

    private static Guid CreateBluetoothUuid(uint uuidInt) =>
        new(uuidInt, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB);

    private static Guid CreateBluetoothUuidShort(ushort uuidShort) =>
        CreateBluetoothUuid(uuidShort);

    private static Guid CreateBluetoothUuidBig(ref UInt128 uuidBig)
    {
        Span<byte> span = stackalloc byte[UInt128.MaxByteCount];
        BinaryPrimitives.WriteUInt128BigEndian(span, uuidBig);

        return new Guid(span);
    }
}
