using System.Runtime.InteropServices;
using DotNext.Buffers;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;

namespace HBluetoothLib.Base.Models;

[StructLayout(LayoutKind.Auto)]
public readonly record struct AdapterData : IData<AdapterData, AdapterData.Unmanaged>
{
    public BluetoothAddress Address { get; init; }

    public Guid[] ServiceUuids { get; init; }

    public string Name { get; init; }
    public string Alias { get; init; }
    public string UniqueName { get; init; }

    public bool? IsPowered { get; init; }
    public bool? IsDiscoverable { get; init; }
    public bool? IsPairable { get; init; }
    public bool? IsDiscovering { get; init; }

    public unsafe void MarshalTo(Unmanaged* unmanaged)
    {
        var dat = this;
        unmanaged->Marshal(ref dat);
    }

    public Unmanaged ToUnmanaged() => new(this);

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Unmanaged : IData<AdapterData, Unmanaged>.IUnmanaged
    {
        [Flags]
        public enum Attributes : uint
        {
            Powered = 1 << 0,
            Discoverable = 1 << 1,
            Pairable = 1 << 2,
            Discovering = 1 << 3,
        }

        internal BluetoothAddress BdAddr;

        internal Guid* ServiceUuids;
        internal uint ServiceUuidCount;

        internal byte* NamePtr;
        internal byte* AliasPtr;
        internal byte* UniqueNamePtr;

        internal Attributes Properties;
        internal bool IsPowered;
        internal bool IsDiscoverable;
        internal bool IsPairable;
        internal bool IsDiscovering;

        public Unmanaged(AdapterData data) => Marshal(ref data);

        public void Marshal(ref readonly AdapterData adapterData)
        {
            BdAddr = adapterData.Address;

            ServiceUuids = NativeHelper.ModifyServicesUuidList(
                ServiceUuids,
                adapterData.ServiceUuids,
                out ServiceUuidCount
            );

            NamePtr = NativeHelper.ModifyUtf8StringPtr(adapterData.Name, NamePtr);
            AliasPtr = NativeHelper.ModifyUtf8StringPtr(adapterData.Alias, AliasPtr);
            UniqueNamePtr = NativeHelper.ModifyUtf8StringPtr(adapterData.UniqueName, UniqueNamePtr);

            IsPowered.ModifyOptionals(adapterData.IsPowered, Attributes.Powered, ref Properties);
            IsDiscoverable.ModifyOptionals(
                adapterData.IsDiscoverable,
                Attributes.Discoverable,
                ref Properties
            );
            IsPairable.ModifyOptionals(adapterData.IsPairable, Attributes.Pairable, ref Properties);
            IsDiscovering.ModifyOptionals(
                adapterData.IsDiscovering,
                Attributes.Discovering,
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

            if (UniqueNamePtr != null)
            {
                NativeHelper.FreeAndNullPointer(UniqueNamePtr);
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

            sb.WriteLine($"Address: {BdAddr}");

            sb.WriteLine($"Name: {NativeHelper.BytePointerToString(NamePtr)}");
            sb.WriteLine($"Alias: {NativeHelper.BytePointerToString(AliasPtr)}");
            sb.WriteLine($"Unique Name: {NativeHelper.BytePointerToString(UniqueNamePtr)}");

            sb.WriteLine($"Property Flags: {Properties}");
            sb.WriteLine($"IsPowered: {IsPowered}");
            sb.WriteLine($"IsPairable: {IsPairable}");
            sb.WriteLine($"IsDiscoverable: {IsDiscoverable}");
            sb.WriteLine($"IsDiscovering: {IsDiscovering}");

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
