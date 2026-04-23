using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Obex.Global.Session;
using HBluetoothLib.Obex.Headers;
using HBluetoothLib.Obex.Packet;
using Proto.Promises;

namespace HBluetoothLib.Obex.Profiles.Opp;

public sealed record OppServerSessionProperties : ObexServerSessionProperties
{
    public readonly string DestinationDirectory = "";
    private readonly INativeEventHandler _monitor;

    public INativeEventHandler EventHandler => _monitor;

    public OppServerSessionProperties(INativeEventHandler monitor, string destinationDirectory)
    {
        _monitor = monitor;
        DestinationDirectory = Directory.Exists(destinationDirectory)
            ? destinationDirectory
            : Path.GetTempPath();
    }

    public bool AuthFunc(OppData data)
    {
        var authEvent = new OppAuthEvent(data, _monitor, TimeSpan.FromSeconds(10));
        return authEvent.WaitForResponse();
    }
}

public sealed class OppServerSession(OppServerSessionProperties sessionProperties)
    : ObexServerSession<OppSubServerSession, OppServerSessionProperties>(
        ObjectPush.Id,
        sessionProperties
    );

public sealed class OppSubServerSession : ObexSubServerSession<OppServerSessionProperties>
{
    private readonly ulong _sessionNumber = ObjectPush.GlobalSessionNumber;
    private ulong TransferNumber => ++field;

    public override async Promise<HbError> StartAsync()
    {
        var error = await base.StartAsync();

        return error == HbSuccess.Ok ? await RunFileTransferAsync() : error;
    }

