using System.Runtime.InteropServices;
using DotNext.Buffers;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Obex.Profiles.Opp;

[StructLayout(LayoutKind.Auto)]
public record OppData(DeviceId Id, bool Receiving, ulong SessionNumber, ulong TransferNumber)
    : IData<OppData, OppData.Unmanaged>
{
    public enum TransferStatus : uint
    {
        None = 0,
        Queued,
        Active,
        Suspended,
        Complete,
        Error,
    }

    public EventAction Action { get; set; }

    public DeviceId Id { get; } = Id;

    public string Name { get; set; }

    public string FileName { get; set; }

    public bool Receiving { get; } = Receiving;

    public long FileSize { get; set; }

    public TransferStatus Status { get; set; }

    public long BytesTransferred { get; set; }

    public ulong TransferId { get; } = TransferNumber;

    public ulong SessionId { get; } = SessionNumber;

    public unsafe void MarshalTo(Unmanaged* unmanaged)
    {
        var dat = this;
        unmanaged->Marshal(ref dat);
    }

    public Unmanaged ToUnmanaged() => new(this);

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Unmanaged : IData<OppData, Unmanaged>.IUnmanaged
    {
        internal DeviceId Id { get; set; }

        internal byte* NamePtr { get; set; }

        internal byte* FileNamePtr { get; set; }

        internal bool Receiving { get; set; }

        internal long FileSize { get; set; }

        internal TransferStatus Status { get; set; }

        internal long BytesTransferred { get; set; }

        internal ulong SessionId { get; set; }

        internal ulong TransferId { get; set; }

        public Unmanaged(OppData data) => Marshal(ref data);

        public void Marshal(ref readonly OppData oppData)
        {
            Id = oppData.Id;

            NamePtr = NativeHelper.ModifyUtf8StringPtr(oppData.Name, NamePtr);
            FileNamePtr = NativeHelper.ModifyUtf8StringPtr(oppData.FileName, FileNamePtr);

            Receiving = oppData.Receiving;
            FileSize = oppData.FileSize;

            Status = oppData.Status;
            BytesTransferred = oppData.BytesTransferred;
            TransferId = oppData.TransferId;
            SessionId = oppData.SessionId;
        }

        public void Free()
        {
            if (NamePtr != null)
            {
                NativeHelper.FreeAndNullPointer(NamePtr);
            }

            if (FileNamePtr != null)
            {
                NativeHelper.FreeAndNullPointer(FileNamePtr);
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
            sb.WriteLine($"Filename: {NativeHelper.BytePointerToString(FileNamePtr)}");

            sb.WriteLine($"Receiving: {Receiving}");
            sb.WriteLine($"Status: {Status}");
            sb.WriteLine($"Transferred/FileSize: {BytesTransferred}/{FileSize}");
            sb.WriteLine($"SessionId/TransferId: {SessionId}/{TransferId}");

            return sb.ToString();
        }
    }
}
