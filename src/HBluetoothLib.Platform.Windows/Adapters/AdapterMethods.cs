using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.Adapters.Discovery;
using HBluetoothLib.Platform.Windows.Devices;
using Nefarius.Utilities.Bluetooth;
using Windows.Win32;
using Windows.Win32.Storage.FileSystem;

namespace HBluetoothLib.Platform.Windows.Adapters;

internal sealed class AdapterMethods(MainMethods main) : IAdapterMethods
{
    private readonly DeviceDiscovery _deviceDiscovery = new(main.MonitorInstance);

    public unsafe HbError GetAdapter(BluetoothAddress* pInAddr, AdapterData.Unmanaged* pAdapter)
    {
        if (!GetAdapterData(pInAddr, out var adapterData, out var error))
        {
            return error;
        }

        adapterData.MarshalTo(pAdapter);

        return HbSuccess.Ok;
    }

    public unsafe HbError GetAdapters(UnmanagedCollection<AdapterData.Unmanaged>* pInIterator)
    {
        if (
            !AdapterData.FromPnPDevice(
                out var adapterData,
                out var error,
                true,
                _deviceDiscovery.IsStarted.Value,
                true
            )
        )
        {
            return error;
        }

        pInIterator->Value = [adapterData.ToUnmanaged()];

        return HbSuccess.Ok;
    }

    public unsafe HbError GetPairedDevices(
        BluetoothAddress* pInAddr,
        UnmanagedCollection<DeviceData.Unmanaged>* pInIterator
    )
    {
        if (!CheckAdapterAddress(pInAddr, out var error))
        {
            return error;
        }

        try
        {
            var pairedDevices = DeviceStatic.GetPairedDevices();
            if (pairedDevices.Count == 0)
            {
                return HbSuccess.Ok;
            }

            var list = new List<DeviceData.Unmanaged>(10);
            for (var i = 0; i < pairedDevices.Count; i++)
            {
                var device = pairedDevices[i];
                if (!DeviceData.FromDeviceInformation(device, true, out var deviceData, out _))
                {
                    continue;
                }

                list.Add(deviceData.ToUnmanaged());
            }

            pInIterator->Value = [.. list];

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return LibraryErrors.UnknownError.WithException(ex);
        }
    }

    public unsafe HbError SetDiscoverableState(BluetoothAddress* pInAddr, bool state)
    {
        if (!CheckAdapterAddress(pInAddr, out var devicePath, out var error))
        {
            return error;
        }

        SafeHandle radioHandle = null;

        try
        {
            radioHandle = PInvoke.CreateFile(
                devicePath,
                (uint)FileAccess.ReadWrite,
                FILE_SHARE_MODE.FILE_SHARE_READ | FILE_SHARE_MODE.FILE_SHARE_WRITE,
                null,
                FILE_CREATION_DISPOSITION.OPEN_EXISTING,
                FILE_FLAGS_AND_ATTRIBUTES.FILE_ATTRIBUTE_NORMAL,
                null
            );

            const int scanFlagsSize = 2;
            const int bufSize = scanFlagsSize * sizeof(short);

            var scanFlags = stackalloc short[scanFlagsSize];
            scanFlags[0] = 0x0103;
            scanFlags[1] = (short)(state ? 1 : 0);

            Span<byte> bufSpan = stackalloc byte[bufSize];
            MemoryMarshal.AsBytes(new Span<short>(scanFlags, scanFlagsSize)).CopyTo(bufSpan);

            var ret = PInvoke.DeviceIoControl(radioHandle, 0x411020, bufSpan, null, out _, null);
            if (!ret)
            {
                return LibraryErrors.UnknownError.WithAdditionalInformation(
                    $"Error setting discoverable state, result was {ret}"
                );
            }

            main.MonitorInstance.PushDiscoverableEvent();

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            return LibraryErrors.UnknownError.WithException(ex);
        }
        finally
        {
            radioHandle?.Close();
        }
    }

    public unsafe HbError SetPairableState(BluetoothAddress* pInAddr, bool state) =>
        LibraryErrors.UnsupportedOperation;

    public unsafe HbError SetPoweredState(BluetoothAddress* pInAddr, bool state)
    {
        if (!CheckAdapterAddress(pInAddr, out var error))
        {
            return error;
        }

        try
        {
            var isOperable = HostRadio.IsOperable;
            if ((state && isOperable) || (!state && !isOperable))
            {
                return HbSuccess.Ok;
            }

            using HostRadio hostRadio = new();
            if (!state)
            {
                hostRadio.DisableRadio();
            }

            return HbSuccess.Ok;
        }
        catch (Exception e)
        {
            return LibraryErrors.UnknownError.WithException(e);
        }
    }

    public unsafe HbError StartDiscovery(BluetoothAddress* pInAddr, int timeoutMs)
    {
        if (!CheckAdapterAddress(pInAddr, out var error))
        {
            return error;
        }

        return _deviceDiscovery.StartDiscovery();
    }

    public unsafe HbError StopDiscovery(BluetoothAddress* pInAddr)
    {
        if (!CheckAdapterAddress(pInAddr, out var error))
        {
            return error;
        }

        return _deviceDiscovery.StopDiscovery();
    }

    private static unsafe bool CheckAdapterAddress(BluetoothAddress* pInAddr, out HbError error)
    {
        error = HbSuccess.Ok;

        try
        {
            if (!HostRadio.GetAddress(out var addrUlong))
            {
                error = AdapterErrors.NotFound;
                return false;
            }

            if (pInAddr->Value != addrUlong)
            {
                error = UserErrors.InvalidAddress;
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);

            error = LibraryErrors.UnknownError.WithException(ex);

            return false;
        }
    }

    private static unsafe bool CheckAdapterAddress(
        BluetoothAddress* pInAddr,
        out string devicePath,
        out HbError error
    )
    {
        error = HbSuccess.Ok;
        devicePath = "";

        try
        {
            if (!HostRadio.GetAddressWithPath(out var addrUlong, out devicePath))
            {
                error = AdapterErrors.NotFound;
                return false;
            }

            if (pInAddr->Value != addrUlong)
            {
                error = UserErrors.InvalidAddress;
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);

            error = LibraryErrors.UnknownError.WithException(ex);

            return false;
        }
    }

    private unsafe bool GetAdapterData(
        BluetoothAddress* pInAddr,
        out AdapterData adapterDevice,
        out HbError error
    )
    {
        error = HbSuccess.Ok;
        adapterDevice = default;

        try
        {
            if (
                !HostRadio.GetAddressWithPnPDevice(
                    out var addrUlong,
                    out var pnpDevice,
                    out _,
                    out _
                )
            )
            {
                error = AdapterErrors.NotFound;
                return false;
            }

            if (pInAddr->Value != addrUlong)
            {
                error = UserErrors.InvalidAddress;
                return false;
            }

            return AdapterData.FromExistingPnPDevice(
                out adapterDevice,
                out error,
                pnpDevice,
                HostRadio.IsEnabled,
                _deviceDiscovery.IsStarted.Value,
                true
            );
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);

            error = LibraryErrors.UnknownError.WithException(ex);

            return false;
        }
    }
}
