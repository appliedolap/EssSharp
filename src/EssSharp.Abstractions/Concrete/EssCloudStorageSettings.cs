namespace EssSharp
{
    /// <summary>
    /// The settings of the object storage of the server, which the server says apply only to a deployment on a cloud database.
    /// </summary>
    public class EssCloudStorageSettings
    {
        /// <summary>
        /// The ID of the user that signs on to the object storage.
        /// </summary>
        public string UserId { get; set; }

        /// <summary>
        /// The fingerprint of the key.
        /// </summary>
        public string Fingerprint { get; set; }

        /// <summary>
        /// The ID of the tenancy.
        /// </summary>
        public string TenantId { get; set; }

        /// <summary>
        /// The region of the object storage.
        /// </summary>
        public string Region { get; set; }

        /// <summary>
        /// The content of the private key.
        /// </summary>
        public string KeyContents { get; set; }

        /// <summary>
        /// The name of the bucket.
        /// </summary>
        public string BucketName { get; set; }

        /// <summary>
        /// The namespace of the bucket.
        /// </summary>
        public string Namespace { get; set; }

        /// <summary>
        /// The passphrase of the private key, or null when the key has none.
        /// </summary>
        public string Passphrase { get; set; }
    }
}
