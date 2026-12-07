using System.Diagnostics;
using System.Globalization;

namespace DcsTtsRelay
{
    /// <summary>
    /// Speaks one request by running DCS-SR-ExternalAudio.exe with NO window (CreateNoWindow) and waits for it
    /// to finish (the exe returns when the speech has played). Arguments as MOOSE MSRS:_GetCommand builds them.
    /// </summary>
    internal sealed class ExternalAudioRunner(RelaySettings settings)
    {
        /// <param name="windowsOnly">2026-12-07: true = no Google (the retry after a Google failure)</param>
        public async Task SpeakAsync(SpeechRequest req, CancellationToken ct, bool windowsOnly = false)
        {
            if( string.IsNullOrWhiteSpace(req.Text) )
                return;
            if( !File.Exists(settings.ExternalAudioExe) )
            {
                RelayLog.Write($"ERROR: ExternalAudio exe not found: {settings.ExternalAudioExe}");
                return;
            }

            ProcessStartInfo psi = new()
            {
                FileName = settings.ExternalAudioExe,
                WorkingDirectory = Path.GetDirectoryName(settings.ExternalAudioExe)!,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            // ArgumentList quotes each argument itself (texts with spaces / quotes are safe)
            psi.ArgumentList.Add("-f"); psi.ArgumentList.Add(req.Freq);
            psi.ArgumentList.Add("-m"); psi.ArgumentList.Add(req.Modulation);
            psi.ArgumentList.Add("-c"); psi.ArgumentList.Add(req.Coalition.ToString(CultureInfo.InvariantCulture));
            psi.ArgumentList.Add("-p"); psi.ArgumentList.Add(settings.SrsPort.ToString(CultureInfo.InvariantCulture));
            psi.ArgumentList.Add("-n"); psi.ArgumentList.Add(req.Name);
            if( req.Volume is double v )
            {
                psi.ArgumentList.Add("-v"); psi.ArgumentList.Add(v.ToString("0.0", CultureInfo.InvariantCulture));
            }
            bool google = settings.UseGoogle && !windowsOnly; // 2026-12-07: Google voice by speaker
            if( google )
            {
                psi.ArgumentList.Add("-G"); psi.ArgumentList.Add(settings.GoogleCredentialsFile);
                string key = req.Speaker ?? "Default";
                string gv = !string.IsNullOrWhiteSpace(req.GoogleVoice) ? req.GoogleVoice! // 2026-12-07: Lua's choice first
                    : settings.GoogleVoices.TryGetValue(key, out var v1) ? v1
                    : settings.GoogleVoices.TryGetValue("Default", out var v2) ? v2 : "en-US-Neural2-C";
                psi.ArgumentList.Add($"--voice={gv}");
            }
            else if( !string.IsNullOrWhiteSpace(req.Voice) )
            {
                psi.ArgumentList.Add($"--voice={req.Voice}");
            }
            else
            {
                if( !string.IsNullOrWhiteSpace(req.Gender) ) { psi.ArgumentList.Add("-g"); psi.ArgumentList.Add(req.Gender); }
                if( !string.IsNullOrWhiteSpace(req.Culture) ) { psi.ArgumentList.Add("-l"); psi.ArgumentList.Add(req.Culture); }
            }
            if( req.Speed is double s && Math.Abs(s - 1) > 0.001 )
            {
                psi.ArgumentList.Add("-s"); psi.ArgumentList.Add(s.ToString(CultureInfo.InvariantCulture));
            }
            // 2026-12-07: Google gets SSML (-z): the speaker's speed as a rate, and {PAUSE} marks as real pauses;
            // Windows voices: {PAUSE} -> a comma (a short natural pause)
            if( google )
            {
                psi.ArgumentList.Add("-z");
                psi.ArgumentList.Add("-t"); psi.ArgumentList.Add(BuildSsml(req.Text!, req.Speed));
            }
            else
            {
                psi.ArgumentList.Add("-t"); psi.ArgumentList.Add(req.Text!.Replace("{PAUSE}", ","));
            }

            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                using Process? p = Process.Start(psi);
                if( p == null )
                {
                    RelayLog.Write($"ERROR: could not start the exe for {req}");
                    return;
                }
                using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                // 2026-12-01: long texts (a briefing with 4 objectives) were cut at 60 s -- the limit grows with the text
                int limitSec = Math.Max(settings.SpeechTimeoutSec, 20 + (req.Text?.Length ?? 0) / 8);
                timeout.CancelAfter(TimeSpan.FromSeconds(limitSec));
                try
                {
                    await p.WaitForExitAsync(timeout.Token);
                }
                catch( OperationCanceledException )
                {
                    try { p.Kill(true); } catch { /* already gone */ }
                    RelayLog.Write(ct.IsCancellationRequested
                        ? $"STOPPED after {sw.Elapsed.TotalSeconds:0.0} s -- killed: {req}"
                        : $"TIMEOUT after {limitSec} s -- killed: {req}");
                    return;
                }
                if( settings.LogEachMessage || p.ExitCode != 0 )
                    RelayLog.Write($"spoken in {sw.Elapsed.TotalSeconds:0.0} s (exit {p.ExitCode}){(google ? " [Google]" : "")}: {req}");
                if( google && p.ExitCode != 0 && !ct.IsCancellationRequested ) // 2026-12-07: Google failed -> Windows voice
                {
                    RelayLog.Write("Google TTS failed (exit " + p.ExitCode + ") -- this line again with the Windows voice");
                    await SpeakAsync(req, ct, windowsOnly: true);
                }
            }
            catch( Exception ex )
            {
                RelayLog.Write($"ERROR speaking {req}: {ex.Message}");
            }
        }

        /// <summary>2026-12-07: text -> SSML for Google. Speed as in Basic.TTS_SPEAKERS (1 = normal, each +1 = +8 %,
        /// e.g. Magic 3 = 116 %); {PAUSE} = a 700 ms break (briefing sections).</summary>
        private static string BuildSsml(string text, double? speed)
        {
            string esc = System.Security.SecurityElement.Escape(text) ?? "";
            esc = esc.Replace("{PAUSE}", "<break time=\"700ms\"/>");
            int rate = (int)Math.Round(Math.Clamp(100 + ((speed ?? 1) - 1) * 8, 60, 160));
            return $"<speak><prosody rate=\"{rate}%\">{esc}</prosody></speak>";
        }
    }
}
