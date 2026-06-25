using HBluetoothLib.Base.Models;
using IOBluetooth.Shim;
using ObjCRuntime;

namespace IOBluetooth;

public static class HostControllerExtensions
{
    extension(HostController controller)
    {
        private static int GetPowerState() =>
            IOBluetoothPreferences.IOBluetoothPreferenceGetControllerPowerState();

        private static int GetDiscoverableState() =>
            IOBluetoothPreferences.IOBluetoothPreferenceGetDiscoverableState();

        public static void SetPowerState(int state) =>
            IOBluetoothPreferences.IOBluetoothPreferenceSetControllerPowerState(state);

        public static void SetDiscoverableState(int state) =>
            IOBluetoothPreferences.IOBluetoothPreferenceSetDiscoverableState(state);

        public static bool GetAddress(out BluetoothDeviceAddress addr)
        {
            addr = new BluetoothDeviceAddress();
            var valid = false;

            BluetoothShim.GetHostControllerAddress(ref valid, ref addr);

            return valid;
        }

        public static Guid[] GetLocalServices()
        {
            var services = new List<Guid>();

            var s = IOBluetoothPreferences.IOBluetoothGetLocalServices();
            var ns = Runtime.GetNSObject<NSDictionary>(s);
            if (ns == null)
                return [];

            foreach (var (_, sdpObject) in ns)
            {
                if (SdpParser.GetServiceFromSdpRecord(sdpObject, out var service))
                {
                    services.Add(service);
                }
            }

            return services.ToArray();
        }

        public AdapterData ToAdapterData(BluetoothAddress address, bool isDiscovering)
        {
            var powered = HostController.GetPowerState() > 0;
            var discoverable = HostController.GetDiscoverableState() > 0;
            var name = controller.NameAsString;

            if (address == default)
            {
                HostController.GetAddress(out var addr);
                address = addr.ToManaged();
            }

            var adapterData = new AdapterData()
            {
                Address = address,
                Name = name,

                ServiceUuids = HostController.GetLocalServices(),

                IsPowered = powered,
                IsDiscoverable = discoverable,
                IsPairable = powered,
                IsDiscovering = isDiscovering,
            };

            return adapterData;
        }
    }

    extension(ref AdapterEventData adapterEventData)
    {
        public AdapterData ToAdapterData(ref BluetoothAddress address)
        {
            const int baseDataValue = 4;

            bool? powered =
                adapterEventData.Powered < baseDataValue
                    ? null
                    : (adapterEventData.Powered is >= baseDataValue and > baseDataValue);

            bool? discoverable =
                adapterEventData.Discoverable < baseDataValue
                    ? null
                    : (adapterEventData.Discoverable is >= baseDataValue and > baseDataValue);

            bool? discovering =
                adapterEventData.Discovering < baseDataValue
                    ? null
                    : (adapterEventData.Discovering is >= baseDataValue and > baseDataValue);

            return new AdapterData()
            {
                Address = address,

                IsPowered = powered,
                IsPairable = powered,
                IsDiscoverable = discoverable,
                IsDiscovering = discovering,
            };
        }
    }
}
