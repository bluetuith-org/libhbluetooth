using System.Diagnostics.CodeAnalysis;

namespace HBluetoothLib.Base.Generic;

public ref struct ScopedValue<T>(T value)
    where T : IDisposable, allows ref struct
{
    private T _value = value;

    public static ScopedValue<T> Create(T value) => new(value);

    [UnscopedRef]
    public ref T ValueRef => ref _value;

    public void Dispose() => _value.Dispose();
}
