using System.Collections.Concurrent;
using System.Threading.Channels;

namespace DcsTtsRelay
{
    /// <summary>
    /// One queue (and one worker task) per frequency: messages on the same frequency are spoken one after the
    /// other, in order; different frequencies (Marshal 305 / LSO 264 / ...) speak at the same time.
    /// 2026-11-27: the RELAY owns the waiting (it knows when a message has really finished -- the exe exits);
    /// DCS sends at once. Stop(speaker) drops that speaker's waiting messages and kills the one playing.
    /// </summary>
    internal sealed class SpeechQueue(ExternalAudioRunner runner) : IDisposable
    {
        private readonly ConcurrentDictionary<string, Channel<SpeechRequest>> _queues = new();
        private readonly ConcurrentDictionary<string, (SpeechRequest Req, CancellationTokenSource Cts)> _playing = new();
        private readonly ConcurrentDictionary<string, long> _stoppedUpTo = new(StringComparer.OrdinalIgnoreCase);
        private long _stopAllUpTo;
        private long _seq;
        private readonly CancellationTokenSource _cts = new();

        public int Spoken => _spoken;
        private int _spoken;

        private static string SpeakerKey(SpeechRequest r) => r.Speaker ?? r.Name ?? "";
        /// <summary>Requests with Seq at or below this were stopped (for this speaker, or for everybody).</summary>
        private long StoppedUpTo(string speaker) =>
            Math.Max(Interlocked.Read(ref _stopAllUpTo), _stoppedUpTo.TryGetValue(speaker, out long s) ? s : 0);

        public void Enqueue(SpeechRequest req)
        {
            req.Seq = Interlocked.Increment(ref _seq);
            Channel<SpeechRequest> ch = _queues.GetOrAdd(req.QueueKey, key =>
            {
                Channel<SpeechRequest> c = Channel.CreateUnbounded<SpeechRequest>(new UnboundedChannelOptions { SingleReader = true });
                _ = Task.Run(() => WorkerAsync(key, c.Reader, _cts.Token));
                RelayLog.Write($"queue opened: {key}");
                return c;
            });
            ch.Writer.TryWrite(req);
        }

        /// <summary>Cuts off a speaker (null / empty = everybody): waiting messages are dropped, playing ones killed.</summary>
        public void Stop(string? speaker)
        {
            int killed = 0;
            long upTo = Interlocked.Read(ref _seq); // everything that arrived so far
            if( string.IsNullOrEmpty(speaker) )
                Interlocked.Exchange(ref _stopAllUpTo, upTo);
            else
                _stoppedUpTo[speaker] = upTo;
            foreach( var (key, item) in _playing )
            {
                if( string.IsNullOrEmpty(speaker) || string.Equals(SpeakerKey(item.Req), speaker, StringComparison.OrdinalIgnoreCase) )
                {
                    try { item.Cts.Cancel(); killed++; } catch { /* finished meanwhile */ }
                }
            }
            RelayLog.Write($"STOP {(string.IsNullOrEmpty(speaker) ? "everybody" : speaker)}: {killed} playing cut off, waiting ones dropped");
        }

        private async Task WorkerAsync(string key, ChannelReader<SpeechRequest> reader, CancellationToken ct)
        {
            try
            {
                await foreach( SpeechRequest req in reader.ReadAllAsync(ct) )
                {
                    if( req.Seq <= StoppedUpTo(SpeakerKey(req)) )
                    {
                        RelayLog.Write($"dropped (stopped): {req}");
                        continue;
                    }
                    using CancellationTokenSource one = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    _playing[key] = (req, one);
                    try
                    {
                        await runner.SpeakAsync(req, one.Token);
                    }
                    finally
                    {
                        _playing.TryRemove(key, out _);
                    }
                    Interlocked.Increment(ref _spoken);
                }
            }
            catch( OperationCanceledException )
            {
                // shutting down
            }
            catch( Exception ex )
            {
                RelayLog.Write($"queue {key} stopped: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            foreach( Channel<SpeechRequest> ch in _queues.Values )
                ch.Writer.TryComplete();
            _cts.Dispose();
        }
    }
}
