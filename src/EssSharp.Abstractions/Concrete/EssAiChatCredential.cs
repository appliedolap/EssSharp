namespace EssSharp
{
    /// <summary>
    /// The credential with which the database calls a chat model. See <see cref="IEssDatasourceConnection.CreateAiChatCredential"/>.
    /// </summary>
    public class EssAiChatCredential : EssAiSigningKeyCredential
    {
        /// <summary>
        /// Returns or sets the name of the chat model.
        /// </summary>
        public string ChatModel { get; set; }
    }
}
