using Proto.Promises;

namespace HBluetoothLib.Base.Sockets;

public interface ISocketStreamReader : IDisposable
{
    uint UnconsumedBufferLength { get; }

    Promise<uint> LoadAsync(uint length);

    byte ReadByte();

    void ReadBytes(byte[] value);

    ushort ReadUInt16();
}
