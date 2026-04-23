using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DotNext.Buffers;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;

namespace HBluetoothLib.Base.Models;

[StructLayout(LayoutKind.Sequential)]
public record struct DeviceId
{
    public BluetoothAddress DeviceAddress;
    public BluetoothAddress AdapterAddress;

    public bool IsValid => DeviceAddress.IsValid && AdapterAddress.IsValid;

    public static bool FromValues(ulong deviceAddress, ulong adapterAddress, out DeviceId deviceId)
    {
        deviceId = new DeviceId();

        return deviceId.ConvertValues(deviceAddress, adapterAddress);
    }

    public bool ConvertValues(ulong deviceAddress, ulong adapterAddress) =>
        DeviceAddress.ConvertValueToAddress(deviceAddress)
        && AdapterAddress.ConvertValueToAddress(adapterAddress);

    public static unsafe ref DeviceId GetReference(DeviceId* id) => ref Unsafe.AsRef<DeviceId>(id);

    public void AppendToBuffer(ref BufferWriterSlim<char> sb, string sep = "-")
    {
        AdapterAddress.AppendToBuffer(ref sb);
        sb.Write(sep);
        DeviceAddress.AppendToBuffer(ref sb);
    }

    public override string ToString() => $"A: ({AdapterAddress}) -> D: ({DeviceAddress})";
}

[StructLayout(LayoutKind.Auto)]
public readonly record struct DeviceData : IData<DeviceData, DeviceData.Unmanaged>
{
    public DeviceId DeviceId { get; init; }

    public Guid[] ServiceUuids { get; init; }

    public string Name { get; init; }
    public string Alias { get; init; }

    public uint DeviceClass { get; init; }
    public bool IsLegacyPairing { get; init; }

    public bool? IsConnected { get; init; }
    public bool? IsPaired { get; init; }
    public short? Rssi { get; init; }
    public uint? BatteryPercentage { get; init; }

    public DeviceData(BluetoothAddress deviceAddress, BluetoothAddress adapterAddress) =>
        DeviceId = new DeviceId()
        {
            AdapterAddress = adapterAddress,
            DeviceAddress = deviceAddress,
        };

    public unsafe void MarshalTo(Unmanaged* data)
    {
        var dat = this;
        data->Marshal(ref dat);
    }

    public Unmanaged ToUnmanaged() => new(this);

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Unmanaged : IData<DeviceData, Unmanaged>.IUnmanaged
    {
        [Flags]
        public enum Attributes : uint
        {
            Connected = 1 << 0,
            Paired = 1 << 1,
            Rssi = 1 << 2,
            BatteryPercentage = 1 << 3,
        }

        public DeviceId Id;

        internal Guid* ServiceUuids;
        internal uint ServiceUuidCount;

        internal byte* NamePtr;
        internal byte* AliasPtr;

        internal uint DeviceClass;
        internal bool IsLegacyPairing;

        internal Attributes Properties;
        public bool IsConnected;
        public bool IsPaired;
        public short Rssi;
        public uint BatteryPercentage;

        public Unmanaged(DeviceData deviceData) => Marshal(ref deviceData);

        public void Marshal(ref readonly DeviceData deviceData)
        {
            Id = deviceData.DeviceId;

            ServiceUuids = NativeHelper.ModifyServicesUuidList(
                ServiceUuids,
                deviceData.ServiceUuids,
                out ServiceUuidCount
            );

            NamePtr = NativeHelper.ModifyUtf8StringPtr(deviceData.Name, NamePtr);
            AliasPtr = NativeHelper.ModifyUtf8StringPtr(deviceData.Alias, AliasPtr);

            DeviceClass = deviceData.DeviceClass;
            IsLegacyPairing = deviceData.IsLegacyPairing;

            IsConnected.ModifyOptionals(
                deviceData.IsConnected,
                Attributes.Connected,
                ref Properties
            );
            IsPaired.ModifyOptionals(deviceData.IsPaired, Attributes.Paired, ref Properties);
            Rssi.ModifyOptionals(deviceData.Rssi, Attributes.Rssi, ref Properties);
            BatteryPercentage.ModifyOptionals(
                deviceData.BatteryPercentage,
                Attributes.BatteryPercentage,
                ref Properties
            );
        }

        public void Free()
        {
            if (NamePtr != null)
            {
                NativeHelper.FreeAndNullPointer(NamePtr);
            }

            if (AliasPtr != null)
            {
                NativeHelper.FreeAndNullPointer(AliasPtr);
            }

            if (ServiceUuids != null)
            {
                NativeHelper.FreeAndNullPointer(ServiceUuids);
            }
        }

        public override string ToString() => PrintInformation();

        public void Dispose() => Free();

        public string PrintInformation()
        {
            using var buf = ScopedValue<BufferWriterSlim<char>>.Create(
                new BufferWriterSlim<char>()
            );

            var sb = buf.ValueRef;

            sb.WriteLine();

            sb.WriteLine($"DeviceId: {Id}");

            sb.WriteLine($"Name: {NativeHelper.BytePointerToString(NamePtr)}");
            sb.WriteLine($"Alias: {NativeHelper.BytePointerToString(AliasPtr)}");

            sb.WriteLine($"Property Flags: {Properties}");
            sb.WriteLine($"Connected: {IsConnected}");
            sb.WriteLine($"Paired: {IsPaired}");
            sb.WriteLine($"Rssi: {Rssi}");
            sb.WriteLine($"Battery: {BatteryPercentage}");

            if (ServiceUuidCount != 0)
            {
                sb.WriteLine("Services: {");
                for (var i = 0; i < ServiceUuidCount; i++)
                {
                    sb.WriteLine(ServiceUuids[i].ToString());
                }
                sb.WriteLine("}");
            }

            return sb.ToString();
        }
    }
}
