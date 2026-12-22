namespace EssSharp
{
    /// <summary>
    /// A member of the source cube of a partition, and the member of the other cube that stands for it.
    /// </summary>
    public class EssPartitionMapping
    {
        /// <summary />
        public EssPartitionMapping() { }

        /// <summary />
        /// <param name="sourceMember">The member of the source cube.</param>
        /// <param name="targetMember">The member of the cube that holds the partition.</param>
        public EssPartitionMapping( string sourceMember, string targetMember )
        {
            SourceMember = sourceMember;
            TargetMember = targetMember;
        }

        /// <summary>
        /// Gets or sets the member of the source cube.
        /// </summary>
        public string SourceMember { get; set; }

        /// <summary>
        /// Gets or sets the member of the cube that holds the partition.
        /// </summary>
        public string TargetMember { get; set; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssPartitionMapping)} {{ {nameof(SourceMember)} = {SourceMember}, {nameof(TargetMember)} = {TargetMember} }}";
    }
}
