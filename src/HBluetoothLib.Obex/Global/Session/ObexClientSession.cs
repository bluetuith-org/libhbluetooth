using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Sockets;
using HBluetoothLib.Obex.Headers;
using HBluetoothLib.Obex.Packet;
using Proto.Promises;

namespace HBluetoothLib.Obex.Global.Session;

public record ObexClientSessionProperties : ObexSessionProperties;

public class ObexClientSession<T>(ObexService service, T sessionProperties) : IObexSession
    where T : ObexClientSessionProperties
{
    protected ISocket Socket;
    protected readonly CancellationTokenSource Cts = new();

    protected T Properties => sessionProperties;

    public ObexSessionId SessionId { get; set; }
    public IObexManager Manager { get; set; }
    public IObexSessions Sessions { get; set; }

    public virtual async Promise<HbError> StartAsync()
    {
        (Socket, var error) = Manager.CreateSocket(
            service.GetServiceSocketOptions(SessionId.DeviceId)
        );

        error = Socket != null ? await ConnectAsync() : error;

        if (error != HbSuccess.Ok)
        {
            _ = await StopAsync();
        }

        return error;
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

    private async Promise<HbError> ConnectAsync()
    {
        try
        {
            _ = await Socket.ConnectAsync();

            var packet = new ObexConnectPacket(service);
            packet.WriteToStream(Socket.Writer);
            await Socket.Writer.StoreAsync();

            var response = await ObexPacket.ReadFromStream<ObexConnectPacket>(Socket.Reader);
            if (response.Opcode.Operation != ObexOperation.Success)
            {
                return ObexErrors.OppTargetServiceNotConnected.WithAdditionalInformation(
                    $"Response code: ({response.Opcode})"
                );
            }

            OnConnected(response);

            return HbSuccess.Ok;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return ObexErrors.OppGenericError.WithException(ex);
        }
    }

    protected virtual void OnConnected(ObexPacket connectionResponse) { }

    public virtual void Dispose()
    {
        try
        {
            Cts.Cancel();
            Socket.Dispose();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
        finally
        {
            Sessions.RemoveSession(this);
            GC.SuppressFinalize(this);
        }
    }
}
