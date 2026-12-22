namespace EssSharp
{
    /// <summary>
    /// A link that the server gives to something that it serves.
    /// </summary>
    public class EssLink
    {
        /// <summary />
        /// <param name="rel">What the link leads to.</param>
        /// <param name="href">The address of the link.</param>
        /// <param name="method">The HTTP method of the link.</param>
        /// <param name="type">The media type of the link, if the server gives one.</param>
        public EssLink( string rel, string href, string method, string type = null )
        {
            Rel    = rel;
            Href   = href;
            Method = method;
            Type   = type;
        }

        /// <summary>
        /// What the link leads to, such as "latest".
        /// </summary>
        public string Rel { get; }

        /// <summary>
        /// The address of the link, as the server gives it.
        /// </summary>
        public string Href { get; }

        /// <summary>
        /// The HTTP method of the link, such as "GET".
        /// </summary>
        public string Method { get; }

        /// <summary>
        /// The media type of the link, or null if the server gives none.
        /// </summary>
        public string Type { get; }

        /// <inheritdoc />
        public override string ToString() => $"{Rel}: {Method} {Href}";
    }
}
