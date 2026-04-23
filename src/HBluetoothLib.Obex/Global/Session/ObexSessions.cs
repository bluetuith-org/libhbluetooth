using System.Collections.Concurrent;
using HBluetoothLib.Base.Errors;
using Proto.Promises;

namespace HBluetoothLib.Obex.Global.Session;

public class ObexSessions<TClient, TClientProperties, TServer, TSubServer, TServerProperties>(
    IObexManager stack
) : IObexSessions, IDisposable
    where TClient : ObexClientSession<TClientProperties>
    where TClientProperties : ObexClientSessionProperties
    where TServer : ObexServerSession<TSubServer, TServerProperties>
    where TSubServer : ObexSubServerSession<TServerProperties>, new()
    where TServerProperties : ObexServerSessionProperties
{
    private readonly ConcurrentDictionary<ObexSessionId, IObexSession> _sessions = [];

    public async Promise<HbError> StartAsync(ObexSessionId sessionId, IObexSession session) =>
        await StartAsyncByAddress(sessionId, session);

    public async Promise<HbError> StartAsyncByAddress(ObexSessionId sessionId, IObexSession session)
    {
        if (!_sessions.TryAdd(sessionId, session))
        {
            session.Dispose();
            return ObexErrors.OppSessionExists;
        }

        session.SessionId = sessionId;
        session.Manager = stack;
        session.Sessions = this;

        return await session.StartAsync();
    }

    public async Promise<HbError> StopAsync(ObexSessionId sessionId)
    {
        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            return ObexErrors.OppSessionNotFound;
        }

        return await session.StopAsync();
    }

    public bool GetClientSession(ObexSessionId sessionId, out TClient session, out HbError error) =>
        GetSession(sessionId, true, out session, out error);

    public bool GetServerSession(ObexSessionId sessionId, out TServer session, out HbError error) =>
        GetSession(sessionId, true, out session, out error);

    public bool GetServerTransferSession(
        ObexSessionId sessionId,
        out TSubServer session,
        out HbError error
    ) => GetSession(sessionId, false, out session, out error);

    public void RemoveSession(IObexSession session) =>
        _sessions.TryRemove(session.SessionId, out _);

    private bool GetSession<TObexSession>(
        ObexSessionId id,
        bool checkClientId,
        out TObexSession session,
        out HbError error
    )
        where TObexSession : class, IObexSession
    {
        session = null;
        error = HbSuccess.Ok;

        foreach (var s in EnumerateSessions<TObexSession>())
        {
            if (checkClientId && s.SessionId == id)
            {
                session = s;
                return true;
            }
        }

        error = ObexErrors.OppServerTransferSessionNotFound;
        return false;
    }

    public IEnumerable<T> EnumerateSessions<T>()
        where T : class, IObexSession
    {
        foreach ((var _, var s) in _sessions)
        {
            if (s is T session)
            {
                yield return session;
            }
        }
    }

    public void Dispose()
    {
        foreach ((_, var s) in _sessions)
        {
            _ = s.StopAsync().WaitForResultNoThrow();
        }

        _sessions.Clear();

        GC.SuppressFinalize(this);
    }
}
