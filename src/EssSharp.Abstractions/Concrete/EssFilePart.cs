namespace EssSharp
{
    /// <summary>
    /// A part of a file that was uploaded in parts, which the server knows by its number and by the entity tag that it gave the part.
    /// </summary>
    public class EssFilePart
    {
        /// <summary />
        /// <param name="number">The number of the part.</param>
        /// <param name="eTag">The entity tag that the server gave the part.</param>
        public EssFilePart( int number, string eTag )
        {
            Number = number;
            ETag   = eTag;
        }

        /// <summary>
        /// The number of the part, which orders the part among those of the file.
        /// </summary>
        public int Number { get; }

        /// <summary>
        /// The entity tag that the server gave the part, which the server checks, with the number, when the upload is committed.
        /// </summary>
        public string ETag { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssFilePart)} {{ {nameof(Number)} = {Number}, {nameof(ETag)} = {ETag} }}";
    }
}
