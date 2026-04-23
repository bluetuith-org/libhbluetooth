namespace HBluetoothLib.Base.Helpers;

public static class GuidHelper
{
    public static bool ParseBluetoothServiceUuid(Guid uuid, out Guid guid)
    {
        Span<byte> buf = stackalloc byte[16];
        _ = uuid.TryWriteBytes(buf);

        buf[0..4].Reverse();
        buf[4..6].Reverse();
        buf[6..8].Reverse();

        guid = new Guid(buf);
        return true;
    }
}
