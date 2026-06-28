namespace HBluetoothLib.Base.Logging;

public static class SimpleLogger
{
#if DEBUG_LOG
#warning Logging is enabled. Disable this feature on release.
    private static readonly string LogDirectory = Path.Combine(
        Directory.GetCurrentDirectory(),
        "logs"
    );
    private static readonly string LogFilePath = Path.Combine(LogDirectory, "app_log.txt");
    private static readonly Lock StreamLock = new();

    private static FileStream _file;
#endif

    public static void Log(string message, string level = "INFO")
    {
#if DEBUG_EXCEPTIONS
        lock (StreamLock)
        {
            if (_file == null)
            {
                if (!Directory.Exists(LogDirectory))
                {
                    Directory.CreateDirectory(LogDirectory);
                }

                _file = new FileStream(
                    LogFilePath,
                    FileMode.Create,
                    FileAccess.ReadWrite,
                    FileShare.ReadWrite
                );
            }

            try
            {
                using StreamWriter writer = new StreamWriter(_file, null, -1, true);
                string timestamp = DateTime.Now.ToString("yyyy-MM-day HH:mm:ss");
                writer.WriteLine($"[{timestamp}] [{level.ToUpper()}] {message}");
            }
            catch
            {
                // ignored
            }
        }
#endif
    }
}
