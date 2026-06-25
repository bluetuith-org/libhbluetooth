using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.PnP;
using Nefarius.Utilities.Bluetooth;
using Nefarius.Utilities.DeviceManagement.PnP;

namespace HBluetoothLib.Platform.Windows.Devices.Connection;

internal static class PnPDeviceStates
{
    internal static bool Toggle(scoped ref DeviceId deviceId, string deviceAepId, out HbError error)
    {
        error = HbSuccess.Ok;

        try
        {
            var pnpDevices = new List<PnPDevice>(10);

            var services = DeviceStatic.GetServices(ref deviceId);
            if (services == null)
            {
                error = DeviceErrors.ServicesNotFound;
                return false;
            }

            foreach (var service in services)
            {
                var instances = 0;
                while (
                    Devcon.FindByInterfaceGuid(
                        service,
                        out var pnpDevice,
                        instances++,
                        HostRadio.IsOperable
                    )
                )
                {
                    var aepId = pnpDevice.GetPropertyValue(PnPInformation.Device.AepId);
                    if (!string.IsNullOrEmpty(aepId) && deviceAepId == aepId)
                    {
                        pnpDevices.Add(pnpDevice);
                    }
                }
            }

            foreach (var pnpDevice in pnpDevices)
            {
                pnpDevice.Disable();
            }

            foreach (var pnpDevice in pnpDevices)
            {
                pnpDevice.Enable();
            }

            return true;
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            error = DeviceErrors.NotConnected.WithException(e);

            return false;
        }
    }
}
