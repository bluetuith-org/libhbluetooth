using DotNext.Buffers;
using WmiLight;

namespace HBluetoothLib.Platform.Windows.EventMonitors.Watchers;

internal sealed partial class RegistryWatcher
{
    private readonly WmiConnection _connection;

    private readonly WmiEventWatcher _eventWatcher;

    private readonly EventHandler<WmiEventArrivedEventArgs> _onChange;

    internal RegistryWatcher(
        string hive,
        string rootPath,
        EventHandler<WmiEventArrivedEventArgs> onChange
    )
    {
        var query =
            $@"SELECT * FROM RegistryTreeChangeEvent WHERE Hive = '{hive}' AND RootPath = '{rootPath.Replace(@"\", @"\\")}'";

        _connection = new WmiConnection();
        _eventWatcher = _connection.CreateEventWatcher(query);
        _onChange = onChange;
    }

    internal RegistryWatcher(
        string hive,
        string keyPath,
        string[] valueNames,
        EventHandler<WmiEventArrivedEventArgs> onChange
    )
    {
        using var sb = new BufferWriterSlim<char>(100);
        sb.Write($@"SELECT * FROM RegistryValueChangeEvent ");

        sb.Write("WHERE Hive = '");
        sb.Write(hive);
        sb.Write("' ");

        sb.Write("AND KeyPath = '");
        sb.Write(keyPath.Replace(@"\", @"\\"));
        sb.Write("' ");

        var count = 0;

        sb.Write("AND (");
        foreach (var valueName in valueNames)
        {
            if (count > 0)
            {
                sb.Write(" OR ");
            }

            sb.Write($@"ValueName = '");
            sb.Write(valueName);
            sb.Write("'");

            count++;
        }
        sb.Write(")");

        _connection = new WmiConnection();
        _eventWatcher = _connection.CreateEventWatcher(sb.ToString());
        _onChange = onChange;
    }

    public bool IsRunning { get; private set; }

    public bool IsCreated => _connection != null && _eventWatcher != null;

    public bool Start()
    {
        _eventWatcher.EventArrived += _onChange;
        _eventWatcher.Start();
        IsRunning = true;

        return true;
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;

        _eventWatcher.EventArrived -= _onChange;
        _eventWatcher.Stop();
        _connection.Close();
    }

    public void Dispose()
    {
        try
        {
            IsRunning = false;

            _eventWatcher.EventArrived -= _onChange;
            _eventWatcher?.Dispose();
            _connection?.Dispose();
        }
        catch { }
    }
}
