using HBluetoothLib.Base.Errors;
using Proto.Promises;

namespace HBluetoothLib.Obex.Global.Session;

public interface IObexSession : IDisposable
{
    ObexSessionId SessionId { get; set; }
    IObexManager Manager { get; set; }
    IObexSessions Sessions { get; set; }

    Promise<HbError> StartAsync();
    Promise<HbError> StopAsync();

    Promise<HbError> CancelTransferAsync();
}
