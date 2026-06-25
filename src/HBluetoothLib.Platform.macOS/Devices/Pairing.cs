using System.Collections.Concurrent;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using IOBluetooth;
using IOBluetooth.Shim;
using Proto.Promises;

namespace HBluetoothLib.Platform.macOS.Devices;

internal sealed class Pairing(INativeEventHandler monitor, BluetoothDevice device, TimeSpan timeout)
{
    private static readonly ConcurrentDictionary<
        DeviceId,
        NativePairingAuthEvent
    > PairingOperations = new();

    internal async Promise<HbError> Start()
    {
        if (PairingOperations.ContainsKey(device.GetDeviceId()))
            return LibraryErrors.OperationInProgress;

        try
        {
            using var pairingDelegate = new PairingDelegate(monitor, timeout);
            using var pairingController = new DevicePair(pairingDelegate);

            BluetoothShim.SetNilPeripheral(device);

            pairingController.Device = device;
            var res = pairingController.Start();
            if (res != 0)
                return DeviceErrors.NotPaired.WithAdditionalInformation(
                    $"The pairing operation could not be started (Operation result {res})"
                );

            var paired = await pairingDelegate.WaitForDevicePair();
            if (!paired)
                return DeviceErrors.NotPaired;
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return DeviceErrors.NotPaired.WithException(e);
        }
        finally
        {
            PairingOperations.TryRemove(device.GetDeviceId(), out _);
        }

        return HbSuccess.Ok;
    }

    internal static HbError Stop(ref DeviceId deviceId)
    {
        if (!PairingOperations.TryRemove(deviceId, out var pairingAuthEvent))
            return UserErrors.InvalidAddress.WithAdditionalInformation(
                "No such device was being paired"
            );

        pairingAuthEvent.Cancel();

        return HbSuccess.Ok;
    }

    private static void AddOperation(ref DeviceId id, NativePairingAuthEvent authEvent)
    {
        PairingOperations.TryAdd(id, authEvent);
    }

    private static bool RemoveOperation(ref DeviceId id, out NativePairingAuthEvent authEvent)
    {
        return PairingOperations.TryRemove(id, out authEvent);
    }

    private class PairingDelegate(INativeEventHandler monitor, TimeSpan timeout)
        : DevicePairDelegate
    {
        private readonly Promise<bool>.Deferred _deferred = Promise.NewDeferred<bool>();

        internal Promise<bool> WaitForDevicePair()
        {
            return _deferred.Promise;
        }

        public override void PairingFinished(DevicePair sender, int error)
        {
            SetResult(error == 0);
        }

        public override void PairingPinCodeRequest(DevicePair sender)
        {
            using var authEvent = new NativePairingAuthEvent(monitor, sender.Device, timeout);

            try
            {
                if (!authEvent.WaitForResponse())
                {
                    SetResult(false);
                    sender.Stop();

                    return;
                }

                var bluetoothPin = authEvent.NativePinCode;
                sender.ReplyPinCode(authEvent.NativePinCodeLength, ref bluetoothPin);
            }
            catch (Exception e)
            {
                ExceptionLogger.Log(e);
                SetResult(false);
            }
        }

        public override void PairingUserConfirmationRequest(DevicePair sender, uint numericValue)
        {
            using var authEvent = new NativePairingAuthEvent(
                monitor,
                sender.Device,
                timeout,
                numericValue,
                AuthType.ConfirmPasskey
            );

            try
            {
                if (!authEvent.WaitForResponse())
                {
                    SetResult(false);
                    sender.Stop();

                    return;
                }

                var bluetoothPin = numericValue.ToNativePinCode(out var length);
                sender.ReplyPinCode(length, ref bluetoothPin);
            }
            catch (Exception e)
            {
                ExceptionLogger.Log(e);
                SetResult(false);
            }
        }

        public override void PairingUserPasskeyNotification(DevicePair sender, uint passkey)
        {
            using var authEvent = new NativePairingAuthEvent(
                monitor,
                sender.Device,
                timeout,
                passkey,
                AuthType.DisplayPasskey
            );

            if (!authEvent.WaitForResponse())
            {
                SetResult(false);
                sender.Stop();
            }
        }

        private void SetResult(bool result)
        {
            _deferred.Resolve(result);
        }

        public override void SimplePairingComplete(DevicePair sender, byte status) { }
    }

    private sealed record NativePairingAuthEvent : PairingAuthEvent, IDisposable
    {
        internal readonly BluetoothPinCode NativePinCode;
        internal readonly uint NativePinCodeLength;

        protected override AuthType AuthType { get; }

        protected override AuthReplyMethod Method =>
            AuthType switch
            {
                AuthType.DisplayPasskey or AuthType.DisplayPinCode =>
                    AuthReplyMethod.ReplyWithInput,
                _ => AuthReplyMethod.ReplyConfirm,
            };

        protected override uint Passkey { get; }

        protected override string PinCode { get; }

        public NativePairingAuthEvent(
            INativeEventHandler monitor,
            BluetoothDevice device,
            TimeSpan timeout
        )
            : base(monitor, device.GetDeviceId(), timeout)
        {
            var pinCode = (uint)Random.Shared.Next(1000, 9999);
            PinCode = pinCode.ToString();
            NativePinCode = pinCode.ToNativePinCode(out NativePinCodeLength);

            AuthType = AuthType.ConfirmPasskey;

            AddOperation(ref DeviceId, this);
        }

        public NativePairingAuthEvent(
            INativeEventHandler monitor,
            BluetoothDevice device,
            TimeSpan timeout,
            uint passkey,
            AuthType authType
        )
            : base(monitor, device.GetDeviceId(), timeout)
        {
            DeviceId = device.GetDeviceId();

            Passkey = passkey;
            AuthType = authType;

            AddOperation(ref DeviceId, this);
        }

        public void Dispose()
        {
            RemoveOperation(ref DeviceId, out _);
        }
    }
}
