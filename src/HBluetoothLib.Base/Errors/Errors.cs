namespace HBluetoothLib.Base.Errors;

public enum HbStatusCode : int
{
    Ok = 0,
    Error = -1,
    ErrorPointerNotFreed = -2,
}

public enum HbErrorCategory : uint
{
    None = 0,
    User,
    Library,
    Socket,
    Adapter,
    Device,
    Obex,
}

public static class HbSuccess
{
    public static readonly HbError Ok = new(HbErrorCategory.None, 0, "");
}

public enum HbLibraryErrorCodes : uint
{
    NotInitialized = 1,
    NoPermission,
    AlreadyInitialized,
    AlreadyReleased,
    EventLoopError,
    UnknownError,
    UnsupportedOperation,
    OperationInProgress,
    GlobalMonitorStartError,
    GlobalMonitorStopError,
    NotAuthorized,
}

public static class LibraryErrors
{
    public static HbError NotInitialized =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.NotInitialized,
            "The library was not initialized"
        );

    public static HbError AlreadyInitialized =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.AlreadyInitialized,
            "The library was already initialized"
        );

    public static HbError AlreadyReleased =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.AlreadyReleased,
            "The library was already released or was not initialized"
        );

    public static HbError NoBluetoothPermission =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.NoPermission,
            "The bluetooth permission was not enabled"
        );

    public static HbError EventLoopError =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.EventLoopError,
            "An event loop error occurred"
        );

    public static HbError UnknownError =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.UnknownError,
            "An unknown error occurred"
        );

    public static HbError MonitorNotStarted =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.GlobalMonitorStartError,
            "Could not start the monitor"
        );

    public static HbError MonitorNotStopped =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.GlobalMonitorStopError,
            "Could not stop the monitor"
        );

    public static HbError UnsupportedOperation =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.UnsupportedOperation,
            "Unsupported operation"
        );

    public static HbError OperationInProgress =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.OperationInProgress,
            "Operation in progress"
        );

    public static HbError NotAuthorized =>
        new(
            HbErrorCategory.Library,
            (uint)HbLibraryErrorCodes.NotAuthorized,
            "The authentication request was not authorized"
        );
}

public enum HbUserErrorCodes : uint
{
    NullHandle = 1,
    InvalidAddress,
    NoMainFunc,
    AuthIdNotExist,
    InvalidAuthData,
}

public static class UserErrors
{
    public static HbError InvalidAddress =>
        new(HbErrorCategory.User, (uint)HbUserErrorCodes.InvalidAddress, "Invalid address");

    public static HbError InvalidHandle =>
        new(
            HbErrorCategory.User,
            (uint)HbUserErrorCodes.NullHandle,
            "The provided handle is invalid"
        );

    public static HbError NoMainFunc =>
        new(
            HbErrorCategory.User,
            (uint)HbUserErrorCodes.NoMainFunc,
            "No main function was provided"
        );

    public static HbError AuthIdNotExist =>
        new(
            HbErrorCategory.User,
            (uint)HbUserErrorCodes.AuthIdNotExist,
            "The authentication ID was not found"
        );

    public static HbError InvalidAuthData =>
        new(
            HbErrorCategory.User,
            (uint)HbUserErrorCodes.InvalidAuthData,
            "The authentication response was not valid"
        );
}

public enum HbSocketErrorCodes : uint
{
    ServiceNotExist = 1,
    ServiceChannelNotFound,
    ServiceChannelOpenError,
    ServiceAdvertiseError,
    NotAuthorized,
}

public static class SocketErrors
{
    public static HbError ServiceNotExist =>
        new(
            HbErrorCategory.Socket,
            (uint)HbSocketErrorCodes.ServiceNotExist,
            "The service was not found"
        );

    public static HbError ServiceChannelNotFound =>
        new(
            HbErrorCategory.Socket,
            (uint)HbSocketErrorCodes.ServiceChannelNotFound,
            "The channel id was not found"
        );

    public static HbError ServiceChannelOpenError =>
        new(
            HbErrorCategory.Socket,
            (uint)HbSocketErrorCodes.ServiceChannelOpenError,
            "The service's channel could not be opened for connection"
        );

    public static HbError ServiceAdvertiseError =>
        new(
            HbErrorCategory.Socket,
            (uint)HbSocketErrorCodes.ServiceAdvertiseError,
            "An error occurred while trying to advertise the service"
        );

    public static HbError NotAuthorized =>
        new(
            HbErrorCategory.Socket,
            (uint)HbSocketErrorCodes.NotAuthorized,
            "The socket creation was not authorized"
        );
}

