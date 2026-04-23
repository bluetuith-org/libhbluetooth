using System.Globalization;
using System.Runtime.CompilerServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Platform.Windows.Adapters;
using HBluetoothLib.Platform.Windows.PnP;
using HBluetoothLib.Platform.Windows.WinRT;
using Microsoft.Win32;
using Nefarius.Utilities.Bluetooth;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Win32;
using Windows.Win32.Devices.Bluetooth;

namespace HBluetoothLib.Platform.Windows.Devices;

internal static class DeviceStatic
{
    internal static bool CheckDeviceExists(
        scoped ref DeviceId deviceId,
        out ulong deviceAddress,
        out HbError error
    )
    {
        error = HbSuccess.Ok;

        var adapterAddress = deviceId.AdapterAddress.Value;
        deviceAddress = deviceId.DeviceAddress.Value;

        if (!HostRadio.GetAddress(out var adapterAddr) || adapterAddress != adapterAddr)
        {
            error = UserErrors.InvalidAddress.WithAdditionalInformation("Invalid adapter address");
            return false;
        }

        BLUETOOTH_DEVICE_SEARCH_PARAMS searchParams = new()
        {
            dwSize = (uint)Unsafe.SizeOf<BLUETOOTH_DEVICE_SEARCH_PARAMS>(),
            fReturnAuthenticated = true,
            fReturnConnected = true,
            fReturnRemembered = true,
            fReturnUnknown = true,
        };

        var deviceInfo = new BLUETOOTH_DEVICE_INFO
        {
            dwSize = (uint)Unsafe.SizeOf<BLUETOOTH_DEVICE_INFO>(),
        };

        using var hFind = PInvoke.BluetoothFindFirstDevice(searchParams, ref deviceInfo);

        if (hFind.IsInvalid)
        {
            error = AdapterErrors.NotFound.WithAdditionalInformation(
                "Could not enumerate adapters"
            );
            return false;
        }

        do
        {
            if (deviceInfo.Address.Anonymous.ullLong == deviceAddress)
            {
                return true;
            }
        } while (PInvoke.BluetoothFindNextDevice(hFind, ref deviceInfo));

        error = UserErrors.InvalidAddress;
        return false;
    }

    internal static bool GetCachedDevice(
        scoped ref DeviceId deviceId,
        out DeviceData deviceData,
        out HbError error,
        bool appendServices,
        bool isLe = false
    )
    {
        deviceData = default;
        error = HbSuccess.Ok;

        var aqs = AqsBuilder.CreateForBluetoothDevice(ref deviceId, isLe);

        var deviceEnum = EnumerateDeviceInformation(aqs);
        if (deviceEnum.Count == 0)
        {
            error = DeviceErrors.NotFound;
            return false;
        }

        return DeviceData.FromDeviceInformation(
            deviceEnum[0],
            appendServices,
            out deviceData,
            out error
        );
    }

    internal static IReadOnlyList<DeviceInformation> GetPairedDevices()
    {
        try
        {
            return EnumerateDeviceInformation(
                BluetoothDevice.GetDeviceSelectorFromPairingState(true)
            );
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return null;
        }
    }

    internal static IReadOnlyList<DeviceInformation> EnumerateDeviceInformation(string aqs)
    {
        var deviceEnum = DeviceInformation
            .FindAllAsync(
                aqs,
                new List<string>()
                {
                    "System.ItemNameDisplay",
                    "System.Devices.Aep.AepId",
                    "System.Devices.Aep.IsConnected",
                    "System.Devices.Aep.IsPaired",
                    "System.Devices.Aep.SignalStrength",
                    "System.Devices.Aep.Bluetooth.Cod.Major",
                    "System.Devices.Aep.Bluetooth.Cod.Minor",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Audio",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Capturing",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Information",
                    "System.Devices.Aep.Bluetooth.Cod.Services.LimitedDiscovery",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Networking",
                    "System.Devices.Aep.Bluetooth.Cod.Services.ObjectXfer",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Positioning",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Rendering",
                    "System.Devices.Aep.Bluetooth.Cod.Services.Telephony",
                },
                DeviceInformationKind.AssociationEndpointContainer
            )
            .RunSync();

        IReadOnlyList<DeviceInformation> listEnum = deviceEnum;
        return listEnum;
    }

    internal static Guid[] GetServices(scoped ref DeviceId deviceId)
    {
        try
        {
            var servicesRegpath = PnPInformation.Device.ServicesRegistryPath(deviceId);
            var uuids = new List<Guid>(10);

            using var key = Registry.LocalMachine.OpenSubKey(servicesRegpath, false);

            foreach (var services in key?.GetSubKeyNames() ?? [])
            {
                uuids.Add(Guid.Parse(services));
            }

            return [.. uuids];
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return [];
        }
    }

    internal static unsafe bool ParseAepId(string aepId, out DeviceId deviceId)
    {
        deviceId = default;

        try
        {
            const string aepPrefixClassic = "Bluetooth#Bluetooth";
            const string aepPrefixLe = "BluetoothLE#BluetoothLE";

            var length = aepPrefixClassic.Length;
            if (aepId.AsSpan().StartsWith(aepPrefixLe))
            {
                length = aepPrefixLe.Length;
            }

            var prefixSplitSpan = aepId.AsSpan(length);
            var rangeEnumerator = prefixSplitSpan.Split('-');

            var iter = 0;
            (ulong adapterAddress, ulong deviceAddress) = (default, default);

            const int addrStringLength = 12;
            const int splitCharLength = 2;

            Span<char> span = stackalloc char[addrStringLength];

            foreach (var range in rangeEnumerator)
            {
                var addrSpan = prefixSplitSpan[range];
                var addrCharRangeEnumerator = addrSpan.Split(':');

                var addrIndexIter = 0;
                foreach (var addrCharRange in addrCharRangeEnumerator)
                {
                    var charSpan = addrSpan[addrCharRange];

                    charSpan.CopyTo(span.Slice(addrIndexIter, splitCharLength));
                    addrIndexIter += splitCharLength;
                }

                switch (iter)
                {
                    case 0:
                        if (
                            !ulong.TryParse(
                                span,
                                NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture,
                                out adapterAddress
                            )
                        )
                        {
                            return false;
                        }

                        break;

                    case > 0:
                        if (
                            !ulong.TryParse(
                                span,
                                NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture,
                                out deviceAddress
                            )
                        )
                        {
                            return false;
                        }

                        break;
                }

                iter++;
            }

            if (iter != splitCharLength)
            {
                return false;
            }

            return DeviceId.FromValues(deviceAddress, adapterAddress, out deviceId);
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return false;
        }
    }
}
