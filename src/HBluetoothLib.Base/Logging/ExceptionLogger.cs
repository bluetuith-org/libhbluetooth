namespace HBluetoothLib.Base.Logging;

public static class ExceptionLogger
{
    public static void Log(Exception ex)
    {
#if DEBUG_EXCEPTIONS
#warning Exception logging is enabled. Disable this feature on release.
        SimpleLogger.Log($"{ex}", "ERROR");
#endif
    }
}
