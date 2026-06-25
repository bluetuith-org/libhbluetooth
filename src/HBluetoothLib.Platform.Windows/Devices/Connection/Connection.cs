using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.Adapters;
using Windows.Devices.Bluetooth;

namespace HBluetoothLib.Platform.Windows.Devices.Connection;

internal static class ConnectionMethods
{
    private static readonly List<Guid> AppSupportedProfiles = new()
    {
        new Guid(0x0000110A, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB), // AudioSource
        new Guid(0x0000110B, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB), // AudioSink
        new Guid(0x0000111E, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB), // HandsFree
        new Guid(0x00001108, 0x0000, 0x1000, 0x80, 0x00, 0x00, 0x80, 0x5F, 0x9B, 0x34, 0xFB), // Headset
    };

    internal static bool Connect(
        scoped ref DeviceId deviceId,
        BluetoothDevice device,
        out HbError error
    )
    {
        try
        {
            if (
                !AdapterSupportsProfiles(AppSupportedProfiles, out var adapterProfiles, out error)
                || !DeviceSupportsProfiles(
                    ref deviceId,
                    device,
                    AppSupportedProfiles,
                    out var deviceProfiles,
                    out error
                )
            )
            {
                return false;
            }

            return TryConnectionMethods(
                ref deviceId,
                device,
                adapterProfiles.Intersect(deviceProfiles).ToList(),
                out error
            );
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            error = DeviceErrors.NotConnected.WithException(ex);

            return false;
        }
    }

    private static bool TryConnectionMethods(
        scoped ref DeviceId deviceId,
        BluetoothDevice device,
        in IReadOnlyList<Guid> profiles,
        out HbError error
    )
    {
        error = HbSuccess.Ok;

        try
        {
            using var scopedPromise = device.CreateScopedPromise();
            device.ConnectionStatusChanged += Device_ConnectionStatusChanged;

            if (profiles.Contains(AppSupportedProfiles[0]) && A2dp.StartSession(device, out error))
            {
                goto FinishConnection;
            }

            if (profiles.Count > 0 && AudioEndpoints.Connect(device.DeviceInformation, out error))
            {
                goto FinishConnection;
            }

            _ = PnPDeviceStates.Toggle(ref deviceId, device.DeviceId, out error);

            FinishConnection:
            if (error != HbSuccess.Ok)
            {
                return false;
            }

            if (!scopedPromise.Deferred.Promise.TryWaitNoThrow(TimeSpan.FromSeconds(6), out _))
            {
                error = DeviceErrors.NotConnected.WithAdditionalInformation(
                    "Timed out while trying to connect to the device"
                );
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            error = LibraryErrors.UnknownError.WithException(ex);

            return false;
        }
        finally
        {
            device.ConnectionStatusChanged -= Device_ConnectionStatusChanged;
        }
    }

    private static void Device_ConnectionStatusChanged(BluetoothDevice sender, object args)
    {
        if (
            sender.ConnectionStatus == BluetoothConnectionStatus.Connected
            && sender.GetScopedPromise(out var deferred)
        )
        {
            deferred.Resolve();
        }
    }

    private static bool DeviceSupportsProfiles(
        scoped ref DeviceId deviceId,
        BluetoothDevice device,
        in IReadOnlyList<Guid> profiles,
        out IEnumerable<Guid> deviceProfiles,
        out HbError error
    )
    {
        error = HbSuccess.Ok;
        deviceProfiles = null;

        if (device == null)
        {
            error = DeviceErrors.NotFound;
            return false;
        }

        if (device.ConnectionStatus == BluetoothConnectionStatus.Connected)
        {
            error = DeviceErrors.AlreadyConnected;
            return false;
        }

        var services = DeviceStatic.GetServices(ref deviceId);
        if (services == null || services.Length == 0)
        {
            error = DeviceErrors.ServicesNotFound;
            return false;
        }

        var supportedProfiles = services.Intersect(profiles);
        if (!supportedProfiles.Any())
        {
            error = DeviceErrors.ServicesNotSupported;
            return false;
        }

        deviceProfiles = supportedProfiles;

        return true;
    }

    private static bool AdapterSupportsProfiles(
        in IReadOnlyList<Guid> profiles,
        out IEnumerable<Guid> adapterProfiles,
        out HbError error
    )
    {
        adapterProfiles = null;
        error = HbSuccess.Ok;

        var serviceUuids = AdapterStatic.GetServices();
        if (serviceUuids == null || serviceUuids.Length == 0)
        {
            error = AdapterErrors.ServicesNotFound;
            return false;
        }

        var supportedProfiles = serviceUuids.Intersect(profiles);
        if (!supportedProfiles.Any())
        {
            error = AdapterErrors.ServicesNotSupported;
            return false;
        }

        adapterProfiles = supportedProfiles;

        return true;
    }
}
