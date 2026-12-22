using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Integration.Setup;
using EssSharp.Model;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(PartitionTests), DisableParallelization = true), CollectionPriority(21)]
    public class PartitionTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Partitions between two copies of Sample.Basic. The tests make both applications, under names no other test uses, clear the data
    /// of the target so that what it holds afterwards came from the source, and delete both at the end.
    /// </summary>
    [Collection(nameof(PartitionTests)), Trait("type", "execute")]
    public class PartitionTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public PartitionTests( ITestOutputHelper output ) : base(output) { }

        private const string CubeName          = @"Basic";
        private const string SourceApplication = @"esssharp_c15_src";
        private const string TargetApplication = @"esssharp_c15_tgt";
        private const string ConnectionName    = @"esssharp_c15_conn";

        // The host and agent port by which the server reaches itself from inside its container. Without them the server takes the host in the
        // live-test settings, which it may not be able to resolve.
        private const string AgentName         = @"localhost:1423";

        private static readonly string East  = @"@IDESCENDANTS(""East"")";
        private static readonly string South = @"@IDESCENDANTS(""South"")";

        [Fact(DisplayName = @"PartitionTests - 01 - Essbase_ReplicatedPartition_CanBeMadeReplicatedLockedChangedAndDeleted"), Priority(01)]
        public async Task Essbase_ReplicatedPartition_CanBeMadeReplicatedLockedChangedAndDeleted() => await WithCubesAsync(async ( source, target ) =>
        {
            var options = WithCredentials(new EssPartitionOptions(EssPartitionType.Replicated, SourceApplication, CubeName) { Areas = { new EssPartitionArea(East) } });

            Assert.Empty(await target.ValidatePartitionAsync(options, TestContext.Current.CancellationToken));

            var counted = Assert.Single(await target.GetPartitionCellCountsAsync(options, TestContext.Current.CancellationToken));

            Assert.True(counted.SourceCellCount > 0);
            Assert.Equal(counted.SourceCellCount, counted.TargetCellCount);

            Assert.NotNull(await target.GetSupportedFederatedPartitionTypesAsync(TestContext.Current.CancellationToken));

            var partition = await target.CreatePartitionAsync(options, TestContext.Current.CancellationToken);

            Assert.Equal(EssPartitionType.Replicated,      partition.PartitionType);
            Assert.Equal($"{SourceApplication}.{CubeName}", partition.Name);
            Assert.Equal(East,                             Assert.Single(partition.Areas).SourceArea);
            Assert.False(partition.IsLocked);

            var exists = await Assert.ThrowsAsync<Exception>(() => target.CreatePartitionAsync(options, TestContext.Current.CancellationToken));

            Assert.Contains(@"Partition exists", exists.Message);

            // A replicated partition holds nothing until its data is replicated.
            Assert.NotEqual(await SalesAsync(source, "East"), await SalesAsync(target, "East"));

            await partition.ReplicateDataAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(await SalesAsync(source, "East"), await SalesAsync(target, "East"));

            await partition.ReplicateDataAsync(EssPartitionReplicateOption.AllCells, TestContext.Current.CancellationToken);

            await partition.LockAsync(TestContext.Current.CancellationToken);

            Assert.True(Assert.Single(await target.GetPartitionsAsync(EssPartitionType.Replicated, TestContext.Current.CancellationToken)).IsLocked);

            await partition.UnlockAsync(TestContext.Current.CancellationToken);

            Assert.False(Assert.Single(await target.GetPartitionsAsync(EssPartitionType.Replicated, TestContext.Current.CancellationToken)).IsLocked);

            // A change that gives no user names or passwords keeps those the server holds.
            await partition.UpdateAsync(new EssPartitionOptions() { Description = @"Changed", Areas = { new EssPartitionArea(South) } }, TestContext.Current.CancellationToken);

            Assert.Equal(@"Changed", partition.Description);
            Assert.Equal(South,      Assert.Single(partition.Areas).TargetArea);

            // The updated cells are those that changed at the source since the last replication, which the cells of a new area need not be.
            await partition.ReplicateDataAsync(EssPartitionReplicateOption.AllCells, TestContext.Current.CancellationToken);

            Assert.Equal(await SalesAsync(source, "South"), await SalesAsync(target, "South"));

            await partition.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Empty(await target.GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken));

            var gone = await Assert.ThrowsAsync<Exception>(() => partition.LockAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"No partition exists", gone.Message);
        });

        [Fact(DisplayName = @"PartitionTests - 02 - Essbase_TransparentPartition_ReadsFromItsSource_AndIsValidated"), Priority(02)]
        public async Task Essbase_TransparentPartition_ReadsFromItsSource_AndIsValidated() => await WithCubesAsync(async ( source, target ) =>
        {
            var options   = WithCredentials(new EssPartitionOptions(EssPartitionType.Transparent, SourceApplication, CubeName) { Areas = { new EssPartitionArea(East) } });
            var partition = await target.CreatePartitionAsync(options, TestContext.Current.CancellationToken);

            Assert.Equal(await SalesAsync(source, "East"), await SalesAsync(target, "East"));
            Assert.Empty(await partition.ValidateAsync(cancellationToken: TestContext.Current.CancellationToken));
            Assert.Empty(await target.GetPartitionsAsync(EssPartitionType.Replicated, TestContext.Current.CancellationToken));

            // Areas of different sizes are not refused when a partition is made or changed. Validating it says what is wrong.
            var wrong = await partition.ValidateAsync(new EssPartitionOptions() { Areas = { new EssPartitionArea(East, @"""East""") } }, TestContext.Current.CancellationToken);

            Assert.NotEmpty(wrong);
            Assert.All(wrong, message => Assert.False(string.IsNullOrEmpty(message.Message)));

            await Assert.ThrowsAsync<InvalidOperationException>(() => partition.ReplicateDataAsync(cancellationToken: TestContext.Current.CancellationToken));

            await partition.UpdateAsync(new EssPartitionOptions() { Areas = { new EssPartitionArea(South) } }, TestContext.Current.CancellationToken);

            Assert.Equal(await SalesAsync(source, "South"), await SalesAsync(target, "South"));
            Assert.NotEqual(await SalesAsync(source, "East"), await SalesAsync(target, "East"));

            await partition.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.NotEqual(await SalesAsync(source, "South"), await SalesAsync(target, "South"));
        });

        [Fact(DisplayName = @"PartitionTests - 03 - Essbase_Partition_CanBeMadeThroughAConnectionOfItsApplication"), Priority(03)]
        public async Task Essbase_Partition_CanBeMadeThroughAConnectionOfItsApplication() => await WithCubesAsync(async ( source, target ) =>
        {
            var connection = IntegrationTestFactory.GetEssConnection(EssServerRole.ServiceAdministrator);

            var connections = new ApplicationConnectionsApi(new EssSharp.Client.Configuration()
            {
                BasePath = $"{connection.Server.TrimEnd('/')}/rest/v1",
                Username = connection.Username,
                Password = connection.Password
            });

            var agent = AgentName.Split(':');

            await connections.ApplicationConnectionsCreateConnectionAsync(TargetApplication,
                new Connection(name: ConnectionName, type: Connection.TypeEnum.ESSBASE, ociAPIFormat: string.Empty, host: agent[0],
                    port: int.Parse(agent[1], CultureInfo.InvariantCulture), user: connection.Username, password: connection.Password),
                cancellationToken: TestContext.Current.CancellationToken);

            var options = new EssPartitionOptions(EssPartitionType.Transparent, SourceApplication, CubeName)
            {
                SourceConnectionName               = ConnectionName,
                IsSourceConnectionApplicationLevel = true,
                TargetServerName                   = AgentName,
                TargetUserName                     = connection.Username,
                TargetPassword                     = connection.Password,
                Areas                              = { new EssPartitionArea(East) }
            };

            var partition = await target.CreatePartitionAsync(options, TestContext.Current.CancellationToken);

            Assert.Equal(await SalesAsync(source, "East"), await SalesAsync(target, "East"));

            await partition.UpdateAsync(new EssPartitionOptions() { Description = @"Through a connection", Areas = partition.Areas }, TestContext.Current.CancellationToken);

            Assert.Equal(@"Through a connection", partition.Description);
            Assert.Equal(await SalesAsync(source, "East"), await SalesAsync(target, "East"));

            await partition.LockAsync(TestContext.Current.CancellationToken);
            await partition.UnlockAsync(TestContext.Current.CancellationToken);
            await partition.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Empty(await target.GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken));
        });

        #region Helpers

        /// <summary>
        /// Gives the definition the name of the server, and the user name and password of the live-test settings, for both cubes.
        /// </summary>
        /// <param name="options">The definition.</param>
        private static EssPartitionOptions WithCredentials( EssPartitionOptions options )
        {
            var connection = IntegrationTestFactory.GetEssConnection(EssServerRole.ServiceAdministrator);

            options.SourceServerName = options.TargetServerName = AgentName;
            options.SourceUserName   = options.TargetUserName   = connection.Username;
            options.SourcePassword   = options.TargetPassword   = connection.Password;

            return options;
        }

        /// <summary>
        /// Runs a test with a source and a target cube, both copies of Sample.Basic, the target with no data.
        /// </summary>
        /// <param name="test">The test.</param>
        private async Task WithCubesAsync( Func<IEssCube, IEssCube, Task> test )
        {
            var server = GetEssServer();

            await DeleteApplicationsIfPresentAsync(server);

            try
            {
                var sample = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(CubeName, TestContext.Current.CancellationToken);
                var cubes  = new List<IEssCube>();

                foreach ( var name in new[] { SourceApplication, TargetApplication } )
                {
                    var application = await server.CreateApplicationAsync(name, @"Seed", cancellationToken: TestContext.Current.CancellationToken);

                    await sample.CopyAsync(CubeName, name, TestContext.Current.CancellationToken);

                    var cube = await application.GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

                    // The server does not clear the data of a cube that others are connected to, so the application is restarted first.
                    if ( name == TargetApplication )
                    {
                        await application.StopAsync(TestContext.Current.CancellationToken);
                        await application.StartAsync(TestContext.Current.CancellationToken);
                    }

                    await cube.StartAsync(TestContext.Current.CancellationToken);

                    if ( name == TargetApplication )
                        await cube.ClearDataFromCubeAsync(cancellationToken: TestContext.Current.CancellationToken);

                    cubes.Add(cube);
                }

                await test(cubes[0], cubes[1]);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        /// <summary>
        /// Returns the sales of a market of a cube, with the headings of the grid that holds them.
        /// </summary>
        private static async Task<string> SalesAsync( IEssCube cube, string market )
        {
            var query = $@"SELECT {{[Sales]}} ON COLUMNS, {{[{market}]}} ON ROWS FROM [{cube.Application.Name}].[{cube.Name}]";
            var data  = (await cube.ExecuteMdxQueryAsync(query, cancellationToken: TestContext.Current.CancellationToken)).Data;

            return string.Join("|", data.Cast<object>().Select(value => Convert.ToString(value, CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// Deletes the applications these tests make. The target goes first, since it holds the partitions.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task DeleteApplicationsIfPresentAsync( IEssServer server )
        {
            foreach ( var name in new[] { TargetApplication, SourceApplication } )
            {
                var existing = (await server.GetApplicationsAsync(TestContext.Current.CancellationToken)).FirstOrDefault(candidate => candidate.Name == name);

                if ( existing != null )
                    await existing.DeleteAsync(TestContext.Current.CancellationToken);
            }
        }

        #endregion
    }
}
