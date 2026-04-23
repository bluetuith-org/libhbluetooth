using System.Runtime.InteropServices;
using System.Text;
using DotNext.Numerics;

namespace HBluetoothLib.Base.Helpers;

public static class NativeHelper
{
    public static unsafe void FreeAndNullPointer(void* ptr) => NativeMemory.Free(ptr);

    public static unsafe string BytePointerToString(byte* ptr)
    {
        if (ptr == null)
        {
            return "<null>";
        }

        return Marshal.PtrToStringUTF8((nint)ptr);
    }

    public static void ModifyOptionals<T, TE>(
        this ref T unmanagedValue,
        T? cmpValue,
        TE attributeToSet,
        ref TE presentAttributes
    )
        where T : unmanaged
        where TE : struct, Enum
    {
        _ = unmanagedValue;

        var attrEnum = new Enum<TE>(attributeToSet);
        var presentEnum = new Enum<TE>(presentAttributes);

        try
        {
            if (cmpValue == null)
            {
                presentEnum &= ~attrEnum;

                unmanagedValue = default;

                return;
            }

            presentEnum |= attrEnum;
            unmanagedValue = cmpValue.Value;
        }
        finally
        {
            presentAttributes = presentEnum;
        }
    }

    public static unsafe byte* ModifyUtf8StringPtr(string str, byte* ptr)
    {
        if (string.IsNullOrEmpty(str))
        {
            return null;
        }

        var numBytes = (nuint)(Encoding.UTF8.GetByteCount(str) + 1);

        if (ptr == null)
        {
            ptr = (byte*)NativeMemory.Alloc(numBytes);
        }
        else
        {
            ptr = (byte*)NativeMemory.Realloc(ptr, numBytes);
        }

        var span = new Span<byte>(ptr, (int)numBytes);

        _ = Encoding.UTF8.TryGetBytes(str, span, out _);
        span.Slice((int)(numBytes - 1), 1).Clear();

        return ptr;
    }

    public static unsafe Guid* ModifyServicesUuidList(
        Guid* serviceUuids,
        Guid[] services,
        out uint serviceUuidCount
    )
    {
        if (services == null)
        {
            if (serviceUuids != null)
            {
                NativeMemory.Free(serviceUuids);
            }

            serviceUuidCount = 0;

            return null;
        }

        serviceUuidCount = (uint)services.Length;

        if (serviceUuids == null)
        {
            serviceUuids = (Guid*)NativeMemory.Alloc((nuint)(services.Length * sizeof(Guid)));
        }
        else
        {
            serviceUuids = (Guid*)
                NativeMemory.Realloc(serviceUuids, (nuint)(services.Length * sizeof(Guid)));
        }

        var span = new Span<Guid>(serviceUuids, (int)serviceUuidCount);
        for (var i = 0; i < services.Length; i++)
        {
            _ = GuidHelper.ParseBluetoothServiceUuid(services[i], out var guid);
            services[i] = guid;
        }

        services.AsSpan().CopyTo(span);

        return serviceUuids;
    }
}
