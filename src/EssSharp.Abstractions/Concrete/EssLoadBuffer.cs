namespace EssSharp
{
    /// <summary>
    /// A data load buffer of an aggregate storage cube, as the server lists it.
    /// </summary>
    public class EssLoadBuffer
    {
        /// <summary />
        public EssLoadBuffer( long bufferId, EssLoadBufferDuplicates? duplicates, EssLoadBufferIgnore? ignore, long resourceUsage )
        {
            BufferId      = bufferId;
            Duplicates    = duplicates;
            Ignore        = ignore;
            ResourceUsage = resourceUsage;
        }

        /// <summary>
        /// The ID of the buffer.
        /// </summary>
        public long BufferId { get; }

        /// <summary>
        /// What the buffer does with more than one value for the same cell, or null when the server does not say.
        /// </summary>
        public EssLoadBufferDuplicates? Duplicates { get; }

        /// <summary>
        /// Which values the buffer leaves out, or null when the server does not say.
        /// </summary>
        public EssLoadBufferIgnore? Ignore { get; }

        /// <summary>
        /// The percentage of the load buffer resources of the cube that the buffer may use.
        /// </summary>
        public long ResourceUsage { get; }
    }
}
