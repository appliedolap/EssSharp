using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// An area of a partition: the cells of the source cube, and the cells of the cube that holds the partition that stand for them.
    /// </summary>
    public class EssPartitionArea
    {
        /// <summary />
        public EssPartitionArea() { }

        /// <summary />
        /// <param name="sourceArea">The area of the source cube, as a member set such as <c>"East"</c> or <c>@IDESCENDANTS("East")</c>.</param>
        /// <param name="targetArea">(optional) The area of the cube that holds the partition. It is <paramref name="sourceArea"/> when none is given.</param>
        public EssPartitionArea( string sourceArea, string targetArea = null )
        {
            SourceArea = sourceArea;
            TargetArea = targetArea ?? sourceArea;
        }

        /// <summary>
        /// Gets or sets the area of the source cube, as a member set such as <c>"East"</c> or <c>@IDESCENDANTS("East")</c>.
        /// </summary>
        public string SourceArea { get; set; }

        /// <summary>
        /// Gets or sets the area of the cube that holds the partition. It must have as many cells as <see cref="SourceArea"/>.
        /// </summary>
        public string TargetArea { get; set; }

        /// <summary>
        /// Gets or sets the mappings of members that hold for this area only (the slices of the area).
        /// </summary>
        public List<EssPartitionMapping> Mappings { get; set; } = new List<EssPartitionMapping>();

        /// <summary>
        /// Returns the number of cells of the source area, as <see cref="IEssCube.GetPartitionCellCounts(EssPartitionOptions)"/> answers it, or null for an
        /// area that was not counted, such as one of a partition that the server lists.
        /// </summary>
        public long? SourceCellCount { get; set; }

        /// <summary>
        /// Returns the number of cells of the area of the cube that holds the partition, as <see cref="IEssCube.GetPartitionCellCounts(EssPartitionOptions)"/>
        /// answers it, or null for an area that was not counted, such as one of a partition that the server lists.
        /// </summary>
        public long? TargetCellCount { get; set; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssPartitionArea)} {{ {nameof(SourceArea)} = {SourceArea}, {nameof(TargetArea)} = {TargetArea} }}";
    }
}
