namespace EssSharp
{
    /// <summary>
    /// The settings of the antivirus server that scans the files loaded into Essbase. The antivirus server must support ICAP.
    /// </summary>
    public class EssFileScannerSettings
    {
        /// <summary>
        /// Whether files are scanned.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// The host name of the antivirus server. A server without one reports an empty name.
        /// </summary>
        public string Host { get; set; }

        /// <summary>
        /// The port of the antivirus server. A server without one reports -1. A port of 0 is not sent.
        /// </summary>
        public int Port { get; set; }
    }
}
