using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Obex.Packet;
using Proto.Promises;

namespace HBluetoothLib.Obex.Global.Session;

public record ObexServerSessionProperties : ObexSessionProperties;

public class ObexServerSession<TSubServer, TProperties>(
    ObexService service,
    TProperties sessionProperties
) : IObexSession
    where TSubServer : ObexSubServerSession<TProperties>, new()
    where TProperties : ObexServerSessionProperties
{
    private ISocketListener _listener;

    public ObexSessionId SessionId { get; set; }
    public IObexManager Manager { get; set; }
    public IObexSessions Sessions { get; set; }

    public async Promise<HbError> StartAsync()
    {
        (_listener, var error) = Manager.CreateSocketListener(
            service.GetServiceSocketListenerOptions()
        );

        try
        {
            error = _listener != null ? await _listener.StartAdvertisingAsync() : error;
        }
        finally
        {
            if (_listener != null && error == HbSuccess.Ok)
            {
                _listener.OnConnected += OnConnected;
            }
        }

        return error;
    }

    public virtual Promise<HbError> StopAsync()
    {
        Dispose();
        return Promise.Resolved(HbSuccess.Ok);
    }

    public virtual Promise<HbError> CancelTransferAsync() => Promise.Resolved(HbSuccess.Ok);

    private void OnConnected(ISocket socket) =>
        AsyncTaskHelper.RunAndForget(
            (props: sessionProperties, sock: socket, sessions: Sessions),
            static async p =>
            {
                var subServer = new TSubServer();
                subServer.Initialize(p.sock, p.props);

                try
                {
                    _ = await p.sessions.StartAsyncByAddress(
                        ObexSessionId.CreateFromDeviceId(p.sock.Id),
                        subServer
                    );
                }
                catch (Exception e)
                {
                    ExceptionLogger.Log(e);
                    subServer.Dispose();
                }
            }
        );

    public void Dispose()
    {
        try
        {
            _listener.OnConnected -= OnConnected;
            _listener.Dispose();

            foreach (var session in Sessions.EnumerateSessions<TSubServer>())
            {
                _ = session.StopAsync().WaitForResultNoThrow();
            }
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
        }
        finally
        {
            Sessions.RemoveSession(this);

            GC.SuppressFinalize(this);
        }
    }
}

public class ObexSubServerSession<T> : IObexSession
    where T : ObexServerSessionProperties
{
    protected T Properties;
    protected ISocket Socket;
    protected readonly CancellationTokenSource Cts = new();

    public ObexSessionId SessionId { get; set; }
    public IObexManager Manager { get; set; }
    public IObexSessions Sessions { get; set; }

    public virtual async Promise<HbError> StartAsync()
    {
        await ValueTask.CompletedTask;

        var canSubscribe = Socket.CanSubscribeToEvents;
        if (canSubscribe)
        {
            Socket.ConnectionStatusEvent += OnConnectionStateChanged;
        }

        return canSubscribe
            ? HbSuccess.Ok
            : DeviceErrors.NotFound.WithAdditionalInformation(
                "The device was not found before starting an Object Push session"
            );
    }

    public virtual Promise<HbError> StopAsync()
    {
        Dispose();
        return Promise.Resolved(HbSuccess.Ok);
    }

    public virtual async Promise<HbError> CancelTransferAsync()
    {
        await Cts.CancelAsync();

        return HbSuccess.Ok;
    }

    private void OnConnectionStateChanged(bool connected)
    {
        if (!connected)
        {
            Dispose();
        }
    }

    public void Initialize(ISocket socket, T properties)
    {
        Socket = socket;
        Properties = properties;
    }

    public virtual void Dispose()
    {
        Socket.ConnectionStatusEvent -= OnConnectionStateChanged;

        Cts.Dispose();
        Socket.Dispose();

        Sessions.RemoveSession(this);

        GC.SuppressFinalize(this);
    }
}
