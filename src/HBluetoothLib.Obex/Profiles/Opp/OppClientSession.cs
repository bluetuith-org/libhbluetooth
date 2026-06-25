using System.Collections.Concurrent;
using System.Text;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Obex.Global.Session;
using HBluetoothLib.Obex.Headers;
using HBluetoothLib.Obex.Packet;
using Proto.Promises;

namespace HBluetoothLib.Obex.Profiles.Opp;

public sealed record OppClientSessionProperties(INativeEventHandler NativeEventHandler)
    : ObexClientSessionProperties;

public sealed class OppClientSession(OppClientSessionProperties sessionProperties)
    : ObexClientSession<OppClientSessionProperties>(ObjectPush.Id, sessionProperties)
{
    private ObexHeader _connectionIdHeader;
    private ushort _clientPacketSize = ObjectPush.MinimumClientPacketSize;
    private readonly BlockingCollection<OppData> _fileQueue = [];

    private readonly ulong _sessionNumber = ObjectPush.GlobalSessionNumber;

    private ulong TransferNumber => Interlocked.Increment(ref field);

    public override async Promise<HbError> StartAsync()
    {
        var error = await base.StartAsync();
        if (error == HbSuccess.Ok)
        {
            AsyncTaskHelper.RunAndForget(this, static client => client.FilesQueueProcessorAsync());
            Socket.ConnectionStatusEvent += SocketOnConnectionStatusEvent;
        }

        return error;
    }

    private void SocketOnConnectionStatusEvent(bool connected)
    {
        if (!connected)
        {
            Dispose();
        }
    }

    public override Promise<HbError> StopAsync()
    {
        Dispose();
        return Promise.Resolved(HbSuccess.Ok);
    }

    public (OppData, HbError) QueueFileSend(string filepath)
    {
        (var fileTransfer, var error) = GetInfo(filepath);
        if (error == HbSuccess.Ok)
        {
            try
            {
                _fileQueue.Add(fileTransfer);
            }
            catch (Exception e)
            {
                ExceptionLogger.Log(e);
                error = ObexErrors.OppDeviceTransferError.WithException(e);
            }
        }

        return (fileTransfer, error);
    }

    protected override void OnConnected(ObexPacket connectionResponse)
    {
        _connectionIdHeader = connectionResponse.GetHeader(HeaderId.ConnectionId);

        var mtu = Socket.Mtu - ObjectPush.MinimumClientPacketSize;
        if (mtu >= ObjectPush.MinimumClientPacketSize)
        {
            _clientPacketSize = (ushort)mtu;
            return;
        }

        var maxPacketSize =
            (connectionResponse as ObexConnectPacket)!.MaximumPacketLength
            - ObjectPush.MinimumClientPacketSize;
        if (maxPacketSize >= ObjectPush.MinimumClientPacketSize)
        {
            _clientPacketSize = (ushort)maxPacketSize;
            return;
        }

        _clientPacketSize = ObjectPush.MinimumClientPacketSize;
    }

    private (OppData, HbError) GetInfo(string filepath)
    {
        var fileTransfer = new OppData(SessionId.DeviceId, false, _sessionNumber, TransferNumber)
        {
            Name = Path.GetFileName(filepath),
            Status = OppData.TransferStatus.Error,
        };

        try
        {
            var info = new FileInfo(filepath);

            fileTransfer.FileSize = info.Length;
            fileTransfer.Name = info.Name;
            fileTransfer.FileName = info.FullName;
            fileTransfer.Status = OppData.TransferStatus.Queued;
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            return (fileTransfer, ObexErrors.OppDeviceTransferError.WithException(e));
        }

        return (fileTransfer, HbSuccess.Ok);
    }

    private async Promise FilesQueueProcessorAsync()
    {
        try
        {
            foreach (var fileTransfer in _fileQueue.GetConsumingEnumerable(Cts.Token))
            {
                if (Cts.Token.IsCancellationRequested)
                {
                    return;
                }

                if (await SendFileAsync(fileTransfer) is var error && error != HbSuccess.Ok)
                {
                    // Output.Event(error, Token);
                    _ = await StopAsync();

                    return;
                }
            }
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);
            _ = await StopAsync();
        }
    }

    private async Promise<HbError> SendFileAsync(OppData opp)
    {
        var filename = opp.Name;

        var buffer = new byte[_clientPacketSize];
        var bodyHeader = new ObexHeader(HeaderId.Body, buffer);
        var eobHeader = new ObexHeader(HeaderId.EndOfBody, buffer);

        var data = opp with
        {
            Action = EventAction.Updated,
            Status = OppData.TransferStatus.Active,
        };

        var request = new ObexPacket(
            new ObexOpcode(ObexOperation.Put, false),
            _connectionIdHeader!,
            new ObexHeader(HeaderId.Name, filename, true, Encoding.BigEndianUnicode),
            new ObexHeader(HeaderId.Length, (int)opp.FileSize),
            new ObexHeader(HeaderId.Type, MimeTypes.GetMimeType(opp.Name), true, Encoding.ASCII),
            bodyHeader
        );

        var completed = false;
        var packetModified = false;
        var firstPut = true;

        try
        {
            await using FileStream fileStream = new(
                opp.FileName,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                _clientPacketSize,
                true
            );

            int bytesRead;
            var totalRead = 0;

            while ((bytesRead = fileStream.Read(buffer, 0, _clientPacketSize)) > 0)
            {
                totalRead += bytesRead;

                if (totalRead > 0 && !firstPut && !packetModified)
                {
                    request = new ObexPacket(new ObexOpcode(ObexOperation.Put, false), bodyHeader);

                    data.Name = data.FileName = "";
                    packetModified = true;
                }

                if (Cts.IsCancellationRequested)
                {
                    await AbortAsync();

                    return ObexErrors.ObexOperationCancelled;
                }

                if (bytesRead != _clientPacketSize && totalRead == opp.FileSize)
                {
                    eobHeader.Buffer = buffer[..bytesRead];

                    request.Opcode = new ObexOpcode(ObexOperation.Put, true);
                    request.ReplaceHeader(HeaderId.Body, eobHeader);
                }

                request.WriteToStream(Socket.Writer);
                await Socket.Writer.StoreAsync();

                var subResponse = await ObexPacket.ReadFromStream(Socket.Reader);
                switch (subResponse.Opcode.Operation)
                {
                    case ObexOperation.Success:
                        completed = true;
                        break;

                    case ObexOperation.Continue:
                        break;

                    default:
                        throw new ObexException($"Operation code: {subResponse.Opcode.Operation}");
                }

                if (firstPut && data.BytesTransferred == 0)
                {
                    ObjectPush.PublishNativeEvent(
                        Properties.NativeEventHandler,
                        data with
                        {
                            Status = OppData.TransferStatus.Queued,
                            Action = EventAction.Added,
                        }
                    );
                }

                data.BytesTransferred = totalRead;
                ObjectPush.PublishNativeEvent(Properties.NativeEventHandler, data);

                firstPut = false;
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return ObexErrors.OppDeviceTransferError.WithException(ex);
        }
        finally
        {
            data.Status = !completed
                ? OppData.TransferStatus.Error
                : OppData.TransferStatus.Complete;

            ObjectPush.PublishNativeEvent(Properties.NativeEventHandler, data);
            ObjectPush.PublishNativeEvent(
                Properties.NativeEventHandler,
                data with
                {
                    Action = EventAction.Removed,
                }
            );
        }

        return HbSuccess.Ok;
    }

    private async Task AbortAsync()
    {
        if (!Cts.IsCancellationRequested)
        {
            await Cts.CancelAsync();
        }

        try
        {
            var request = new ObexPacket(new ObexOpcode(ObexOperation.Abort, true));
            request.WriteToStream(Socket.Writer);
            await Socket.Writer.StoreAsync();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            //ignore
        }
    }

    public override void Dispose()
    {
        _fileQueue?.CompleteAdding();
        if (Socket != null)
        {
            Socket.ConnectionStatusEvent -= SocketOnConnectionStatusEvent;
        }

        if (!Cts.IsCancellationRequested)
        {
            Cts.Cancel();
        }

        base.Dispose();
    }
}
