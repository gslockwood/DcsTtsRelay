using System.Text.Json;

namespace DcsTtsRelay
{
    /// <summary>
    /// Settings from DcsTtsRelay.json next to the exe (defaults if the file is missing or bad).
    /// </summary>
    internal sealed class RelaySettings
    {
        public int UdpPort { get; set; } = 5019;
        public string ExternalAudioExe { get; set; } =
            @"E:\Program Files\DCS-SimpleRadio-Standalone\ExternalAudio\DCS-SR-ExternalAudio.exe";
        public int SrsPort { get; set; } = 5002;
        public int SpeechTimeoutSec { get; set; } = 60;
        /// <summary>true = a log line for every message received and spoken; false = start-up, errors, timeouts, stops only.</summary>
        public bool LogEachMessage { get; set; } = false;

        public static RelaySettings Load()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "DcsTtsRelay.json");
            try
            {
                if( File.Exists(path) )
                    return JsonSerializer.Deserialize<RelaySettings>(File.ReadAllText(path)) ?? new RelaySettings();
            }
            catch( Exception ex )
            {
                RelayLog.Write($"Settings: cannot read {path} -- defaults used ({ex.Message})");
            }
            return new RelaySettings();
        }
    }
}
