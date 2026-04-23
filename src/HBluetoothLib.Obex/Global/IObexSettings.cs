namespace HBluetoothLib.Obex.Global;

public interface IObexSettings
{
    const string Name = "hbluetoothlib";

    string RootCacheDirectory { get; }
    string AppCacheDirectory => Path.Combine(RootCacheDirectory, Name);
}
