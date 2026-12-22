namespace EssSharp
{
    /// <summary>
    /// The API signing key with which the database calls an OCI Generative AI service: what an AI chat credential and an AI vector
    /// credential both hold.
    /// </summary>
    /// <remarks>Every property is required. The values are sent to the server as they are, and the server does not give them back.
    /// A logger that is set on the connection to the server is given the request's body, with the private key masked.</remarks>
    public abstract class EssAiSigningKeyCredential
    {
        /// <summary>
        /// Returns or sets the OCID of the user whose key it is.
        /// </summary>
        public string UserOcid { get; set; }

        /// <summary>
        /// Returns or sets the OCID of the tenancy.
        /// </summary>
        public string TenancyOcid { get; set; }

        /// <summary>
        /// Returns or sets the OCID of the compartment.
        /// </summary>
        public string CompartmentOcid { get; set; }

        /// <summary>
        /// Returns or sets the private API signing key, for example as one line of base64 without the PEM header and footer.
        /// </summary>
        public string PrivateKey { get; set; }

        /// <summary>
        /// Returns or sets the fingerprint of the key.
        /// </summary>
        public string Fingerprint { get; set; }
    }
}
