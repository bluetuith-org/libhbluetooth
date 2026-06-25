using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DotNext.Buffers;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;

namespace HBluetoothLib.Base.Models;

[StructLayout(LayoutKind.Sequential)]
public unsafe record struct BluetoothAddress
{
    public const int MaxLength = 6;
    public const int MaxStringLength = 17;

    [InlineArray(MaxLength)]
    public struct Data : IEquatable<Data>
    {
        private byte _0;

        public override bool Equals(object obj) => obj is Data other && Equals(other);

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            hashCode.AddBytes(this);

            return hashCode.ToHashCode();
        }

        public bool Equals(Data other)
        {
            Span<byte> span = this;
            Span<byte> otherSpan = other;

            return span.SequenceEqual(otherSpan);
        }

        public static bool operator ==(Data left, Data right) => left.Equals(right);

        public static bool operator !=(Data left, Data right) => !(left == right);
    }

    public Data DataValue;

    public ulong Value
    {
        get
        {
            Span<byte> addrSpan = stackalloc byte[sizeof(ulong)];

            Span<byte> srcSpan = DataValue;
            srcSpan.CopyTo(addrSpan);

            try
            {
                var value = BitConverter.ToUInt64(addrSpan);
                if (!Validate(value))
                {
                    return 0;
                }

                return value;
            }
            catch (Exception e)
            {
                ExceptionLogger.Log(e);
                return 0;
            }
        }
    }

    public bool IsValid => Value != 0;

    private static bool Validate(ulong value) => !(value <= 0 || value >> 48 != 0);

    public static bool FromValue(ulong value, out BluetoothAddress address)
    {
        address = new BluetoothAddress();

        return address.ConvertValueToAddress(value);
    }

    public static bool TryParse(ReadOnlySpan<char> addr, out BluetoothAddress bluetoothAddress)
    {
        bluetoothAddress = default;

        if (!PhysicalAddress.TryParse(addr, out var physicalAddress) || physicalAddress == null)
        {
            return false;
        }

        bluetoothAddress = new BluetoothAddress();
        Span<byte> data = bluetoothAddress.DataValue;

        var span = physicalAddress.GetAddressBytes().AsSpan();
        span.Reverse();
        span.CopyTo(data);

        return true;
    }

    public bool ConvertValueToAddress(ulong value)
    {
        if (!Validate(value))
        {
            return false;
        }

        var addrBytes = stackalloc byte[sizeof(ulong)];
        var span = new Span<byte>(addrBytes, sizeof(ulong));

        if (!BitConverter.TryWriteBytes(span, value))
        {
            return false;
        }

        Span<byte> data = DataValue;
        span[..MaxLength].CopyTo(data);

        return true;
    }

    public void AppendToBuffer(scoped ref BufferWriterSlim<char> sb)
    {
        Span<byte> buf = DataValue;
        Span<char> span = stackalloc char[2];

        for (var i = MaxLength - 1; i >= 0; i--)
        {
            _ = buf[i].TryFormat(span, out _, "x2");
            sb.Write(span);

            if (i != 0)
            {
                sb.Write(":");
            }
        }
    }

    public override string ToString()
    {
        using var scopedValue = ScopedValue<BufferWriterSlim<char>>.Create(
            new BufferWriterSlim<char>(stackalloc char[MaxStringLength])
        );

        AppendToBuffer(ref scopedValue.ValueRef);

        return scopedValue.ValueRef.ToString();
    }
}
