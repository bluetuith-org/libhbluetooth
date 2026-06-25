using System.Net.NetworkInformation;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.Devices.Connection;
using HBluetoothLib.Platform.Windows.Devices.Pairing;
using HBluetoothLib.Platform.Windows.WinRT;
using Nefarius.Utilities.Bluetooth;
using Windows.Devices.Bluetooth;
using Windows.Win32;
using Windows.Win32.Devices.Bluetooth;

namespace HBluetoothLib.Platform.Windows.Devices;

internal sealed class DeviceMethods(MainMethods main) : IDeviceMethods
{
    public unsafe HbError GetDevice(DeviceId* pInDeviceId, DeviceData.Unmanaged* pInDeviceData)
    {
        if (
            !DeviceStatic.GetCachedDevice(
                ref DeviceId.GetReference(pInDeviceId),
                out var deviceData,
                out var error,
                true
            )
        )
        {
            return error;
        }

        deviceData.MarshalTo(pInDeviceData);

        return HbSuccess.Ok;
    }

    public unsafe HbError ConnectDevice(DeviceId* pInDeviceId)
    {
        if (!CheckDeviceId(pInDeviceId, out var device, out var error))
        {
            return error;
        }

        using var _ = device;
        if (!CheckDeviceConditions(device, false, true, out error))
        {
            return error;
        }

        if (!ConnectionMethods.Connect(ref DeviceId.GetReference(pInDeviceId), device, out error))
        {
            return error;
        }

        return HbSuccess.Ok;
    }

    public unsafe HbError DisconnectDevice(DeviceId* pInDeviceId)
    {
        if (!CheckDeviceId(pInDeviceId, out var device, out var error))
        {
            return error;
        }

        using var _ = device;
        if (!CheckDeviceConditions(device, false, false, out error))
        {
            return error;
        }

        try
        {
            var phy = PhysicalAddress.Parse(device.BluetoothAddress.ToString("x"));

            using HostRadio radio = new();
            radio.DisconnectRemoteDevice(phy);

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return DeviceErrors.NotDisconnected.WithException(ex);
        }
    }

    public unsafe HbError PairDevice(DeviceId* pInDeviceId, int timeoutMs)
    {
        if (!CheckDeviceId(pInDeviceId, out var device, out var error))
        {
            return error;
        }

        using var _ = device;
        if (!CheckDeviceConditions(device, true, null, out error))
        {
            return error;
        }

        return new Pair(
            main.EventMonitor.NativeEventHandler,
            device,
            TimeSpan.FromMilliseconds(timeoutMs)
        ).Start();
    }

    public unsafe HbError CancelPairDevice(DeviceId* pInDeviceId)
    {
        if (!CheckDeviceId(pInDeviceId, out var device, out var error))
        {
            return error;
        }

        using var _ = device;
        return Pair.Stop(ref DeviceId.GetReference(pInDeviceId));
    }

    public unsafe HbError RemoveDevice(DeviceId* pInDeviceId)
    {
        if (!CheckDeviceId(pInDeviceId, out var device, out var error))
        {
            return error;
        }

        using var holder = device;
        if (!CheckDeviceConditions(device, false, null, out error))
        {
            return error;
        }

        try
        {
            using var device1 = BluetoothLEDevice
                .FromBluetoothAddressAsync(device.BluetoothAddress)
                .RunSync();
            _ = (device1?.DeviceInformation.Pairing.UnpairAsync().RunSync());

            var addressParam = new BLUETOOTH_ADDRESS();
            addressParam.Anonymous.ullLong = device.BluetoothAddress;

            var res = PInvoke.BluetoothRemoveDevice(addressParam);
            if (res != 0)
            {
                return DeviceErrors.NotRemoved.WithAdditionalInformation(
                    $"Could not remove device, result was {res}"
                );
            }

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return DeviceErrors.NotRemoved.WithException(ex);
        }
    }

    private static bool CheckDeviceConditions(
        BluetoothDevice device,
        bool? isPaired,
        bool? isConnected,
        out HbError error
    )
    {
        error = HbSuccess.Ok;

        var isAvailable = HostRadio.IsAvailable;
        var isEnabled = HostRadio.IsEnabled;

        if (!isAvailable)
        {
            error = AdapterErrors.NotFound;
            return false;
        }

        if (!isEnabled)
        {
            error = AdapterErrors.NotPoweredOn;
            return false;
        }

        if (isPaired.HasValue && device.DeviceInformation.Pairing.IsPaired == isPaired.Value)
        {
            error = isPaired.Value switch
            {
                true => DeviceErrors.AlreadyPaired,
                false => DeviceErrors.NotPaired,
            };

            return false;
        }

        var connected = device.ConnectionStatus == BluetoothConnectionStatus.Connected;
        if (isConnected.HasValue && connected == isConnected.Value)
        {
            error = isConnected.Value switch
            {
                true => DeviceErrors.AlreadyConnected,
                false => DeviceErrors.NotConnected,
            };

            return false;
        }

        return true;
    }

    private static unsafe bool CheckDeviceId(
        DeviceId* pInDeviceId,
        out BluetoothDevice device,
        out HbError error
    )
    {
        device = null;
        error = HbSuccess.Ok;

        try
        {
            if (
                !DeviceStatic.CheckDeviceExists(
                    ref DeviceId.GetReference(pInDeviceId),
                    out var deviceAddress,
                    out error
                )
            )
            {
                return false;
            }

            device = BluetoothDevice.FromBluetoothAddressAsync(deviceAddress).RunSync();
            return true;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            error = LibraryErrors.UnknownError.WithException(ex);

            return false;
        }
    }
}
