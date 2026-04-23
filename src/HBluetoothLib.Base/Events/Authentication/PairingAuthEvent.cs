using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;

namespace HBluetoothLib.Base.Events.Authentication;

public abstract record PairingAuthEvent : AuthenticationEvent
{
    protected DeviceId DeviceId;

    protected abstract uint Passkey { get; }
    protected abstract string PinCode { get; }

    protected override AuthEventType EventType => AuthEventType.Pairing;

    protected PairingAuthEvent(INativeEventHandler monitor, DeviceId deviceId, TimeSpan timeout)
        : base(monitor, timeout) => DeviceId = deviceId;

    protected override void SendRequest()
    {
        var req = new RequestUnmanaged
        {
            AuthEvent = AuthType,
            ReplyMethod = Method,
            Timeout = (uint)Timeout.TotalMilliseconds,
            DeviceId = DeviceId,
            Passkey = Passkey,
            PinCode = PinData.Create(PinCode),
        };

        SendRequestNative(EventType, req);
    }

    protected override unsafe HbError ProcessResponse(void* response)
    {
        var resp = (ResponseUnmanaged*)response;

        try
        {
            if (resp->Validate(Passkey, PinCode))
            {
                return HbSuccess.Ok;
            }

            return LibraryErrors.NotAuthorized;
        }
        finally
        {
            resp->Free();
        }
    }

    private const int MaxPinLength = 16;

    [InlineArray(MaxPinLength)]
    private struct PinData : IEquatable<PinData>
    {
        public byte _value;

        public static PinData Create(string pin)
        {
            var data = new PinData();
            _ = Encoding.ASCII.TryGetBytes(pin, data, out _);

            return data;
        }

        public override bool Equals(object obj) => obj is PinData other && Equals(other);

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            var span = this;

            foreach (var value in span)
            {
                hashCode.Add(value);
            }

            return hashCode.ToHashCode();
        }

        public bool Equals(PinData other)
        {
            Span<byte> span = this;
            Span<byte> otherSpan = other;

            return span.SequenceEqual(otherSpan);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private record struct RequestUnmanaged : IUnmanagedHandle
    {
        internal AuthType AuthEvent { get; set; }
        internal AuthReplyMethod ReplyMethod { get; set; }
        internal uint Timeout { get; set; }

        internal DeviceId DeviceId { get; set; }
        internal uint Passkey { get; set; }
        internal PinData PinCode { get; set; }

        public void Free() { }

        public void Dispose() => Free();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ResponseUnmanaged : IUnmanagedHandle
    {
        internal uint Passkey { get; set; }
        internal PinData PinCode { get; set; }

        public bool Validate(uint passkey, string pin)
        {
            if (passkey != Passkey)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(pin))
            {
                var span = PinCode;
                Span<byte> ch = span;

                Span<byte> pinChars = stackalloc byte[MaxPinLength];
                if (
                    !Encoding.ASCII.TryGetBytes(pin, pinChars, out _) || !ch.SequenceEqual(pinChars)
                )
                {
                    return false;
                }
            }

            return true;
        }

        public void Free() { }

        public void Dispose() => Free();
    }
}
