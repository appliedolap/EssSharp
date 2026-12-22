namespace EssSharp
{
    /// <summary>
    /// The settings of an e-mail server, SMTP or IMAP, that the server uses for the e-mails of the scenario workflow.
    /// </summary>
    public class EssEmailServerSettings
    {
        /// <summary>
        /// The host name of the e-mail server.
        /// </summary>
        public string Host { get; set; }

        /// <summary>
        /// The port of the e-mail server. A port of 0 is not sent.
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// The e-mail address that signs on to the e-mail server.
        /// </summary>
        public string User { get; set; }

        /// <summary>
        /// The password of the e-mail address. It is sent as it is given.
        /// </summary>
        public string Password { get; set; }

        /// <summary>
        /// The folder of the settings, as the server names it.
        /// </summary>
        public string Folder { get; set; }

        /// <summary>
        /// The message action of the settings, as the server names it.
        /// </summary>
        public string MessageAction { get; set; }

        /// <summary>
        /// The message location of the settings, as the server names it.
        /// </summary>
        public string MessageLocation { get; set; }
    }
}
