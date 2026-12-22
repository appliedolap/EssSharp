namespace EssSharp
{
    /// <summary>
    /// The credential with which the database calls an embedding model. See <see cref="IEssDatasourceConnection.CreateAiVectorCredential"/>.
    /// </summary>
    public class EssAiVectorCredential : EssAiSigningKeyCredential
    {
        /// <summary>
        /// Returns or sets the URL of the embedding service.
        /// </summary>
        public string Url { get; set; }

        /// <summary>
        /// Returns or sets the name of the embedding model.
        /// </summary>
        public string EmbedModel { get; set; }
    }
}
