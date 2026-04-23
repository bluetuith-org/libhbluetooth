namespace HBluetoothLib.Base.Generic;

public interface IData<TManaged, TUnmanaged>
    where TUnmanaged : unmanaged, allows ref struct
{
    unsafe void MarshalTo(TUnmanaged* unmanaged);

    TUnmanaged ToUnmanaged();

    interface IUnmanaged : IUnmanagedHandle
    {
        void Marshal(ref readonly TManaged adapterData);
        string PrintInformation();
    }
}
