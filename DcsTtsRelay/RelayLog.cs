namespace DcsTtsRelay
{
    /// <summary>
    /// A plain text log: %LOCALAPPDATA%\GreenFlashSoftware\DcsTtsRelay\DcsTtsRelay.log (restarted each run).
    /// </summary>
    internal static class RelayLog
    {
        private static readonly object _lock = new();

        public static string FilePath { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GreenFlashSoftware", "DcsTtsRelay", "DcsTtsRelay.log");

        public static void Start()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, $"DCS TTS Relay started {DateTime.Now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}");
        }

        public static void Write(string text)
        {
            lock( _lock )
            {
                try
                {
                    File.AppendAllText(FilePath, $"{DateTime.Now:HH:mm:ss.fff}  {text}{Environment.NewLine}");
                }
                catch
                {
                    // logging must never stop the relay
                }
            }
        }
    }
}
