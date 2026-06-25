using System.Collections.Concurrent;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.WinRT;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace HBluetoothLib.Platform.Windows.Devices.Pairing;

internal sealed partial record Pair(
    INativeEventHandler Monitor,
    BluetoothDevice Device,
    TimeSpan Timeout
)
{
    private static readonly ConcurrentDictionary<
        DeviceId,
        NativePairingAuthEvent
    > PairingOperations = new();

    internal HbError Start()
    {
        if (PairingOperations.ContainsKey(Device.GetDeviceId()))
        {
            return LibraryErrors.OperationInProgress;
        }

        try
        {
            Device.DeviceInformation.Pairing.Custom.PairingRequested += PairingRequestEventHandler;
            var pairedStatus = Device
                .DeviceInformation.Pairing.Custom.PairAsync(
                    DevicePairingKinds.DisplayPin
                        | DevicePairingKinds.ConfirmPinMatch
                        | DevicePairingKinds.ConfirmOnly
                )
                .RunSync();
            Device.DeviceInformation.Pairing.Custom.PairingRequested -= PairingRequestEventHandler;

            if (pairedStatus.Status != DevicePairingResultStatus.Paired)
            {
                return DeviceErrors.NotPaired.WithAdditionalInformation(
                    $"Pairing status was {pairedStatus.Status}"
                );
            }

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return DeviceErrors.NotPaired.WithException(ex);
        }
    }

    internal static HbError Stop(scoped ref DeviceId deviceId)
    {
        if (!PairingOperations.TryRemove(deviceId, out var pairingAuthEvent))
        {
            return UserErrors.InvalidAddress.WithAdditionalInformation(
                "No such device was being paired"
            );
        }

        pairingAuthEvent.Cancel();

        return HbSuccess.Ok;
    }

    private void PairingRequestEventHandler(
        DeviceInformationCustomPairing sender,
        DevicePairingRequestedEventArgs args
    )
    {
        switch (args.PairingKind)
        {
            case DevicePairingKinds.DisplayPin:
            case DevicePairingKinds.ConfirmOnly:
            case DevicePairingKinds.ConfirmPinMatch:
                var deferral = args.GetDeferral();

                _ = DeviceStatic.ParseAepId(args.DeviceInformation.Id, out var deviceId);

                using (
                    var pairingEvent = new NativePairingAuthEvent(
                        Monitor,
                        deviceId,
                        args.PairingKind,
                        args.Pin,
                        Timeout
                    )
                )
                {
                    if (pairingEvent.WaitForResponse())
                    {
                        args.Accept();
                    }
                }

                deferral.Complete();
                break;

            default:
                args.Accept();
                break;
        }
    }

    private static void AddOperation(scoped ref DeviceId id, NativePairingAuthEvent authEvent) =>
        PairingOperations.TryAdd(id, authEvent);

    private static bool RemoveOperation(
        scoped ref DeviceId id,
        out NativePairingAuthEvent authEvent
    ) => PairingOperations.TryRemove(id, out authEvent);

    private sealed partial record NativePairingAuthEvent : PairingAuthEvent, IDisposable
    {
        private readonly DevicePairingKinds _devicePairingKinds;

        protected override uint Passkey { get; }

        protected override string PinCode { get; }

        protected override AuthType AuthType =>
            _devicePairingKinds switch
            {
                DevicePairingKinds.DisplayPin => AuthType.DisplayPinCode,
                DevicePairingKinds.ConfirmOnly => AuthType.AuthorizePairing,
                DevicePairingKinds.ConfirmPinMatch => AuthType.ConfirmPasskey,
                _ => AuthType.None,
            };

        protected override AuthReplyMethod Method =>
            _devicePairingKinds switch
            {
                DevicePairingKinds.DisplayPin => AuthReplyMethod.ReplyNone,
                DevicePairingKinds.ProvidePin => AuthReplyMethod.ReplyNone,
                _ => AuthReplyMethod.ReplyConfirm,
            };

        public NativePairingAuthEvent(
            INativeEventHandler monitor,
            DeviceId deviceId,
            DevicePairingKinds devicePairingKinds,
            string pin,
            TimeSpan timeout
        )
            : base(monitor, deviceId, timeout)
        {
            _devicePairingKinds = devicePairingKinds;

            switch (devicePairingKinds)
            {
                case DevicePairingKinds.DisplayPin:
                    PinCode = pin;
                    break;

                default:
                    Passkey = Convert.ToUInt32(pin);
                    break;
            }

            AddOperation(ref deviceId, this);
        }

        public void Dispose() => RemoveOperation(ref DeviceId, out _);
    }
}
