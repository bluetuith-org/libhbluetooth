using Proto.Promises;

namespace HBluetoothLib.Base.Helpers;

public static class AsyncTaskHelper
{
    public static void RunAndForget<TArg>(
        TArg arg,
        Action<TArg> func,
        CancellationToken cancellationToken = default
    ) => Promise.Run(arg, func).Forget();

    public static void RunAndForget<TArg>(
        TArg arg,
        Func<TArg, Promise> func,
        CancellationToken cancellationToken = default
    ) => Promise.Run(arg, func).Forget();

    public static TResult RunSync<TResult, TArg>(
        TArg arg,
        Func<TArg, TResult> func,
        CancellationToken cancellationToken = default
    ) => Promise.Run(arg, func).WaitForResult();

    public static TResult RunSync<TResult, TArg>(
        TArg arg,
        Func<TArg, Promise<TResult>> func,
        CancellationToken token = default
    ) => Promise.Run(arg, func).WaitForResult();
}
