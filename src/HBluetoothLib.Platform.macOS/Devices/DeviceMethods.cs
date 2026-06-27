using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using IOBluetooth;
using IOBluetooth.Shim;
using Proto.Promises;
using Timeout = DotNext.Threading.Timeout;

namespace HBluetoothLib.Platform.macOS.Devices;

public sealed class DeviceMethods(MainMethods main) : IDeviceMethods
{
    public unsafe HbError GetDevice(DeviceId* pInDeviceId, DeviceData.Unmanaged* pInDeviceData)
    {
        if (!CheckDeviceId(pInDeviceId, out var device, out var address, out var error))
            return error;

        var addr = address.ToManaged();
        var data = device.ToDeviceData(ref addr, true);

        pInDeviceData->Marshal(ref data);

        return HbSuccess.Ok;
    }

    public unsafe HbError ConnectDevice(DeviceId* pInDeviceId)
    {
        if (
            !CheckDeviceId(pInDeviceId, out var device, out _, out var error)
            || !CheckDeviceConditions(device, false, true, out error)
        )
            return error;

        try
        {
            var callback = new ConnectionAsyncCallBack();

            var openConnectionResult = device.OpenConnection(callback);

            return callback.ResolveConnectionStatus(openConnectionResult);
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return DeviceErrors.NotConnected.WithException(e);
        }
    }

    public unsafe HbError DisconnectDevice(DeviceId* pInDeviceId)
    {
        if (
            !CheckDeviceId(pInDeviceId, out var device, out _, out var error)
            || !CheckDeviceConditions(device, false, false, out error)
        )
            return error;

        try
        {
            var result = device.CloseConnection();
            var disconnected = AsyncTaskHelper.RunSync(device, CheckDisconnectedAsync);

            return result == 0 && disconnected
                ? HbSuccess.Ok
                : DeviceErrors.NotDisconnected.WithAdditionalInformation(
                    $"IOBluetoothDevice close connection result : {result}"
                );
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return DeviceErrors.NotDisconnected.WithException(e);
        }
    }

    public unsafe HbError PairDevice(DeviceId* pInDeviceId, int timeoutMs)
    {
        if (
            !CheckDeviceId(pInDeviceId, out var device, out _, out var error)
            || !CheckDeviceConditions(device, true, null, out error)
        )
            return error;

        var pairing = new Pairing(
            main.EventMonitor.NativeEventHandler,
            device,
            TimeSpan.FromMilliseconds(timeoutMs)
        );
        return AsyncTaskHelper.RunSync(pairing, p => p.Start());
    }

    public unsafe HbError CancelPairDevice(DeviceId* pInDeviceId)
    {
        if (!CheckDeviceId(pInDeviceId, out _, out _, out var error))
            return error;

        return Pairing.Stop(ref *pInDeviceId);
    }

    public unsafe HbError RemoveDevice(DeviceId* pInDeviceId)
    {
        if (
            !CheckDeviceId(pInDeviceId, out var device, out _, out var error)
            || !CheckDeviceConditions(device, false, null, out error)
        )
            return error;

        try
        {
            BluetoothShim.RemoveKnownDevice(device);
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return DeviceErrors.NotRemoved.WithException(e);
        }

        return HbSuccess.Ok;
    }

    private static async Promise<bool> CheckDisconnectedAsync(BluetoothDevice d)
    {
        var timeout = new Timeout(TimeSpan.FromSeconds(10));
        var waitTimeSpan = TimeSpan.FromMilliseconds(500);

        while (!timeout.IsExpired)
        {
            if (!d.IsConnected)
                break;

            await Promise.Delay(waitTimeSpan);
        }

        return !d.IsConnected;
    }

    private static bool CheckDeviceConditions(
        BluetoothDevice device,
        bool? isPaired,
        bool? isConnected,
        out HbError error
    )
    {
        error = HbSuccess.Ok;

        if (HostController.DefaultController == null)
        {
            error = AdapterErrors.NotFound;
            return false;
        }

        if (HostController.DefaultController.PowerState != HciPowerState.On)
        {
            error = AdapterErrors.NotPoweredOn;
            return false;
        }

        if (isPaired.HasValue && device.IsPaired == isPaired.Value)
        {
            error = isPaired.Value switch
            {
                true => DeviceErrors.AlreadyPaired,
                false => DeviceErrors.NotPaired,
            };

            return false;
        }

        if (isConnected.HasValue && device.IsConnected == isConnected.Value)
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
        out BluetoothDeviceAddress controllerAddress,
        out HbError error
    )
    {
        device = null;
        error = HbSuccess.Ok;
        controllerAddress = default;

        if (
            HostController.DefaultController == null
            || !HostController.GetAddress(out var address)
            || !pInDeviceId->AdapterAddress.IsEqual(address)
        )
            error = AdapterErrors.NotFound;

        var nativeAddress = pInDeviceId->DeviceAddress.ToNative();
        var known = false;

        device = BluetoothShim.GetKnownDeviceByAddress(ref nativeAddress, ref known);
        if (!known)
            error = DeviceErrors.NotFound;

        return error.IsSuccess;
    }
}

internal class ConnectionAsyncCallBack : BluetoothDeviceAsyncCallbacks
{
    private readonly Promise<int>.Deferred _promise = Promise<int>.NewDeferred();

    public override void ConnectionComplete(BluetoothDevice device, int status)
    {
        _promise.Resolve(status);
    }

    public HbError ResolveConnectionStatus(int openConnectionStatus)
    {
        if (openConnectionStatus != 0)
        {
            return DeviceErrors.NotConnected.WithAdditionalInformation(
                $"Could not open connection: result was {openConnectionStatus}"
            );
        }

        var waited = GetConnectionStatus(out var connectionCompleteStatus);
        if (!waited)
        {
            return DeviceErrors.NotConnected.WithAdditionalInformation(
                "The connection request has timed out"
            );
        }

        if (connectionCompleteStatus != 0)
        {
            return DeviceErrors.NotConnected.WithAdditionalInformation(
                $"Connection result was {connectionCompleteStatus}"
            );
        }

        return HbSuccess.Ok;
    }

    public bool GetConnectionStatus(out int status)
    {
        status = 0;
        var waited = _promise.Promise.TryWaitForResultNoThrow(
            TimeSpan.FromSeconds(10),
            out var container
        );
        if (waited)
        {
            status = container.Value;
        }

        return waited;
    }
}
