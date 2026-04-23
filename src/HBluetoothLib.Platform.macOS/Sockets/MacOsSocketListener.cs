using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Sockets;
using IOBluetooth;
using ObjCRuntime;
using Proto.Promises;

namespace HBluetoothLib.Platform.macOS.Sockets;

public class MacOsSocketListener(SocketListenerOptions options) : NSObject, ISocketListener
{
    private const string RfcommChannelOpenedSelector = "rfcommChannelOpenedNotification:channel:";

    private UserNotification _rfcommChannelNotification = null!;
    private bool _disposed;

    private SdpServiceRecord _sdpServiceRecord = null!;

    public event Action<ISocket> OnConnected;

    public async Promise<HbError> StartAdvertisingAsync()
    {
        await ValueTask.CompletedTask;

        _sdpServiceRecord = SdpServiceRecord.PublishedServiceRecordWithDictionary(
            GetServiceDefinition()
        );
        if (_sdpServiceRecord == null)
            return SocketErrors.ServiceAdvertiseError;

        var channelResult = _sdpServiceRecord.GetRFCOMMChannelID(out var channelId);
        if (channelResult != 0 || channelId == 0)
        {
            return SocketErrors.ServiceChannelNotFound.WithAdditionalInformation(
                $"The channel ID {channelId} could not be found: Result {channelResult}"
            );
        }

        _rfcommChannelNotification = RfcommChannel.RegisterForChannelOpenNotifications(
            this,
            new Selector(RfcommChannelOpenedSelector),
            channelId,
            UserNotificationChannelDirection.Incoming
        );
        if (_rfcommChannelNotification == null)
            return SocketErrors.ServiceAdvertiseError.WithAdditionalInformation(
                "Could not register for RFCOMM channel notifications"
            );

        return HbSuccess.Ok;
    }

    [Export(RfcommChannelOpenedSelector)]
    internal void OnRfcommChannelOpened(UserNotification notification, RfcommChannel channel)
    {
        if (!notification.Equals(_rfcommChannelNotification))
            return;

        try
        {
            var socket = new MacOsSocket(channel, options.ServiceUuid, options.ServiceName);
            OnConnected?.Invoke(socket);
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }
    }

    private NSMutableDictionary<NSString, NSObject> GetServiceDefinition()
    {
        var serviceDefinition = new NSMutableDictionary<NSString, NSObject>();

        var serviceUuid = options.ServiceUuid;

        const int serviceNameId = (int)(100 + SdpAttributeIdentifierCode.ServiceName);
        var serviceNameKey = new NSString(serviceNameId.ToString());
        serviceDefinition[serviceNameKey] = new NSString(options.ServiceName);

        const int serviceIdentifierId = (int)SdpAttributeIdentifierCode.ServiceClassIDList;
        var serviceIdentifierKey = new NSString(serviceIdentifierId.ToString());
        serviceDefinition[serviceIdentifierKey] = NSArray.FromNSObjects(
            serviceUuid.ToShortestNativeUuid()
        );

        var protocolDefinition = NSArray.From([
            [SdpUuid.FromUuid16(SdpUuid16.L2Cap)],
            [
                SdpUuid.FromUuid16(SdpUuid16.Rfcomm),
                new NSDictionary(
                    new NSString("DataElementType"),
                    new NSNumber(1),
                    new NSString("DataElementSize"),
                    new NSNumber(1),
                    new NSString("DataElementValue"),
                    new NSNumber(options.ChannelId)
                ),
            ],
        ]);

        const int protocolDescriptorId = (int)SdpAttributeIdentifierCode.ProtocolDescriptorList;
        var protocolDescriptorKey = new NSString(protocolDescriptorId.ToString());
        serviceDefinition[protocolDescriptorKey] = protocolDefinition;

        return serviceDefinition;
    }

    public new void Dispose()
    {
        Dispose(true);
        base.Dispose();

        GC.SuppressFinalize(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        _disposed = true;

        try
        {
            _sdpServiceRecord?.RemoveServiceRecord();

            _rfcommChannelNotification?.Unregister();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
        }

        if (disposing)
        {
            _rfcommChannelNotification?.Dispose();
            _rfcommChannelNotification = null!;

            _sdpServiceRecord?.Dispose();
            _sdpServiceRecord = null!;
        }

        base.Dispose(disposing);
    }
}
