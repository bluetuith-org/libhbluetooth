using HBluetoothLib.Base.Generic;
using HBluetoothLib.Platform.Windows.PnP;
using Microsoft.Win32;

namespace HBluetoothLib.Platform.Windows.Adapters;

internal static class AdapterStatic
{
    internal static Guid[] GetServices()
    {
        var services = new List<Guid>();

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                PnPInformation.Adapter.ServicesRegistryPath,
                false
            );
            foreach (var serviceUuid in key?.GetSubKeyNames() ?? [])
            {
                services.Add(Guid.Parse(serviceUuid));
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }

        return [.. services];
    }
}
