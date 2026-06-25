using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;

namespace HBluetoothLib.Base.Events.Authentication;

public enum AuthEventType : uint
{
    None = 0,
    Cancelled,
    Pairing,
    ObjectPush,
}

public enum AuthType : uint
{
    None = 0,
    DisplayPinCode,
    DisplayPasskey,
    ConfirmPasskey,
    AuthorizePairing,
    AuthorizeService,
    AuthorizeTransfer,
}

public enum AuthReplyMethod : uint
{
    ReplyNone = 0,
    ReplyConfirm,
    ReplyWithInput,
}

public abstract record AuthenticationEvent(INativeEventHandler Monitor, TimeSpan TimeoutValue)
{
    private static readonly ConcurrentDictionary<uint, AuthenticationEvent> PendingAuthEvents =
        new();

    private static uint _authIdValue;

    private uint Id { get; } = Interlocked.Increment(ref _authIdValue);

    protected abstract AuthEventType EventType { get; }
    protected abstract AuthType AuthType { get; }
    protected abstract AuthReplyMethod Method { get; }

    protected TimeSpan Timeout => TimeoutValue;

    private readonly ManualResetEventSlim _mre = new();
    private ulong _response;

    public bool WaitForResponse()
    {
        using var mre = _mre;

        _ = PendingAuthEvents.TryAdd(Id, this);

        AsyncTaskHelper.RunAndForget(this, static auth => auth.SendRequest());

        if (!_mre.Wait(Timeout))
        {
            _ = PendingAuthEvents.TryRemove(Id, out _);

            AsyncTaskHelper.RunAndForget(this, static auth => auth.SendCancelledRequest());
        }

        return Interlocked.Read(ref _response) == 1;
    }

    public void Cancel()
    {
        try
        {
            _mre?.Set();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    public static unsafe HbError SetResponse(uint id, void* res)
    {
        if (!PendingAuthEvents.TryRemove(id, out var authenticationEvent))
        {
            return UserErrors.AuthIdNotExist;
        }

        if (res == null)
        {
            return UserErrors.InvalidHandle;
        }

        return authenticationEvent.ParseResponse((AuthResponse*)res);
        ;
    }

    protected abstract void SendRequest();

    protected abstract unsafe HbError ProcessResponse(void* response);

    protected unsafe void SendRequestNative<T>(AuthEventType eventType, T request)
        where T : unmanaged, IUnmanagedHandle
    {
        using var scope = Monitor.GetScopedPublisher(ref request);

        scope.Execute(
            (evType: eventType, id: Id),
            static (ev, ref req, ref table) =>
            {
                fixed (T* ptr = &req)
                {
                    var authReq = new AuthRequest<T>() { Id = ev.id, Data = ptr };

                    if (table.AuthEventCb != null)
                    {
                        table.AuthEventCb(ev.evType, &authReq);
                    }
                }
            }
        );
    }

    private unsafe HbError ParseResponse(AuthResponse* res)
    {
        if (res == null)
        {
            Cancel();
            return UserErrors.InvalidHandle;
        }

        var data = res->Data;
        if (data == null)
        {
            Cancel();
            return UserErrors.InvalidHandle;
        }

        var error = ProcessResponse(data);

        _ = Interlocked.Exchange(ref _response, (ulong)(error == HbSuccess.Ok ? 1 : 0));
        Cancel();

        return error;
    }

    private void SendCancelledRequest()
    {
        var response = new RequestCancelled();

        SendRequestNative(AuthEventType.Cancelled, response);
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe ref struct AuthRequest<T>
        where T : unmanaged, IUnmanagedHandle
    {
        public uint Id { get; init; }
        public T* Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly unsafe struct AuthResponse
    {
        public void* Data { get; init; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct RequestCancelled : IUnmanagedHandle
    {
        public void Free() { }

        public void Dispose() => Free();
    }
}
