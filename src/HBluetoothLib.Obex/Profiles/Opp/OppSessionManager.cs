using DotNext.Threading;
using HBluetoothLib.Base.Errors;
using HBluetoothLib.Base.Events;
using HBluetoothLib.Base.Events.EventMonitors;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Helpers;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using HBluetoothLib.Obex.Global;
using HBluetoothLib.Obex.Global.Session;
using Proto.Promises;
using Timer = System.Timers.Timer;

namespace HBluetoothLib.Obex.Profiles.Opp;

public sealed class OppSessionManager
{
    private readonly IObexManager _stack;
    private readonly OppSessions _sessions;
    private readonly OppSystemMonitor _systemMonitor;

    private readonly string _transferCacheDir;

    public OppSessionManager(IObexManager stack)
    {
        _stack = stack;

        _sessions = new OppSessions(stack);
        _transferCacheDir = Path.Combine(stack.AppCacheDirectory, "transfers");

        _systemMonitor = new OppSystemMonitor(this, stack);
    }

    public async Promise<HbError> StartFileTransferSessionAsync(DeviceId deviceId)
    {
        try
        {
            var sessionId = ObexSessionId.CreateFromDeviceId(deviceId);

            if (_sessions.GetClientSession(sessionId, out _, out _))
            {
                return ObexErrors.OppOperationInProgress;
            }

            return await _sessions.StartAsync(
                sessionId,
                new OppClientSession(
                    new OppClientSessionProperties(_stack.Monitor.NativeEventHandler)
                )
            );
        }
        catch (OperationCanceledException)
        {
            return ObexErrors.OppOperationCancelled;
        }
        catch (Exception e)
        {
            ExceptionLogger.Log(e);

            return ObexErrors.OppDeviceTransferError.WithException(e);
        }
    }

    public (OppData, HbError) QueueFileSend(DeviceId deviceId, string filepath) =>
        !_sessions.GetClientSession(
            ObexSessionId.CreateFromDeviceId(deviceId),
            out var client,
            out var error
        )
            ? (null, error)
            : client.QueueFileSend(filepath);

    public async Promise<HbError> StopFileTransferSessionAsync(DeviceId deviceId) =>
        await _sessions.StopAsync(ObexSessionId.CreateFromDeviceId(deviceId));

    public async Promise<HbError> CancelFileTransferSessionAsync(DeviceId deviceId)
    {
        var sessionId = ObexSessionId.CreateFromDeviceId(deviceId);

        if (!_sessions.GetClientSession(sessionId, out var client, out var error))
        {
            _ = _sessions.GetServerTransferSession(sessionId, out var serverTransfer, out error);
            if (serverTransfer != null)
            {
                _ = await serverTransfer.CancelTransferAsync();
            }

            return error;
        }

        if (client != null)
        {
            _ = await client.CancelTransferAsync();
        }

        return error;
    }

    public async Promise<HbError> StartFileTransferServerAsync(
        BluetoothAddress adapterAddress,
        string destinationDirectory = ""
    ) => await _systemMonitor.StartServerForUserAsync(adapterAddress, destinationDirectory);

    public async Promise<HbError> StopFileTransferServerAsync(BluetoothAddress adapterAddress) =>
        await _systemMonitor.StopServerForUserAsync(adapterAddress);

    private sealed class OppSystemMonitor : EventMonitorObserver
    {
        private readonly OppSessionManager _sessionManager;
        private readonly IObexManager _manager;

        private readonly AsyncLock _oppServerLock = AsyncLock.Semaphore(new SemaphoreSlim(1, 1));
        private string _destinationDirectory;

        private AtomicValue<bool> _shouldAutoStart;
        private AtomicValue<bool> _hasStarted;
        private AtomicValue<bool> _stateToSet;
        private AtomicValue<BluetoothAddress> _adapterAddress;

        private readonly Timer _timer;

        public OppSystemMonitor(OppSessionManager sessionManager, IObexManager manager)
            : base(manager.Monitor)
        {
            _sessionManager = sessionManager;
            _manager = manager;

            _timer = new Timer(TimeSpan.FromSeconds(1));
            _timer.Elapsed += Timer_Elapsed;
            _timer.AutoReset = false;

            manager.Monitor.AddObserver(this);
        }

