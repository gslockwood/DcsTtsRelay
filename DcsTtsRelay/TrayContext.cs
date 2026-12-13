using System.Diagnostics;
using System.Text.Json;
using UdpStringServerLibrary;

namespace DcsTtsRelay
{
    /// <summary>
    /// The tray icon and the wiring: UDP server (UdpStringServerLibrary) -> JSON -> SpeechQueue -> ExternalAudio.
    /// Commands: "say" (speak) and "stop" (cut a speaker off). Menu: Test message / Stop all / Open log / Exit. The tooltip shows the port and how many messages were spoken.
    /// </summary>
    internal sealed class TrayContext : ApplicationContext
    {
        private readonly RelaySettings _settings;
        private readonly SpeechQueue _queue;
        private readonly UdpStringServer _server;
        private readonly NotifyIcon _icon;
        private readonly System.Windows.Forms.Timer _tooltipTimer;
        private int _received;

        public TrayContext()
        {
            RelayLog.Start();
            _settings = RelaySettings.Load();
            _queue = new SpeechQueue(new ExternalAudioRunner(_settings));

            _server = new UdpStringServer(_settings.UdpPort);
            _server.MessageReceived += OnMessage;
            _server.Start();
            RelayLog.Write($"listening on UDP {_settings.UdpPort}; exe {_settings.ExternalAudioExe}; SRS port {_settings.SrsPort}");
            RelayLog.Write(_settings.UseGoogle // 2026-12-07
                ? $"Google TTS: ON (key {_settings.GoogleCredentialsFile})"
                : $"Google TTS: off (no key at {_settings.GoogleCredentialsFile}) -- Windows voices");

            ContextMenuStrip menu = new();
            menu.Items.Add("Test message (305 AM, Blue)", null, (_, _) => _queue.Enqueue(new SpeechRequest
            {
                Text = "DCS TTS relay test. One, two, three.", Freq = "305", Modulation = "AM", Coalition = 2,
                Name = "TTS Relay", Gender = "male", Culture = "en-US",
            }));
            menu.Items.Add("Stop all speech", null, (_, _) => _queue.Stop(null));
            menu.Items.Add("Open log", null, (_, _) => OpenLog());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, (_, _) => ExitThread());

            _icon = new NotifyIcon
            {
                Icon = SystemIcons.Information,
                Text = "DCS TTS Relay - " + typeof(TrayContext).Assembly.GetName().Version, // 2026-12-12: the csproj <Version> (tray tooltip)
                ContextMenuStrip = menu,
                Visible = true,
            };
            _icon.DoubleClick += (_, _) => OpenLog();

            _tooltipTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _tooltipTimer.Tick += (_, _) => _icon.Text = $"DCS TTS Relay -- UDP {_settings.UdpPort}, {_received} in / {_queue.Spoken} spoken";
            _tooltipTimer.Start();
        }

        private void OnMessage(object? sender, MessageReceivedEventArgs e)
        {
            Interlocked.Increment(ref _received);
            try
            {
                SpeechRequest? req = JsonSerializer.Deserialize<SpeechRequest>(e.Message ?? "");
                if( req != null && string.Equals(req.Command, "stop", StringComparison.OrdinalIgnoreCase) )
                {
                    _queue.Stop(req.Speaker); // 2026-11-27: Basic.StopSpeech
                    return;
                }
                if( req == null || string.IsNullOrWhiteSpace(req.Text) )
                {
                    RelayLog.Write($"ignored (no text): {e.Message}");
                    return;
                }
                if( _settings.LogEachMessage )
                    RelayLog.Write($"received: {req}");
                _queue.Enqueue(req);
            }
            catch( Exception ex )
            {
                RelayLog.Write($"bad message ({ex.Message}): {e.Message}");
            }
        }

        private static void OpenLog()
        {
            try { Process.Start(new ProcessStartInfo(RelayLog.FilePath) { UseShellExecute = true }); }
            catch { /* no viewer */ }
        }

        protected override void ExitThreadCore()
        {
            RelayLog.Write("exit");
            _tooltipTimer.Stop();
            _icon.Visible = false;
            _icon.Dispose();
            _server.Dispose();
            _queue.Dispose();
            base.ExitThreadCore();
        }
    }
}
