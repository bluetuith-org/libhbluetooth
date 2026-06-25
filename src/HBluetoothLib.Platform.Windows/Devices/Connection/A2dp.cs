using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Platform.Windows.WinRT;
using Windows.Devices.Bluetooth;
using Windows.Media.Audio;

namespace HBluetoothLib.Platform.Windows.Devices.Connection;

internal static class A2dp
{
    internal static bool StartSession(BluetoothDevice device, out HbError error)
    {
        error = HbSuccess.Ok;

        try
        {
            if (
                !AqsBuilder.CreateForDeviceIdFromSelector(
                    device,
                    AudioPlaybackConnection.GetDeviceSelector(),
                    out var audioDeviceId
                )
            )
            {
                error = DeviceErrors.NotFound;
                return false;
            }

            var audio = AudioPlaybackConnection.TryCreateFromId(audioDeviceId);
            if (audio.State == AudioPlaybackConnectionState.Opened)
            {
                error = DeviceErrors.AlreadyConnected;
                return false;
            }

            audio.Start();

            var openResult = audio.Open();
            if (openResult.Status != AudioPlaybackConnectionOpenResultStatus.Success)
            {
                error = DeviceErrors.NotConnected.WithAdditionalInformation(
                    $"Could not open A2DP connection, result was {openResult.Status}"
                );
                return false;
            }

            AsyncTaskHelper.RunAndForget(
                audio,
                static (audioSession) =>
                {
                    try
                    {
                        using var _ = audioSession;
                        using var device = BluetoothDevice
                            .FromIdAsync(audioSession.DeviceId)
                            .RunSync();

                        if (device.ConnectionStatus == BluetoothConnectionStatus.Disconnected)
                        {
                            return;
                        }

                        using var scopedPromise = device.CreateScopedPromise();
                        device.ConnectionStatusChanged += Device_ConnectionStatusChanged;

                        scopedPromise.Deferred.Promise.Wait();
                        device.ConnectionStatusChanged -= Device_ConnectionStatusChanged;
                    }
                    catch (Exception ex)
                    {
                        ExceptionLogger.Log(ex);
                    }
                }
            );

            return true;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            error = DeviceErrors.NotConnected.WithException(ex);

            return false;
        }
    }

    private static void Device_ConnectionStatusChanged(BluetoothDevice sender, object args)
    {
        if (
            sender.ConnectionStatus == BluetoothConnectionStatus.Disconnected
            && sender.GetScopedPromise(out var deferred)
        )
        {
            deferred.Resolve();
        }
    }
}
