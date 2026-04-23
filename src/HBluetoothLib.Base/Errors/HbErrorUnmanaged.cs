using System.Runtime.InteropServices;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;

namespace HBluetoothLib.Base.Errors;

[StructLayout(LayoutKind.Sequential)]
public unsafe struct HbErrorUnmanaged : IUnmanagedHandle
{
    private HbErrorCategory _category;
    private uint _code;

    private byte* _description;
    private byte* _additionalInformation;

    private nint _handle;

    public void SetErrorInformation(
        GCHandle handle,
        HbErrorCategory category,
        uint code,
        string description,
        string additionalInformation
    )
    {
        _handle = (nint)handle;

        _category = category;
        _code = code;

        _description = NativeHelper.ModifyUtf8StringPtr(description, _description);
        _additionalInformation = NativeHelper.ModifyUtf8StringPtr(
            additionalInformation,
            _additionalInformation
        );
    }

    public void Free()
    {
        if (_description != null)
        {
            NativeMemory.Free(_description);
        }

        if (_additionalInformation != null)
        {
            NativeMemory.Free(_additionalInformation);
        }

        if (_handle != 0)
        {
            GCHandle.FromIntPtr(_handle).Free();
        }
    }

    public void Dispose() => Free();
}
