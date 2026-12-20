using System.Text.Json.Serialization;

namespace DcsTtsRelay
{
    /// <summary>
    /// One speech request as DCS sends it (JSON over UDP, MOOSE SOCKET:SendTable adds "server_name").
    /// "command": "say" (default) speaks; "stop" cuts off "speaker" (or everybody if no speaker): the message playing
    /// now and the ones waiting.
    /// Example: {"command":"say","text":"Hello world","freq":"305","mod":"AM","coalition":2,"name":"SRS",
    ///           "voice":"Microsoft Mark Desktop","gender":"male","culture":"en-US","speed":1,"volume":1.0}
    /// </summary>
    internal sealed class SpeechRequest
    {
        [JsonPropertyName("command")] public string? Command { get; set; }
        [JsonPropertyName("text")] public string? Text { get; set; }
        [JsonPropertyName("freq")] public string Freq { get; set; } = "305";
        [JsonPropertyName("mod")] public string Modulation { get; set; } = "AM";
        [JsonPropertyName("coalition")] public int Coalition { get; set; } = 2;
        [JsonPropertyName("name")] public string Name { get; set; } = "SRS";
        [JsonPropertyName("voice")] public string? Voice { get; set; }
        [JsonPropertyName("gender")] public string? Gender { get; set; }
        [JsonPropertyName("culture")] public string? Culture { get; set; }
        [JsonPropertyName("speed")] public double? Speed { get; set; }
        [JsonPropertyName("volume")] public double? Volume { get; set; }
        /// <summary>Who is talking (Basic.TTS_SPEAKERS key, e.g. "Mission"); "stop" cuts this speaker off.</summary>
        [JsonPropertyName("speaker")] public string? Speaker { get; set; }
        /// <summary>2026-12-07: the Google voice Lua chose (Basic.VoiceFor: role / callsign / carrier); null = GoogleVoices map.</summary>
        [JsonPropertyName("gvoice")] public string? GoogleVoice { get; set; }
        /// <summary>2026-12-07: delivery for Google lines -- "urgent" | "panic" | "angry" | "calm" (null = normal).</summary>
        [JsonPropertyName("mood")] public string? Mood { get; set; }

        /// <summary>Arrival number, stamped on enqueue: a later "stop" for this speaker drops the request.</summary>
        [JsonIgnore] public long Seq { get; set; }

        /// <summary>Speech on the same frequency waits its turn; other frequencies speak at the same time.</summary>
        public string QueueKey => $"{Freq}|{Modulation}|{Coalition}";

        public override string ToString() => $"[{Freq} {Modulation} c{Coalition} {Name}{(Speaker != null ? " / " + Speaker : "")}] {Text}";
    }
}
