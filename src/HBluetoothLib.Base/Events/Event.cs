namespace HBluetoothLib.Base.Events;

public enum EventAction : uint
{
    None = 0,
    Added,
    Updated,
    Removed,
}

public enum EventType : uint
{
    None = 0,
    Error,
    Adapter,
    Device,
    FileTransfer,
    MediaPlayer,
    Authentication,
}
