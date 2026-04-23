using System.Runtime.InteropServices;

namespace HBluetoothLib.Base.Generic;

[StructLayout(LayoutKind.Sequential)]
public unsafe ref struct UnmanagedCollection<T> : IUnmanagedHandle
    where T : unmanaged, IUnmanagedHandle
{
    internal T** List;
    internal uint Count;

    public T[] Value
    {
        set => SetValue(value);
    }

    private void SetValue(T[] list)
    {
        Count = (uint)list.Length;
        if (Count == 0)
        {
            return;
        }

        var arraySize = (uint)sizeof(T*) * Count;

        if (List == null)
        {
            List = (T**)NativeMemory.Alloc(arraySize);
        }
        else
        {
            List = (T**)NativeMemory.Realloc(List, arraySize);
        }

        NativeMemory.Clear(List, arraySize);

        for (var i = 0; i < Count; i++)
        {
            List[i] = (T*)NativeMemory.Alloc((nuint)sizeof(T));

            fixed (T* ptr = &list[i])
            {
                NativeMemory.Copy(ptr, List[i], (uint)sizeof(T));
            }
        }
    }

    public void Free()
    {
        if (List != null)
        {
            for (var i = 0; i < Count; i++)
            {
                var item = List[i];

                item->Free();
                NativeMemory.Free(List[i]);
            }

            NativeMemory.Free(List);
        }

        Count = 0;
    }

    public void Dispose() => Free();
}
