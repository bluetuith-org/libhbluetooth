using HBluetoothLib.Platform;

namespace HBluetoothLib;

internal static class CurrentPlatform
{
    internal static INativeMethods Methods { get; }

    static CurrentPlatform() =>
#if OSX
        Methods = new HBluetoothLib.Platform.macOS.MainMethods();
#elif WINDOWS
        Methods = new HBluetoothLib.Platform.Windows.MainMethods();
#else
#error Platform not supported
#endif
}
