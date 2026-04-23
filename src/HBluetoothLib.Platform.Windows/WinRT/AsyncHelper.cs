using HBluetoothLib.Base.Generic;
using Proto.Promises;
using Windows.Foundation;

namespace HBluetoothLib.Platform.Windows.WinRT;

internal static class AsyncHelper
{
    public static TResult RunSync<TResult>(this IAsyncOperation<TResult> source) =>
        source.WaitForResult(
            setCompletedHandler: static (iai) =>
                ((IAsyncOperation<TResult>)iai).Completed = static (src, status) =>
                    OnCompleted(src, status),
            getResults: static (iai) => ((IAsyncOperation<TResult>)iai).GetResults()
        );

    public static TResult RunSync<TResult, TProgress>(
        this IAsyncOperationWithProgress<TResult, TProgress> source
    ) =>
        source.WaitForResult(
            setCompletedHandler: static (iai) =>
                ((IAsyncOperationWithProgress<TResult, TProgress>)iai).Completed = static (
                    src,
                    status
                ) => OnCompleted(src, status),
            getResults: static (iai) =>
                ((IAsyncOperationWithProgress<TResult, TProgress>)iai).GetResults()
        );

    private static TResult WaitForResult<TResult>(
        this IAsyncInfo asyncInfo,
        Action<IAsyncInfo> setCompletedHandler,
        Func<IAsyncInfo, TResult> getResults
    )
    {
        switch (asyncInfo.Status)
        {
            case AsyncStatus.Completed:
                return getResults(asyncInfo);

            case AsyncStatus.Canceled:
                throw new OperationCanceledException();

            case AsyncStatus.Error:
                throw asyncInfo.ErrorCode;
        }

        using var scopedPromise = asyncInfo.CreateScopedPromise();

        setCompletedHandler(asyncInfo);

        scopedPromise.Deferred.Promise.Wait();

        return getResults(asyncInfo);
    }

    private static void OnCompleted(IAsyncInfo src, AsyncStatus status)
    {
        if (src.GetScopedPromise(out var promise))
        {
            Complete(ref promise, src, status);
        }
    }

    // Taken and modified from:
    // https://github.com/microsoft/CsWinRT/blob/905a1bf0e75268a639a940888b552c2368e34ba9/src/cswinrt/strings/additions/Windows.Foundation/Windows.Foundation.cs#L381
    private static void Complete(
        ref Promise.Deferred deferred,
        IAsyncInfo asyncInfo,
        AsyncStatus asyncStatus
    )
    {
        try
        {
            if (asyncInfo == null)
            {
                deferred.Reject(
                    new System.InvalidOperationException(
                        "The asynchronous operation could not be completed (AsyncInfo was null)."
                    )
                );
                return;
            }

            switch (asyncStatus)
            {
                case AsyncStatus.Completed:
                    deferred.Resolve();
                    break;

                case AsyncStatus.Error:
                    deferred.Reject(
                        asyncInfo.ErrorCode
                            ?? new System.InvalidOperationException(
                                "The asynchronous operation could not be completed (Invalid ErrorCode)."
                            )
                    );
                    break;

                case AsyncStatus.Canceled:
                    deferred.Reject(new OperationCanceledException());
                    break;

                default:
                    deferred.Reject(
                        new System.InvalidOperationException(
                            "The asynchronous operation could not be completed (Invalid Status)."
                        )
                    );
                    break;
            }
        }
        catch (Exception exc)
        {
            deferred.Reject(exc);
        }
    }
}
