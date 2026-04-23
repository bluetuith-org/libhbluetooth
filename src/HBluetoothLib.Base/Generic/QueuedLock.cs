namespace HBluetoothLib.Base.Generic;

public sealed class QueuedLock
{
    private readonly object _lock = new();

    private volatile int _currentNumber;
    private volatile int _lockNumber = 1;

    public Holder Acquire()
    {
        var number = Interlocked.Increment(ref _currentNumber);
        Monitor.Enter(_lock);

        while (true)
        {
            if (number == _lockNumber)
            {
                break;
            }

            _ = Monitor.Wait(_lock);
        }

        return new Holder(this);
    }

    private void Exit()
    {
        _ = Interlocked.Increment(ref _lockNumber);

        Monitor.PulseAll(_lock);
        Monitor.Exit(_lock);
    }

    public readonly ref struct Holder(QueuedLock queuedLock)
    {
        public void Dispose() => queuedLock.Exit();
    }
}
