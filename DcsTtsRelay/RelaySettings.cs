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

        /// <summary>2026-12-07: Google TTS key (service-account JSON). Missing = Windows voices as before.</summary>
        public string GoogleCredentialsFile { get; set; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GreenFlashSoftware", "DcsTtsRelay", "google-tts.json");
        /// <summary>2026-12-07: Google voice per speaker (SpeechRequest.Speaker); "Default" for any other.</summary>
        public Dictionary<string, string> GoogleVoices { get; set; } = new()
        {
            ["Default"] = "en-US-Neural2-C",
            ["Mission"] = "en-US-Neural2-F",  // briefer (was Catherine)
            ["Magic"]   = "en-GB-Neural2-A",  // AWACS (was Hazel, British)
            ["Carrier"] = "en-US-Neural2-J",  // carrier (was Mark)
        };
        /// <summary>2026-12-07: true when the Google key file is there.</summary>
        public bool UseGoogle => File.Exists(GoogleCredentialsFile);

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
