using HBluetoothLib.Base.Errors;
using Proto.Promises;

namespace HBluetoothLib.Obex.Global.Session;

public interface IObexSessions
{
    Promise<HbError> StartAsyncByAddress(ObexSessionId sessionId, IObexSession session);

    void RemoveSession(IObexSession session);

    IEnumerable<T> EnumerateSessions<T>()
        where T : class, IObexSession;
}
