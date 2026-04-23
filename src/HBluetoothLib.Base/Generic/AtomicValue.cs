using DotNext.Threading;

namespace HBluetoothLib.Base.Generic;

public struct AtomicValue<T>
    where T : struct
{
    private Atomic<T> _value;

    public T Value
    {
        get
        {
            _value.Read(out var value);
            return value;
        }
        set => _value.Write(value);
    }
}
