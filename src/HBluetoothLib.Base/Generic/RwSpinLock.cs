using DotNext.Threading;

namespace HBluetoothLib.Base.Generic;

public class RwSpinLock
{
    private ReaderWriterSpinLock _lock;

    public Holder AcquireReaderLock()
    {
        _lock.EnterReadLock();

        return new Holder(this, true);
    }

    public Holder AcquireWriterLock()
    {
        _lock.EnterWriteLock();

        return new Holder(this, false);
    }

    public readonly ref struct Holder(RwSpinLock instance, bool readLock)
    {
        public void Dispose()
        {
            if (readLock)
            {
                instance._lock.ExitReadLock();
                return;
            }

            instance._lock.ExitWriteLock();
        }
    }
}
