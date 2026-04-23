using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Models;
using BluetoothAddress = HBluetoothLib.Base.Models.BluetoothAddress;

namespace HBluetoothLib;

public static class Utils
{
    [UnmanagedCallersOnly(EntryPoint = nameof(hb_str2addr))]
    public static unsafe HbStatusCode hb_str2addr(
        char* pInString,
        BluetoothAddress* pOutAddr,
        HbErrorUnmanaged** ppOutError
    ) => LibraryErrors.UnsupportedOperation.SetUserError(ppOutError);

    [UnmanagedCallersOnly(EntryPoint = nameof(hb_error_free))]
    public static unsafe void hb_error_free(HbErrorUnmanaged* pInError)
    {
        if (pInError == null)
        {
            return;
        }

        pInError->Free();
    }
}
