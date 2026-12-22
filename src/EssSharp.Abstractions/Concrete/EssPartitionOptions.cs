using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// Describes a partition of a cube, to make one, to validate or count one that is not made yet, or to change one. The cube that the partition
    /// is made on takes the data of the areas from the source cube.
    /// </summary>
    /// <remarks>
    /// The server takes the whole definition when a partition is changed (see <see cref="IEssPartition.Update(EssPartitionOptions)"/>), so what these
    /// options leave out is cleared, except the user names and passwords and the server names, which the partition keeps. A change cannot give a
    /// connection: the partition keeps the one that it was made with.
    /// </remarks>
    public class EssPartitionOptions
    {
        #region Constructors

        /// <summary />
        public EssPartitionOptions() { }

        /// <summary />
        /// <param name="partitionType">The kind of the partition.</param>
        /// <param name="sourceApplicationName">The application of the source cube.</param>
        /// <param name="sourceCubeName">The source cube.</param>
        public EssPartitionOptions( EssPartitionType partitionType, string sourceApplicationName, string sourceCubeName )
        {
            PartitionType         = partitionType;
            SourceApplicationName = sourceApplicationName;
            SourceCubeName        = sourceCubeName;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the kind of the partition. A partition cannot be made without it.
        /// </summary>
        public EssPartitionType PartitionType { get; set; }

        /// <summary>
        /// Gets or sets the application of the source cube of a transparent or replicated partition.
        /// </summary>
        public string SourceApplicationName { get; set; }

        /// <summary>
        /// Gets or sets the source cube of a transparent or replicated partition.
        /// </summary>
        public string SourceCubeName { get; set; }

        /// <summary>
        /// Gets or sets the name by which the server reaches the server of the source cube, as a host and agent port (<c>host:1423</c>) or the address
        /// of an agent. When none is given, the server takes the host by which this client reached it, so give one when the server cannot resolve that
        /// host, or when the source is on another server. The server keeps the name in its own form, and a change to a partition keeps it.
        /// </summary>
        public string SourceServerName { get; set; }

        /// <summary>
        /// Gets or sets the user that the partition signs in to the source cube as. It is given with <see cref="SourcePassword"/>.
        /// </summary>
        public string SourceUserName { get; set; }

        /// <summary>
        /// Gets or sets the password of <see cref="SourceUserName"/>.
        /// </summary>
        public string SourcePassword { get; set; }

        /// <summary>
        /// Gets or sets the connection that reaches the source cube, in place of <see cref="SourceUserName"/> and <see cref="SourcePassword"/>. The server
        /// then treats the source as being on another instance, and requires <see cref="TargetUserName"/> and <see cref="TargetPassword"/> as well.
        /// </summary>
        public string SourceConnectionName { get; set; }

        /// <summary>
        /// Gets or sets whether <see cref="SourceConnectionName"/> is a connection of the application of the cube that the partition is made on, and not
        /// one of the server.
        /// </summary>
        public bool IsSourceConnectionApplicationLevel { get; set; }

        /// <summary>
        /// Gets or sets the name by which the server of the source cube reaches the server of the cube that the partition is made on, as
        /// <see cref="SourceServerName"/> names that of the source. When none is given, the server takes the host by which this client reached it.
        /// </summary>
        public string TargetServerName { get; set; }

        /// <summary>
        /// Gets or sets the user that the partition signs in to the cube that holds it as. It is given with <see cref="TargetPassword"/>.
        /// </summary>
        public string TargetUserName { get; set; }

        /// <summary>
        /// Gets or sets the password of <see cref="TargetUserName"/>.
        /// </summary>
        public string TargetPassword { get; set; }

        /// <summary>
        /// Gets or sets the description of the partition.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the areas of the partition. A partition needs at least one.
        /// </summary>
        public List<EssPartitionArea> Areas { get; set; } = new List<EssPartitionArea>();

        /// <summary>
        /// Gets or sets the mappings of members that hold for every area.
        /// </summary>
        public List<EssPartitionMapping> Mappings { get; set; } = new List<EssPartitionMapping>();

        /// <summary>
        /// Gets or sets the datasource of a federated partition.
        /// </summary>
        public string DatasourceName { get; set; }

        /// <summary>
        /// Gets or sets whether <see cref="DatasourceName"/> is a datasource of the application, and not one of the server.
        /// </summary>
        public bool IsDatasourceApplicationLevel { get; set; }

        /// <summary>
        /// Gets or sets the pivot dimension of a federated partition, which may be the measures dimension but does not have to be.
        /// </summary>
        public string MeasuresDimensionName { get; set; }

        /// <summary>
        /// Gets or sets the columns of the datasource of a federated partition, by the name of the member or dimension of the cube that each is for.
        /// </summary>
        public Dictionary<string, string> ColumnNames { get; set; } = new Dictionary<string, string>();

        #endregion

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssPartitionOptions)} {{ {nameof(PartitionType)} = {PartitionType}, {nameof(SourceApplicationName)} = {SourceApplicationName}, {nameof(SourceCubeName)} = {SourceCubeName}, {nameof(DatasourceName)} = {DatasourceName} }}";
    }
}
