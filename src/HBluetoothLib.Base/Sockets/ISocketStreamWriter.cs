using Proto.Promises;

namespace HBluetoothLib.Base.Sockets;

public interface ISocketStreamWriter : IDisposable
{
    void WriteByte(byte value);

    void WriteBytes(byte[] value);

    void WriteUInt16(ushort value);

    Promise StoreAsync();
}
