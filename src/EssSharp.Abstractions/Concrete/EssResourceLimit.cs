namespace EssSharp
{
    /// <summary>
    /// How much of a resource of the machine of the server is available, and the limit set on it.
    /// </summary>
    public class EssResourceLimit
    {
        /// <summary />
        /// <param name="id">The ID of the resource, such as <c>DISK</c> or <c>RAM</c>.</param>
        /// <param name="available">How much of the resource is available, in the server's own unit.</param>
        /// <param name="limit">The limit set on the resource.</param>
        public EssResourceLimit( string id, long available, long limit )
        {
            Id        = id;
            Available = available;
            Limit     = limit;
        }

        /// <summary>
        /// The ID of the resource, such as <c>DISK</c> or <c>RAM</c>.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// How much of the resource is available, in the server's own unit.
        /// </summary>
        public long Available { get; }

        /// <summary>
        /// The limit set on the resource.
        /// </summary>
        public long Limit { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssResourceLimit)} {{ {nameof(Id)} = {Id}, {nameof(Available)} = {Available}, {nameof(Limit)} = {Limit} }}";
    }
}
