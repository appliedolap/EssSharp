using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A partition that is defined on a cube: it gives areas of the cube the data of a source cube (or of a datasource).
    /// </summary>
    /// <remarks>
    /// The object holds what the server listed when it was read. The server identifies a partition by its kind and its source, so an object whose
    /// partition was deleted, or deleted and made again, stands for whatever partition of that kind and source the cube has now.
    /// </remarks>
    public interface IEssPartition : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the source of the partition, which is <c>application.cube</c>, or the datasource of a federated partition. The server gives a
        /// partition no name.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the cube that the partition is defined on, which takes the data of the areas from the source.
        /// </summary>
        public IEssCube Cube { get; }

        /// <summary>
        /// Returns the kind of the partition.
        /// </summary>
        public EssPartitionType PartitionType { get; }

        /// <summary>
        /// Returns whether the partition is locked.
        /// </summary>
        public bool IsLocked { get; }

        /// <summary>
        /// Returns the server of the source cube, as the server names it, which is an address of an agent, or a host and port for a partition made with
        /// a connection.
        /// </summary>
        public string SourceServerName { get; }

        /// <summary>
        /// Returns the server of <see cref="Cube"/>, as the server names it for the source cube to reach it, when the server holds it.
        /// </summary>
        public string TargetServerName { get; }

        /// <summary>
        /// Returns the application of the source cube.
        /// </summary>
        public string SourceApplicationName { get; }

        /// <summary>
        /// Returns the source cube.
        /// </summary>
        public string SourceCubeName { get; }

        /// <summary>
        /// Returns the user that the partition signs in to the source cube as, when the server holds one.
        /// </summary>
        public string SourceUserName { get; }

        /// <summary>
        /// Returns the user that the partition signs in to <see cref="Cube"/> as, when the server holds one.
        /// </summary>
        public string TargetUserName { get; }

        /// <summary>
        /// Returns the description of the partition.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Returns the datasource of a federated partition.
        /// </summary>
        public string DatasourceName { get; }

        /// <summary>
        /// Returns whether <see cref="DatasourceName"/> is a datasource of the application.
        /// </summary>
        public bool IsDatasourceApplicationLevel { get; }

        /// <summary>
        /// Returns the pivot dimension of a federated partition.
        /// </summary>
        public string MeasuresDimensionName { get; }

        /// <summary>
        /// Returns the areas of the partition. The server does not count their cells when it lists them.
        /// </summary>
        public List<EssPartitionArea> Areas { get; }

        /// <summary>
        /// Returns the mappings of members that hold for every area.
        /// </summary>
        public List<EssPartitionMapping> Mappings { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Deletes the partition, which the server does even when the partition is locked.
        /// </summary>
        /// <exception cref="Exception">The server refused the request, as it does when it has no such partition (HTTP 400).</exception>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the partition, which the server does even when the partition is locked.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refused the request, as it does when it has no such partition (HTTP 400).</exception>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Locks the partition, which the server does at the source cube as well for a transparent or replicated partition. Locking one that is locked
        /// is accepted.
        /// </summary>
        /// <exception cref="Exception">The server refused the request.</exception>
        public void Lock();

        /// <summary>
        /// Asynchronously locks the partition, which the server does at the source cube as well for a transparent or replicated partition. Locking one
        /// that is locked is accepted.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refused the request.</exception>
        public Task LockAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Unlocks the partition. Unlocking one that is not locked is accepted.
        /// </summary>
        /// <exception cref="Exception">The server refused the request.</exception>
        public void Unlock();

        /// <summary>
        /// Asynchronously unlocks the partition. Unlocking one that is not locked is accepted.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refused the request.</exception>
        public Task UnlockAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Copies the data of the areas of a replicated partition from the source cube into <see cref="Cube"/>.
        /// </summary>
        /// <param name="option">(optional) The cells to take.</param>
        /// <exception cref="ArgumentException">The option is not one of its enumeration.</exception>
        /// <exception cref="InvalidOperationException">The partition is not a replicated partition.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>A locked partition is replicated as well. After a change of the areas, take <see cref="EssPartitionReplicateOption.AllCells"/>.</remarks>
        public void ReplicateData( EssPartitionReplicateOption option = EssPartitionReplicateOption.UpdatedCells );

        /// <summary>
        /// Asynchronously copies the data of the areas of a replicated partition from the source cube into <see cref="Cube"/>.
        /// </summary>
        /// <param name="option">(optional) The cells to take.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">The option is not one of its enumeration.</exception>
        /// <exception cref="InvalidOperationException">The partition is not a replicated partition.</exception>
        /// <exception cref="Exception">The server refused the request.</exception>
        /// <remarks>A locked partition is replicated as well. After a change of the areas, take <see cref="EssPartitionReplicateOption.AllCells"/>.</remarks>
        public Task ReplicateDataAsync( EssPartitionReplicateOption option = EssPartitionReplicateOption.UpdatedCells, CancellationToken cancellationToken = default );

        /// <summary>
        /// Changes the partition to what the options describe, and updates the properties of this object to what the server then lists.
        /// </summary>
        /// <param name="options">The definition of the partition. It stands for the whole definition, so the description and mappings that it leaves out
        /// are cleared, while the user names and passwords that it leaves out are kept. It may leave out the kind and the source, or give those of this
        /// partition.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give another kind or source than that of this partition, a connection, only one of a user name
        /// and its password, or a <see cref="EssPartitionOptions.TargetServerName"/> without a <see cref="EssPartitionOptions.TargetUserName"/>.</exception>
        /// <exception cref="Exception">The server refused the request, as it does when there are no areas.</exception>
        /// <remarks>
        /// The server does not check the areas of the change, such as whether they have the same number of cells, so <see cref="Validate"/> it first. A
        /// change leaves the partition unlocked.
        /// </remarks>
        public void Update( EssPartitionOptions options );

        /// <summary>
        /// Asynchronously changes the partition to what the options describe, and updates the properties of this object to what the server then lists.
        /// </summary>
        /// <param name="options">The definition of the partition. It stands for the whole definition, so the description and mappings that it leaves out
        /// are cleared, while the user names and passwords that it leaves out are kept. It may leave out the kind and the source, or give those of this
        /// partition.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give another kind or source than that of this partition, a connection, only one of a user name
        /// and its password, or a <see cref="EssPartitionOptions.TargetServerName"/> without a <see cref="EssPartitionOptions.TargetUserName"/>.</exception>
        /// <exception cref="Exception">The server refused the request, as it does when there are no areas.</exception>
        /// <remarks>
        /// The server does not check the areas of the change, such as whether they have the same number of cells, so <see cref="ValidateAsync"/> it
        /// first. A change leaves the partition unlocked.
        /// </remarks>
        public Task UpdateAsync( EssPartitionOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Validates the partition as it is, or as a change that <see cref="Update(EssPartitionOptions)"/> would make to it. Nothing is changed.
        /// </summary>
        /// <param name="options">(optional) The definition to validate, as <see cref="Update(EssPartitionOptions)"/> takes it. The partition as it was
        /// read is validated when none is given.</param>
        /// <returns>What the server says is wrong, which is nothing for a definition that it finds valid.</returns>
        /// <exception cref="ArgumentException">The options give another kind or source than that of this partition, a connection, only one of a user name
        /// and its password, or a <see cref="EssPartitionOptions.TargetServerName"/> without a <see cref="EssPartitionOptions.TargetUserName"/>.</exception>
        /// <exception cref="Exception">The server refused to validate the definition (HTTP 400), for example one with no areas.</exception>
        public List<EssPartitionValidationMessage> Validate( EssPartitionOptions options = null );

        /// <summary>
        /// Asynchronously validates the partition as it is, or as a change that <see cref="Update(EssPartitionOptions)"/> would make to it. Nothing is
        /// changed.
        /// </summary>
        /// <param name="options">(optional) The definition to validate, as <see cref="Update(EssPartitionOptions)"/> takes it. The partition as it was
        /// read is validated when none is given.</param>
        /// <param name="cancellationToken" />
        /// <returns>What the server says is wrong, which is nothing for a definition that it finds valid.</returns>
        /// <exception cref="ArgumentException">The options give another kind or source than that of this partition, a connection, only one of a user name
        /// and its password, or a <see cref="EssPartitionOptions.TargetServerName"/> without a <see cref="EssPartitionOptions.TargetUserName"/>.</exception>
        /// <exception cref="Exception">The server refused to validate the definition (HTTP 400), for example one with no areas.</exception>
        public Task<List<EssPartitionValidationMessage>> ValidateAsync( EssPartitionOptions options = null, CancellationToken cancellationToken = default );

        #endregion
    }
}