        public override void AdapterEventHandler(
            EventAction action,
            ref readonly AdapterData adapterEvent
        )
        {
            if (
                (action == EventAction.Removed || adapterEvent.IsPowered == false)
                && adapterEvent.Address == _adapterAddress.Value
                && _hasStarted.Value
            )
            {
                _stateToSet.Value = false;
                ResetTimer();

                return;
            }

            if (
                (action == EventAction.Added || adapterEvent.IsPowered == true)
                && adapterEvent.Address == _adapterAddress.Value
                && _shouldAutoStart.Value
            )
            {
                _stateToSet.Value = true;
                ResetTimer();
            }
        }

        public async Promise<HbError> StartServerForUserAsync(
            BluetoothAddress address,
            string destinationDirectory
        )
        {
            if (address == _adapterAddress.Value && _hasStarted.Value)
            {
                return ObexErrors.OppOperationInProgress;
            }

            var error = await StartServerAsync(address, false, destinationDirectory);
            if (error == HbSuccess.Ok)
            {
                _destinationDirectory = destinationDirectory;

                _adapterAddress.Value = address;

                _hasStarted.Value = true;
                _shouldAutoStart.Value = true;
            }

            return error;
        }

        public async Promise<HbError> StopServerForUserAsync(BluetoothAddress address)
        {
            if (address == _adapterAddress.Value && !_hasStarted.Value)
            {
                return HbSuccess.Ok;
            }

            try
            {
                return await StopServerAsync(address);
            }
            finally
            {
                if (address == _adapterAddress.Value)
                {
                    _destinationDirectory = null;
                    _adapterAddress = default;

                    _hasStarted.Value = false;
                    _shouldAutoStart.Value = false;
                }
            }
        }

        private async Promise<HbError> StartServerAsync(
            BluetoothAddress address,
            bool forceReset,
            string destinationDirectory = ""
        )
        {
            if (string.IsNullOrEmpty(destinationDirectory))
            {
                destinationDirectory = _sessionManager._transferCacheDir;
            }

            var holder = await _oppServerLock.AcquireAsync(CancellationToken.None);
            using var h = holder;

            try
            {
                if (!Path.Exists(destinationDirectory))
                {
                    _ = Directory.CreateDirectory(destinationDirectory);
                }
            }
            catch (Exception ex)
            {
                ExceptionLogger.Log(ex);
                return ObexErrors.OppGenericError.WithException(ex);
            }

            var sessionId = ObexSessionId.CreateFromAdapterAddress(address);

            if (_sessionManager._sessions.GetServerSession(sessionId, out var session, out _))
            {
                if (!forceReset)
                {
                    return ObexErrors.OppOperationInProgress;
                }

                await session.StopAsync();
            }

            var error = await _sessionManager._sessions.StartAsync(
                sessionId,
                new OppServerSession(
                    new OppServerSessionProperties(
                        _manager.Monitor.NativeEventHandler,
                        destinationDirectory
                    )
                )
            );

            return error;
        }

        private async Promise<HbError> StopServerAsync(BluetoothAddress address)
        {
            var holder = await _oppServerLock.AcquireAsync(CancellationToken.None);
            using var _ = holder;

            return await _sessionManager._sessions.StopAsync(
                ObexSessionId.CreateFromAdapterAddress(address)
            );
        }

        private void Timer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (_stateToSet.Value)
            {
                AsyncTaskHelper.RunAndForget(
                    (instance: this, addr: _adapterAddress.Value, dst: _destinationDirectory),
                    static async t => await t.instance.StartServerAsync(t.addr, true, t.dst)
                );
            }
            else
            {
                AsyncTaskHelper.RunAndForget(
                    (instance: this, addr: _adapterAddress.Value),
                    static async t => await t.instance.StopServerAsync(t.addr)
                );
            }
        }

        private void ResetTimer()
        {
            _timer.Stop();
            _timer.Start();
        }

        public override void Stop()
        {
            if (_adapterAddress.Value != default)
            {
                _ = AsyncTaskHelper.RunSync(
                    (instance: this, addr: _adapterAddress.Value),
                    static async t => await t.instance.StopServerAsync(t.addr)
                );
            }
        }

        public override void Dispose() { }
    }
}
