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
        public async Task SpeakAsync(SpeechRequest req, CancellationToken ct)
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
            if( !string.IsNullOrWhiteSpace(req.Voice) )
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
            psi.ArgumentList.Add("-t"); psi.ArgumentList.Add(req.Text);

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
                    RelayLog.Write($"spoken in {sw.Elapsed.TotalSeconds:0.0} s (exit {p.ExitCode}): {req}");
            }
            catch( Exception ex )
            {
                RelayLog.Write($"ERROR speaking {req}: {ex.Message}");
            }
        }
    }
}
