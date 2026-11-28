namespace DcsTtsRelay
{
    /// <summary>
    /// DCS TTS Relay: a system-tray app that receives text-to-speech requests from DCS mission scripts over UDP
    /// and speaks them on SRS by running DCS-SR-ExternalAudio.exe (hidden). The speech is made HERE, outside DCS,
    /// so DCS's simulation thread never waits for it (HoundTTS made it inside DCS -- the carrier stutter).
    /// </summary>
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // One instance only: a second start just exits.
            using Mutex mutex = new(true, "GreenFlashSoftware.DcsTtsRelay", out bool firstInstance);
            if( !firstInstance )
                return;

            ApplicationConfiguration.Initialize();
            Application.Run(new TrayContext());
            //
        }
    }
}