public enum HbAdapterErrorCodes : uint
{
    NotFound = 1,
    NotPoweredOn,
    NoPairedDevices,
    DeviceDiscovery,
    DeviceDiscoverStarted,
    DeviceDiscoveryStopped,
    ServicesNotFound,
    ServicesNotSupported,
}

public static class AdapterErrors
{
    public static HbError NotFound =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.NotFound,
            "The adapter was not found"
        );

    public static HbError NotPoweredOn =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.NotPoweredOn,
            "The adapter was not powered on"
        );

    public static HbError NoPairedDevices =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.NoPairedDevices,
            "An error occurred while trying to find paired devices"
        );

    public static HbError DeviceDiscovery =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.DeviceDiscovery,
            "An error occurred during device discovery"
        );

    public static HbError DeviceDiscoveryStarted =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.DeviceDiscoverStarted,
            "The device discovery was started"
        );

    public static HbError DeviceDiscoveryStopped =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.DeviceDiscoveryStopped,
            "The device discovery was stopped"
        );

    public static HbError ServicesNotFound =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.ServicesNotFound,
            "The Bluetooth services was not found for the adapter"
        );
    public static HbError ServicesNotSupported =>
        new(
            HbErrorCategory.Adapter,
            (uint)HbAdapterErrorCodes.ServicesNotSupported,
            "The Bluetooth service(s) are not supported by the adapter"
        );
}

public enum HbDeviceErrorCodes : uint
{
    NotFound = 1,
    NotPaired,
    AlreadyPaired,
    PairingNotComplete,
    UnpairingNotComplete,
    NotConnected,
    AlreadyConnected,
    DisconnectNotComplete,
    NotRemoved,
    ServicesNotFound,
    ServicesNotSupported,
}

public static class DeviceErrors
{
    public static HbError NotFound =>
        new(HbErrorCategory.Device, (uint)HbDeviceErrorCodes.NotFound, "The device was not found");

    public static HbError AlreadyPaired =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.AlreadyPaired,
            "The device was already paired"
        );

    public static HbError NotPaired =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.NotPaired,
            "The device was not paired"
        );

    public static HbError AlreadyConnected =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.AlreadyConnected,
            "The device was already connected"
        );

    public static HbError NotConnected =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.NotConnected,
            "The device was not connected"
        );

    public static HbError NotDisconnected =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.DisconnectNotComplete,
            "The device was not disconnected"
        );

    public static HbError NotRemoved =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.NotRemoved,
            "The device was not removed"
        );

    public static HbError ServicesNotFound =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.ServicesNotFound,
            "The Bluetooth service was not found for the device"
        );
    public static HbError ServicesNotSupported =>
        new(
            HbErrorCategory.Device,
            (uint)HbDeviceErrorCodes.ServicesNotSupported,
            "The Bluetooth service(s) are not supported by the device"
        );
}

public enum HbObexErrorCodes : uint
{
    ObexOperationCancelled = 2,

    OppGenericError = 10,
    OppOperationCancelled,
    OppOperationInProgress,
    OppTargetServiceNotConnected,
    OppSessionExists,
    OppSessionNotFound,
    OppDeviceTransferError,
    OppDeviceTransferSessionNotFound,
    OppServerTransferError,
    OppServerTransferSessionNotFound,
}

public static class ObexErrors
{
    public static HbError ObexOperationCancelled =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.ObexOperationCancelled,
            "The OBEX operation was cancelled"
        );

    public static HbError OppGenericError =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppGenericError,
            "An unknown error occurred during an object push session"
        );

    public static HbError OppOperationCancelled =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppOperationCancelled,
            "The Object Push operation was canceled"
        );

    public static HbError OppOperationInProgress =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppOperationInProgress,
            "An Object Push operation is in progress"
        );

    public static HbError OppTargetServiceNotConnected =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppTargetServiceNotConnected,
            "The target service was not connected"
        );

    public static HbError OppSessionExists =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppSessionExists,
            "The session already exists"
        );

    public static HbError OppSessionNotFound =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppSessionNotFound,
            "The session was not found"
        );

    public static HbError OppDeviceTransferError =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppDeviceTransferError,
            "An error occurred during an device transfer session"
        );

    public static HbError OppDeviceTransferSessionNotFound =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppDeviceTransferSessionNotFound,
            "The device transfer session was not found"
        );

    public static HbError OppServerTransferSessionNotFound =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppServerTransferSessionNotFound,
            "The server transfer session was not found"
        );

    public static HbError OppServerTransferError =>
        new(
            HbErrorCategory.Obex,
            (uint)HbObexErrorCodes.OppServerTransferError,
            "An error occurred while attempting to receive an Object Push transfer"
        );
}