    private async Promise<HbError> RunFileTransferAsync()
    {
        var data = NewData();

        FileStream file = null;

        var firstPut = true;
        var finalPut = false;
        var aborted = false;
        var disconnected = false;

        var exception = false;

        try
        {
            Cts.Token.ThrowIfCancellationRequested();

            ObexPacket connectPacket = await ObexPacket.ReadFromStream<ObexConnectPacket>(
                Socket.Reader
            );
            switch (connectPacket.Opcode.Operation)
            {
                case ObexOperation.Connect:
                    connectPacket.Opcode = new ObexOpcode(ObexOperation.Success, true);

                    connectPacket.WriteToStream(Socket.Writer);
                    await Socket.Writer.StoreAsync();

                    break;

                default:
                    connectPacket = new ObexPacket(
                        new ObexOpcode(ObexOperation.ServiceUnavailable, true)
                    );

                    connectPacket.WriteToStream(Socket.Writer);
                    await Socket.Writer.StoreAsync();

                    throw new ObexException("Unknown OpCode " + connectPacket.Opcode.Operation);
            }

            Cts.Token.ThrowIfCancellationRequested();

            while (!disconnected && !aborted && !Cts.Token.IsCancellationRequested)
            {
                if (finalPut)
                {
                    var src = file.Name;
                    await file.DisposeAsync();

                    MoveFile(src, data.FileName);
                    ObjectPush.PublishNativeEvent(Properties.EventHandler, data);

                    data.Action = EventAction.Removed;
                    ObjectPush.PublishNativeEvent(Properties.EventHandler, data);

                    file = null!;
                }

                file ??= File.OpenWrite(
                    Path.Combine(Properties.DestinationDirectory, Path.GetRandomFileName())
                );

                var sendPacket = new ObexPacket(new ObexOpcode(ObexOperation.Success, true));

                var packet = await ObexPacket.ReadFromStream(Socket.Reader);
                switch (packet.Opcode.Operation)
                {
                    case ObexOperation.Put:
                        if (finalPut)
                        {
                            data = NewData();
                        }

                        (var name, var fileSize, var isFinal, var buffer) = GetPacketInfo(
                            packet,
                            firstPut
                        );
                        if (fileSize > 0)
                        {
                            data.FileSize = fileSize;
                        }

                        if (!string.IsNullOrEmpty(name))
                        {
                            data.Name = name;
                            data.FileName = Path.Combine(Properties.DestinationDirectory, name);
                        }

                        if (firstPut)
                        {
                            ObjectPush.PublishNativeEvent(
                                Properties.EventHandler,
                                data with
                                {
                                    Status = OppData.TransferStatus.Queued,
                                }
                            );

                            if (!Properties.AuthFunc(data))
                            {
                                throw new UnauthorizedAccessException("Access denied");
                            }

                            data.Action = EventAction.Updated;
                        }

                        firstPut = false;
                        finalPut = isFinal;
                        if (!packet.Opcode.IsFinalBitSet)
                        {
                            sendPacket = new ObexPacket(
                                new ObexOpcode(ObexOperation.Continue, true)
                            );
                        }

                        file.Write(buffer);

                        sendPacket.WriteToStream(Socket.Writer);
                        await Socket.Writer.StoreAsync();
                        data.BytesTransferred += buffer.Length;

                        if (finalPut)
                        {
                            data.Status = OppData.TransferStatus.Complete;
                            continue;
                        }

                        ObjectPush.PublishNativeEvent(Properties.EventHandler, data);
                        data.Action = EventAction.Updated;

                        continue;

                    case ObexOperation.Abort:
                    case ObexOperation.Disconnect:
                        disconnected = packet.Opcode.Operation == ObexOperation.Disconnect;
                        aborted = packet.Opcode.Operation == ObexOperation.Abort;

                        sendPacket.WriteToStream(Socket.Writer);
                        await Socket.Writer.StoreAsync();

                        break;

                    default:
                        throw new ObexException(
                            $"Got unexpected operation code during transfer: {packet.Opcode.Operation}"
                        );
                }
            }
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            exception = true;
            return ObexErrors.OppServerTransferError.WithException(ex);
        }
        finally
        {
            if ((!disconnected && exception) || Cts.IsCancellationRequested || aborted)
            {
                data.Status = OppData.TransferStatus.Error;
                ObjectPush.PublishNativeEvent(Properties.EventHandler, data);

                data.Action = EventAction.Removed;
                ObjectPush.PublishNativeEvent(Properties.EventHandler, data);
            }

            try
            {
                if (file != null)
                {
                    var name = file.Name;

                    await file.DisposeAsync();
                    DeleteTempFile(name);
                }

                if (Cts.IsCancellationRequested && !aborted && !disconnected)
                {
                    var packet = new ObexPacket(new ObexOpcode(ObexOperation.Abort, true));
                    packet.WriteToStream(Socket.Writer);

                    await Socket.Writer.StoreAsync();
                }
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
                // ignore
            }
            finally
            {
                Dispose();
            }
        }

        return HbSuccess.Ok;

        OppData NewData()
        {
            return new OppData(SessionId.DeviceId, true, _sessionNumber, TransferNumber)
            {
                Action = EventAction.Added,
            };
        }
    }

    private static void DeleteTempFile(string file)
    {
        if (string.IsNullOrEmpty(file))
        {
            return;
        }

        if (File.Exists(file))
        {
            File.Delete(file);
        }
    }

    private static void MoveFile(string src, string dest)
    {
        if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dest) || src == dest)
        {
            return;
        }

        new FileInfo(src).MoveTo(dest, true);
    }

    private static (string FileName, int FileSize, bool IsFinal, byte[] buffer) GetPacketInfo(
        ObexPacket packet,
        bool isFirstPut
    )
    {
        var actualFileName = "";
        var fileSize = 0;

        var headerId = packet.Opcode.IsFinalBitSet ? HeaderId.EndOfBody : HeaderId.Body;

        if (packet.Headers.TryGetValue(HeaderId.Name, out var nameHeader))
        {
            actualFileName = nameHeader.GetValueAsUnicodeString(true);
        }

        if (packet.Headers.TryGetValue(HeaderId.Length, out var lengthHeader))
        {
            fileSize = lengthHeader.GetValueAsInt32();
        }

        if (isFirstPut)
        {
            if (string.IsNullOrEmpty(actualFileName) || fileSize <= 0)
            {
                throw new Exception(
                    "Invalid first packet from remote device. Filename is empty and/or file size is zero."
                );
            }
        }

        return (
            actualFileName,
            fileSize,
            packet.Opcode.IsFinalBitSet,
            packet.GetHeader(headerId).Buffer
        );
    }
}
