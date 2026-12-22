using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

using Newtonsoft.Json.Linq;

namespace EssSharp
{
    /// <inheritdoc cref="IEssPartition" />
    public class EssPartition : EssObject, IEssPartition
    {
        #region Private Data

        private const string TransparentType = @"TRANSPARENT";
        private const string ReplicatedType  = @"REPLICATED";
        private const string FederatedType   = @"FEDERATED";

        private readonly EssCube       _cube;
        private          PartitionBean _partition;

        #endregion

        #region Constructors

        /// <summary />
        internal EssPartition( PartitionBean partition, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _partition = partition ??
                throw new ArgumentNullException(nameof(partition), $"An API model {nameof(partition)} is required to create an {nameof(EssPartition)}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"An {nameof(EssCube)} {nameof(cube)} is required to create an {nameof(EssPartition)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => PartitionType is EssPartitionType.Federated ? DatasourceName : $@"{SourceApplicationName}.{SourceCubeName}";

        /// <inheritdoc />
        public override EssType Type => EssType.Partition;

        #endregion

        #region IEssPartition Properties

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        /// <inheritdoc />
        public EssPartitionType PartitionType => FromModelType(_partition.Type);

        /// <inheritdoc />
        public bool IsLocked => _partition.Locked;

        /// <inheritdoc />
        public string SourceServerName => _partition.SourceInfo?.ServerName;

        /// <inheritdoc />
        public string TargetServerName => _partition.TargetInfo?.ServerName;

        /// <inheritdoc />
        public string SourceApplicationName => _partition.SourceInfo?.ApplicationName;

        /// <inheritdoc />
        public string SourceCubeName => _partition.SourceInfo?.DatabaseName;

        /// <inheritdoc />
        public string SourceUserName => _partition.SourceInfo?.UserName;

        /// <inheritdoc />
        public string TargetUserName => _partition.TargetInfo?.UserName;

        /// <inheritdoc />
        public string Description => _partition.SourceInfo?.Description;

        /// <inheritdoc />
        public string DatasourceName => _partition.SourceInfo?.DatasourceName;

        /// <inheritdoc />
        public bool IsDatasourceApplicationLevel => _partition.SourceInfo?.ApplicationLevelDatasource is true;

        /// <inheritdoc />
        public string MeasuresDimensionName => _partition.SourceInfo?.MeasuresDimensionName;

        /// <inheritdoc />
        public List<EssPartitionArea> Areas => ToAreas(_partition.Areas, withCellCounts: false);

        /// <inheritdoc />
        public List<EssPartitionMapping> Mappings => ToMappings(_partition.Mappings);

        #endregion

        #region IEssPartition Methods

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<PartitionsApi>();
                var (serverName, applicationName, cubeName, datasourceName, measuresDimensionName, applicationLevelDatasource) = GetSelector();

                await api.PartitionDeletePartitionAsync(_cube.Application.Name, _cube.Name, _partition.Type, serverName, applicationName, cubeName, datasourceName, measuresDimensionName, applicationLevelDatasource, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete the partition from ""{Name}"" on cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Lock() => LockAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task LockAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<PartitionsApi>();
                var (serverName, applicationName, cubeName, datasourceName, measuresDimensionName, applicationLevelDatasource) = GetSelector();

                await api.PartitionLockPartitionAsync(_cube.Application.Name, _cube.Name, _partition.Type, serverName, applicationName, cubeName, datasourceName, measuresDimensionName, applicationLevelDatasource, cancellationToken: cancellationToken).ConfigureAwait(false);

                _partition.Locked = true;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to lock the partition from ""{Name}"" on cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Unlock() => UnlockAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UnlockAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<PartitionsApi>();
                var (serverName, applicationName, cubeName, datasourceName, measuresDimensionName, applicationLevelDatasource) = GetSelector();

                await api.PartitionUnlockPartitionAsync(_cube.Application.Name, _cube.Name, _partition.Type, serverName, applicationName, cubeName, datasourceName, measuresDimensionName, applicationLevelDatasource, cancellationToken: cancellationToken).ConfigureAwait(false);

                _partition.Locked = false;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to unlock the partition from ""{Name}"" on cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void ReplicateData( EssPartitionReplicateOption option = EssPartitionReplicateOption.UpdatedCells ) => ReplicateDataAsync(option).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task ReplicateDataAsync( EssPartitionReplicateOption option = EssPartitionReplicateOption.UpdatedCells, CancellationToken cancellationToken = default )
        {
            var replicateOption = option switch
            {
                EssPartitionReplicateOption.UpdatedCells => @"UPDATED_CELLS",
                EssPartitionReplicateOption.AllCells     => @"ALL_CELLS",
                _                                        => throw new ArgumentException($@"The option {option} is not a replicate option.", nameof(option))
            };

            if ( PartitionType is not EssPartitionType.Replicated )
                throw new InvalidOperationException($@"Data is replicated only for a replicated partition, and the partition from ""{Name}"" is a {PartitionType.ToString().ToLowerInvariant()} partition.");

            try
            {
                var api = GetApi<PartitionsApi>();

                await api.PartitionReplicateDataFromSourceAsync(_cube.Application.Name, _cube.Name, SourceApplicationName, SourceCubeName, NullIfEmpty(SourceServerName), replicateOption, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to replicate data from ""{Name}"" into cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( EssPartitionOptions options ) => UpdateAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( EssPartitionOptions options, CancellationToken cancellationToken = default )
        {
            if ( options is null )
                throw new ArgumentNullException(nameof(options), $@"An {nameof(EssPartitionOptions)} is required to update a partition.");

            var body = ToChangeBean(options);

            try
            {
                var api = GetApi<PartitionsApi>();

                await api.PartitionUpdatePartitionAsync(_cube.Application.Name, _cube.Name, body, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update the partition from ""{Name}"" on cube ""{_cube.Name}"". {e.Message}", e);
            }

            try
            {
                var api = GetApi<PartitionsApi>();

                if ( await api.PartitionGetPartitionsAsync(_cube.Application.Name, _cube.Name, type: _partition.Type, cancellationToken: cancellationToken).ConfigureAwait(false) is not { } listed )
                    throw new Exception("Cannot get partitions.");

                _partition = listed.Items?.FirstOrDefault(IsThisPartition) ??
                    throw new Exception("The server does not list it.");
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"The partition from ""{Name}"" on cube ""{_cube.Name}"" was updated, but it could not be read again. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public List<EssPartitionValidationMessage> Validate( EssPartitionOptions options = null ) => ValidateAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssPartitionValidationMessage>> ValidateAsync( EssPartitionOptions options = null, CancellationToken cancellationToken = default )
        {
            var body = ToChangeBean(options ?? new EssPartitionOptions() { Areas = Areas, Mappings = Mappings, Description = Description });

            try
            {
                return await ValidateAsync(GetApi<PartitionsApi>(), _cube, body, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to validate the partition from ""{Name}"" on cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        #endregion

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssPartition)} {{ {nameof(Name)} = {Name}, {nameof(PartitionType)} = {PartitionType}, {nameof(Cube)} = {_cube.Name}, {nameof(IsLocked)} = {IsLocked} }}";

        #region Internal Methods

        /// <summary>
        /// Returns the kind of partition as the server names it.
        /// </summary>
        /// <param name="partitionType">The kind of partition.</param>
        /// <param name="parameterName">The name of the argument that gave the kind.</param>
        /// <exception cref="ArgumentException">The kind is unknown or not one of its enumeration.</exception>
        internal static string ToModelType( EssPartitionType partitionType, string parameterName ) => partitionType switch
        {
            EssPartitionType.Transparent => TransparentType,
            EssPartitionType.Replicated  => ReplicatedType,
            EssPartitionType.Federated   => FederatedType,
            _                            => throw new ArgumentException($@"A kind of partition is required, and {partitionType} is not one.", parameterName)
        };

        /// <summary>
        /// Returns the model of the definition of a partition that is not made yet.
        /// </summary>
        /// <param name="options">The definition of the partition.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options give no kind, no source, or only one of a user name and its password.</exception>
        internal static PartitionBean ToNewBean( EssPartitionOptions options )
        {
            if ( options is null )
                throw new ArgumentNullException(nameof(options), $@"An {nameof(EssPartitionOptions)} is required to describe a partition.");

            var type = ToModelType(options.PartitionType, nameof(options));

            if ( options.PartitionType is EssPartitionType.Federated )
            {
                if ( string.IsNullOrWhiteSpace(options.DatasourceName) || string.IsNullOrWhiteSpace(options.MeasuresDimensionName) )
                    throw new ArgumentException("A federated partition needs a datasource name and a measures dimension name.", nameof(options));
            }
            else if ( string.IsNullOrWhiteSpace(options.SourceApplicationName) || string.IsNullOrWhiteSpace(options.SourceCubeName) )
                throw new ArgumentException("A transparent or replicated partition needs the application and the cube of its source.", nameof(options));

            var source = new ConnectionInfoBean()
            {
                ServerName                 = options.SourceServerName,
                ApplicationName            = options.SourceApplicationName,
                DatabaseName               = options.SourceCubeName,
                DatasourceName             = options.DatasourceName,
                ApplicationLevelDatasource = options.IsDatasourceApplicationLevel,
                MeasuresDimensionName      = options.MeasuresDimensionName,
                ConnectionName             = options.SourceConnectionName,
                ApplicationLevelConnection = options.IsSourceConnectionApplicationLevel,
                EssbaseToColumnMap         = options.ColumnNames is { Count: > 0 } columns
                    ? new EsbToColMap(columns.Select(column => new EsbToColMapInfo(column.Key, column.Value)).ToList())
                    : null,
            };

            return ToBean(options, type, source, options.TargetServerName, isNew: true);
        }

        /// <summary>
        /// Returns whether a listed partition is of the kind and from the source of the given definition.
        /// </summary>
        /// <param name="partition">A listed partition.</param>
        /// <param name="definition">The definition of a partition.</param>
        internal static bool IsFromSource( PartitionBean partition, PartitionBean definition )
        {
            static bool Same( string first, string second ) => string.Equals(first ?? string.Empty, second ?? string.Empty, StringComparison.OrdinalIgnoreCase);

            var source  = partition?.SourceInfo;
            var defined = definition.SourceInfo;

            return source is not null && Same(partition.Type, definition.Type) && (FromModelType(definition.Type) is EssPartitionType.Federated
                ? Same(source.DatasourceName, defined.DatasourceName) && Same(source.MeasuresDimensionName, defined.MeasuresDimensionName)
                : Same(source.ApplicationName, defined.ApplicationName) && Same(source.DatabaseName, defined.DatabaseName));
        }

        /// <summary>
        /// Returns whether two listed partitions are one: of the same kind, from the same source and, unless federated, on the same source server.
        /// </summary>
        /// <param name="partition">A listed partition.</param>
        /// <param name="other">Another listed partition, which has a source.</param>
        internal static bool IsSamePartition( PartitionBean partition, PartitionBean other ) =>
            IsFromSource(partition, other) &&
            (FromModelType(other.Type) is EssPartitionType.Federated || string.Equals(partition.SourceInfo.ServerName ?? string.Empty, other.SourceInfo.ServerName ?? string.Empty, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Validates the definition of a partition, and returns what the server says is wrong with it.
        /// </summary>
        /// <param name="api">The partitions API.</param>
        /// <param name="cube">The cube that holds the partition.</param>
        /// <param name="body">The definition.</param>
        /// <param name="cancellationToken" />
        internal static async Task<List<EssPartitionValidationMessage>> ValidateAsync( PartitionsApi api, EssCube cube, PartitionBean body, CancellationToken cancellationToken )
        {
            try
            {
                await api.PartitionValidatePartitionAsync(cube.Application.Name, cube.Name, body, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            // The server answers a definition that it finds wrong with HTTP 422 and what is wrong with it.
            catch ( WebException e ) when ( e.Response is WebExceptionRestResponse { StatusCode: (HttpStatusCode)422 } )
            {
                var response = (WebExceptionRestResponse)e.Response;

                return JArray.Parse(response.Content).OfType<JObject>().Select(message => new EssPartitionValidationMessage(
                    (string)message[@"errorMessage"],
                    (bool?)message[@"atSource"]      ?? false,
                    (int?)message[@"errorType"]      ?? 0,
                    (int?)message[@"lineNumber"]     ?? 0,
                    (int?)message[@"overlapNumber"]  ?? 0)).ToList();
            }

            return new List<EssPartitionValidationMessage>();
        }

        /// <summary>
        /// Returns the areas of the given models.
        /// </summary>
        /// <param name="areas">The models.</param>
        /// <param name="withCellCounts">Whether the models hold the numbers of cells, which the server does not give for a listed partition.</param>
        internal static List<EssPartitionArea> ToAreas( List<AreaBean> areas, bool withCellCounts ) =>
            areas?.Where(area => area is not null).Select(area => new EssPartitionArea()
            {
                SourceArea      = area.SourceArea,
                TargetArea      = area.TargetArea,
                Mappings        = ToMappings(area.Slices),
                SourceCellCount = withCellCounts ? area.SourceCellCount : null,
                TargetCellCount = withCellCounts ? area.TargetCellCount : null,
            }).ToList() ?? new List<EssPartitionArea>();

        #endregion

        #region Private Methods

        private static EssPartitionType FromModelType( string type ) => type?.ToUpperInvariant() switch
        {
            TransparentType => EssPartitionType.Transparent,
            ReplicatedType  => EssPartitionType.Replicated,
            FederatedType   => EssPartitionType.Federated,
            _               => EssPartitionType.Unknown
        };

        private static List<EssPartitionMapping> ToMappings( List<MemberMappingBean> mappings ) =>
            mappings?.Where(mapping => mapping is not null).Select(mapping => new EssPartitionMapping(mapping.SourceMember, mapping.TargetMember)).ToList() ?? new List<EssPartitionMapping>();

        private static List<MemberMappingBean> ToMappingBeans( List<EssPartitionMapping> mappings, string parameterName ) =>
            mappings?.Select(mapping => mapping is null
                ? throw new ArgumentException("A mapping of a partition cannot be null.", parameterName)
                : new MemberMappingBean(mapping.SourceMember, mapping.TargetMember)).ToList() ?? new List<MemberMappingBean>();

        private static string NullIfEmpty( string value ) => string.IsNullOrEmpty(value) ? null : value;

        /// <summary>
        /// Adds the parts of a definition that a new partition and a changed one share to the model of its source.
        /// </summary>
        private static PartitionBean ToBean( EssPartitionOptions options, string type, ConnectionInfoBean source, string targetServerName, bool isNew )
        {
            if ( options.SourceUserName is null != options.SourcePassword is null )
                throw new ArgumentException("The user name and the password of the source are given together.", nameof(options));

            if ( options.TargetUserName is null != options.TargetPassword is null )
                throw new ArgumentException("The user name and the password of the target are given together.", nameof(options));

            source.Description = options.Description;
            source.UserName    = options.SourceUserName;
            source.Password    = options.SourcePassword;

            var areas = options.Areas?.Select(area => area is null
                ? throw new ArgumentException("An area of a partition cannot be null.", nameof(options))
                : new AreaBean() { SourceArea = area.SourceArea, TargetArea = area.TargetArea, Slices = ToMappingBeans(area.Mappings, nameof(options)) }).ToList() ?? new List<AreaBean>();

            return new PartitionBean()
            {
                Type       = type,
                IsNew      = isNew,
                SourceInfo = source,
                TargetInfo = options.TargetUserName is null && targetServerName is null
                    ? null
                    : new ConnectionInfoBean() { ServerName = targetServerName, UserName = options.TargetUserName, Password = options.TargetPassword },
                Areas      = areas,
                Mappings   = ToMappingBeans(options.Mappings, nameof(options)),
            };
        }

        /// <summary>
        /// Returns the model of a change to this partition, which the server identifies by its kind and its source.
        /// </summary>
        /// <param name="options">The definition of the change.</param>
        private PartitionBean ToChangeBean( EssPartitionOptions options )
        {
            static bool Differs( string given, string held ) => given is not null && !string.Equals(given, held, StringComparison.OrdinalIgnoreCase);

            if ( options.PartitionType is not EssPartitionType.Unknown && options.PartitionType != PartitionType )
                throw new ArgumentException($@"The kind of a partition cannot be changed, and this one is {PartitionType.ToString().ToLowerInvariant()}.", nameof(options));

            if ( Differs(options.SourceApplicationName, SourceApplicationName) || Differs(options.SourceCubeName, SourceCubeName) ||
                 Differs(options.DatasourceName, DatasourceName) || Differs(options.MeasuresDimensionName, MeasuresDimensionName) )
                throw new ArgumentException($@"The source of a partition cannot be changed, and this one is from ""{Name}"".", nameof(options));

            // The server keeps the connection that a partition was made with, whatever a change names.
            if ( options.SourceConnectionName is not null )
                throw new ArgumentException("The connection of a partition cannot be changed. Delete the partition and make it again.", nameof(options));

            // The name of the target server is sent only with a user name for it, so one without would be dropped.
            if ( options.TargetServerName is not null && options.TargetUserName is null )
                throw new ArgumentException("The name of the target server is changed only with a user name and password of the target.", nameof(options));

            var isFederated = PartitionType is EssPartitionType.Federated;

            var source = new ConnectionInfoBean()
            {
                ServerName                 = NullIfEmpty(SourceServerName),
                ApplicationName            = NullIfEmpty(SourceApplicationName),
                DatabaseName               = NullIfEmpty(SourceCubeName),
                DatasourceName             = isFederated ? DatasourceName : null,
                ApplicationLevelDatasource = isFederated && IsDatasourceApplicationLevel,
                MeasuresDimensionName      = isFederated ? MeasuresDimensionName : null,
                EssbaseToColumnMap         = options.ColumnNames is { Count: > 0 } columns
                    ? new EsbToColMap(columns.Select(column => new EsbToColMapInfo(column.Key, column.Value)).ToList())
                    : null,
            };

            // The server names are those that the partition holds. The target's is sent only with a user name for it, which the server checks there.
            var targetServerName = options.TargetUserName is null ? null : options.TargetServerName ?? NullIfEmpty(TargetServerName);

            var body = ToBean(options, _partition.Type, source, targetServerName, isNew: false);

            // The server ignores a user name and password that it is not told to change.
            body.SourceInfo.AlterCredentials = options.SourceUserName is not null;

            if ( body.TargetInfo is not null )
                body.TargetInfo.AlterCredentials = options.TargetUserName is not null;

            return body;
        }

        /// <summary>
        /// Returns the query values that name this partition.
        /// </summary>
        private (string ServerName, string ApplicationName, string CubeName, string DatasourceName, string MeasuresDimensionName, bool? ApplicationLevelDatasource) GetSelector() =>
            PartitionType is EssPartitionType.Federated
                ? (null, null, null, DatasourceName, MeasuresDimensionName, IsDatasourceApplicationLevel)
                : (NullIfEmpty(SourceServerName), SourceApplicationName, SourceCubeName, null, null, null);

        private bool IsThisPartition( PartitionBean partition ) => IsSamePartition(partition, _partition);

        #endregion
    }
}
