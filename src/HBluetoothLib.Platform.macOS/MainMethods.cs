using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CoreFoundation;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events.Authentication;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Obex.Global;
using HBluetoothLib.Obex.Profiles.Opp;
using HBluetoothLib.Platform.macOS.Adapters;
using HBluetoothLib.Platform.macOS.Devices;
using HBluetoothLib.Platform.macOS.EventMonitors;
using HBluetoothLib.Platform.macOS.Obex;
using IOBluetooth;
using IOBluetooth.Shim;
using Proto.Promises;
using EventAction = HBluetoothLib.Base.Events.EventAction;

namespace HBluetoothLib.Platform.macOS;

internal static partial class LibraryShim
{
    [LibraryImport("__Internal", EntryPoint = "_lib_initialize")]
    internal static unsafe partial void Initialize(delegate* unmanaged[Cdecl]<void> initFunc);

    [LibraryImport("__Internal", EntryPoint = "_lib_release")]
    internal static partial void Release();

    private static readonly ManualResetEvent InitDone = new(false);

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static unsafe void InitializeLibrary()
    {
        Initialize(&InitFunc);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void InitFunc() => InitDone.Set();

    internal static void WaitForEventLoopInit() => InitDone.WaitOne();
}

public sealed class MainMethods : INativeMethods
{
    private static readonly ManualResetEvent InitDone = new(false);

    private bool _initialized;
    private bool _eventCoordinatorInitialized;

    private readonly Lock _libraryLock = new();

    public EventMonitor EventMonitor { get; } = new GlobalEventMonitor();

    public IAdapterMethods AdapterMethods { get; }
    public IDeviceMethods DeviceMethods { get; }
    public IObexManager ObexManager { get; }

    public MainMethods()
    {
        AdapterMethods = new AdapterMethods(this);
        DeviceMethods = new DeviceMethods(this);
        ObexManager = new MacOsObexManager(this);
    }

    public HbError Initialize()
    {
        lock (_libraryLock)
        {
            if (_initialized)
                return LibraryErrors.AlreadyInitialized;

            try
            {
                var ret = SetupEventCoordinator();
                if (ret != HbSuccess.Ok)
                    return ret;

                _initialized = true;
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
                return LibraryErrors.NotInitialized.WithException(ex);
            }

            return HbSuccess.Ok;
        }
    }

    private unsafe struct RunMainArgs
    {
        internal delegate* unmanaged[Cdecl]<int> MainFunc;
        internal CFRunLoop RunLoop;
        internal MainMethods Instance;
    }

    public unsafe (int, HbError) RunMain(delegate* unmanaged[Cdecl]<int> mainFunc)
    {
        try
        {
            var runLoop = CFRunLoop.Main;

            var promise = Promise.Run(
                new RunMainArgs()
                {
                    MainFunc = mainFunc,
                    Instance = this,
                    RunLoop = runLoop,
                },
                static t =>
                {
                    HbError returnCode;
                    var mainReturnCode = 0;

                    var hasException = false;

                    try
                    {
                        LibraryShim.WaitForEventLoopInit();

                        returnCode = t.Instance.SetupEventCoordinator();
                        if (returnCode != HbSuccess.Ok)
                            return (mainReturnCode, returnCode);

                        mainReturnCode = t.MainFunc();
                    }
                    catch (Exception ex)
                    {
                        ExceptionLogger.Log(ex);
                        hasException = true;
                        returnCode = LibraryErrors.UnknownError.WithException(ex);
                    }
                    finally
                    {
                        var result = t.Instance.ReleaseEventCoordinator();
                        if (!hasException)
                            returnCode = result;

                        t.RunLoop.Stop();
                    }

                    return (mainReturnCode, returnCode);
                }
            );

            runLoop.Run();

            return promise.WaitForResult();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return (0, LibraryErrors.EventLoopError.WithException(ex));
        }
        finally
        {
            ReleaseInternal();
        }
    }

    public HbError Release()
    {
        try
        {
            var ret = ReleaseEventCoordinator();
            LibraryShim.Release();

            return ret;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return LibraryErrors.UnknownError.WithException(ex);
        }
        finally
        {
            _initialized = false;
        }
    }

    public FeatureFlags GetFeatureFlags() =>
        FeatureFlags.FeatureConnection
        | FeatureFlags.FeaturePairing
        | FeatureFlags.FeatureSendFile
        | FeatureFlags.FeatureReceiveFile;

    private HbError SetupEventCoordinator()
    {
        lock (_libraryLock)
        {
            if (_eventCoordinatorInitialized)
                return HbSuccess.Ok;

            var ret = HbSuccess.Ok;

            try
            {
                var result = BluetoothShim.GetBluetoothPermissionStatus();
                if (result.Error != null)
                {
                    return LibraryErrors.NoBluetoothPermission.WithAdditionalInformation(
                        result.Error.Description
                    );
                }

                var error = BluetoothShim.TryInitCoordinator();
                if (error != null)
                {
                    return LibraryErrors.EventLoopError.WithAdditionalInformation(
                        error.Description
                    );
                }

                ret = EventMonitor.Start();
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
                return LibraryErrors.UnknownError.WithException(ex);
            }
            finally
            {
                _eventCoordinatorInitialized = ret == HbSuccess.Ok;
            }

            return ret;
        }
    }

    private HbError ReleaseEventCoordinator()
    {
        lock (_libraryLock)
        {
            if (!_eventCoordinatorInitialized)
                return HbSuccess.Ok;

            try
            {
                return EventMonitor.Stop();
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
                return LibraryErrors.UnknownError.WithException(ex);
            }
            finally
            {
                _eventCoordinatorInitialized = false;
            }
        }
    }

    private HbError ReleaseInternal()
    {
        try
        {
            LibraryShim.Release();
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return LibraryErrors.UnknownError;
        }

        return HbSuccess.Ok;
    }
}
