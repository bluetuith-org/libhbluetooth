namespace HBluetoothLib.Base.Logging;

public static class ExceptionLogger
{
    public static void Log(Exception ex)
    {
#if DEBUG_LOG
        SimpleLogger.Log($"{ex}", "ERROR");
#endif
    }
}
