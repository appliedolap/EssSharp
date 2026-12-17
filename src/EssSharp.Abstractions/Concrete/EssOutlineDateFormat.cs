namespace EssSharp
{
    /// <summary>
    /// A format that a cube's outline can write a date in.
    /// </summary>
    public class EssOutlineDateFormat
    {
        /// <summary />
        /// <param name="format">The name of the format, such as <c>yyyy-mm-dd</c>.</param>
        /// <param name="example">The date that the server answered the request on, written in the format.</param>
        public EssOutlineDateFormat( string format, string example )
        {
            Format  = format;
            Example = example;
        }

        /// <summary>
        /// The name of the format, such as <c>yyyy-mm-dd</c>.
        /// </summary>
        public string Format { get; }

        /// <summary>
        /// The date that the server answered the request on, written in the format.
        /// </summary>
        public string Example { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssOutlineDateFormat)} {{ {nameof(Format)} = {Format}, {nameof(Example)} = {Example} }}";
    }
}
