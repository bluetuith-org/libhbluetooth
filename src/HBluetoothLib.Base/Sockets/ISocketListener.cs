using HBluetoothLib.Base.Errors;
using Proto.Promises;

namespace HBluetoothLib.Base.Sockets;

public interface ISocketListener : IDisposable
{
    event Action<ISocket> OnConnected;
    Promise<HbError> StartAdvertisingAsync();
}
