using System.Diagnostics.CodeAnalysis;
using DotNext;
using Proto.Promises;

namespace HBluetoothLib.Base.Generic;

public ref struct ScopedPromise<T> : IDisposable
    where T : class
{
    private Promise.Deferred _deferred;
    private readonly T _value;

    [UnscopedRef]
    public ref Promise.Deferred Deferred => ref _deferred;

    public ScopedPromise(T obj)
    {
        System.ArgumentNullException.ThrowIfNull(obj);

        _deferred = Promise.NewDeferred();
        _value = obj;

        _value.UserData.Set(ScopedPromiseStatic.Slot, _deferred);
    }

    public void Dispose()
    {
        if (
            _value.UserData.Remove(ScopedPromiseStatic.Slot, out var deferred)
            && deferred != default
        )
        {
            deferred.Cancel();
        }
    }
}

public static class ScopedPromiseStatic
{
    internal static readonly UserDataSlot<Promise.Deferred> Slot = new();

    public static ScopedPromise<T> CreateScopedPromise<T>(this T obj)
        where T : class => new(obj);

    public static bool GetScopedPromise<T>(this T obj, out Promise.Deferred deferred)
        where T : class
    {
        if (obj.UserData.Remove(Slot, out deferred) && deferred != default)
        {
            return true;
        }

        return false;
    }
}
