namespace HBluetoothLib.Base.Generic;

public interface IUnmanagedHandle : IDisposable
{
    void Free();
}
