using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(SettingsAndStatisticsTests), DisableParallelization = true), CollectionPriority(21)]
    public class SettingsAndStatisticsTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What a cube and an application tell of their settings and statistics against Essbase: a block storage cube and an aggregate
    /// storage cube each have the groups of their own type and are refused the others, a cube whose application is stopped still
    /// answers, and an application answers its own. The tests work on a copy of Sample.Basic and on applications they create themselves,
    /// under names no other test uses, and delete all of them at the end (and at the start, should a failed run have left them), so
    /// no cube the server holds is changed. They only read the aggregate storage cube ASOSamp.Basic, if the server has it.
    /// </summary>
    [Collection(nameof(SettingsAndStatisticsTests)), Trait("type", "execute")]
    public class SettingsAndStatisticsTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public SettingsAndStatisticsTests( ITestOutputHelper output ) : base(output) { }

        private const string BlockApplication     = @"esssharp_set_a";
        private const string AggregateApplication = @"esssharp_set_b";
        private const string PlainApplication     = @"esssharp_set_c";
        private const string CopyName             = @"BasicCopy";

        [Fact(DisplayName = @"SettingsAndStatisticsTests - 01 - Essbase_BlockStorageCube_GivesItsSettingsAndStatistics_AndIsRefusedTheCompressionOfTheOtherType"), Priority(01)]
        public async Task Essbase_BlockStorageCube_GivesItsSettingsAndStatistics_AndIsRefusedTheCompressionOfTheOtherType()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                var settings = await cube.GetSettingsAsync(ct);

                // The cube has the groups of a block storage cube, and each is what its own call gives.
                Assert.NotNull(settings.General);
                Assert.NotNull(settings.Startup);
                Assert.NotNull(settings.Calculation);
                Assert.NotNull(settings.Buffers);
                Assert.NotNull(settings.Caches);
                Assert.NotNull(settings.Transactions);
                Assert.Null(settings.Compression);

                Assert.Equal(settings.Startup.ToString(),      (await cube.GetStartupSettingsAsync(ct)).ToString());
                Assert.Equal(settings.Calculation.ToString(),  (await cube.GetCalculationSettingsAsync(ct)).ToString());
                Assert.Equal(settings.Buffers.ToString(),      (await cube.GetBufferSettingsAsync(ct)).ToString());
                Assert.Equal(settings.Transactions.ToString(), (await cube.GetTransactionSettingsAsync(ct)).ToString());

                Assert.True(settings.Buffers.DataRetrievalBufferSize > 0);
                Assert.True(settings.Buffers.DataRetrievalSortBufferSize > 0);

                // A cache has the size it is set to, which is its own call's too, and the size the cube is using now.
                var caches = await cube.GetCacheSettingsAsync(ct);

                Assert.True(caches.IndexCacheSetting > 0);
                Assert.True(caches.DataFileCacheSetting > 0);
                Assert.True(caches.DataCacheSetting > 0);
                Assert.True(caches.IndexPageSetting > 0);
                Assert.Equal(settings.Caches.IndexCacheSetting,    caches.IndexCacheSetting);
                Assert.Equal(settings.Caches.DataFileCacheSetting, caches.DataFileCacheSetting);
                Assert.Equal(settings.Caches.DataCacheSetting,     caches.DataCacheSetting);
                Assert.Equal(settings.Caches.CacheMemoryLocking,   caches.CacheMemoryLocking);

                // A block storage cube is refused the compression of an aggregate storage cube, with the server's message.
                var compression = await Assert.ThrowsAsync<Exception>(() => cube.GetCompressionSettingsAsync(ct));

                Assert.StartsWith($@"Unable to get the compression settings of cube ""{CopyName}"".", compression.Message);
                Assert.Contains(@"Compression settings are available only for ASO cube", compression.Message);

                var info = await Assert.ThrowsAsync<Exception>(() => cube.GetCompressionInfoAsync(cancellationToken: ct));

                Assert.StartsWith($@"Unable to get the compression information of cube ""{CopyName}"".", info.Message);
                Assert.Contains(@"Compression settings are available only for ASO cube", info.Message);

                // The settings of the outline's attribute dimensions are all there, and the date formats come with an example of today's date.
                var attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.All(new[] { attributes.PrefixSuffixValue, attributes.PrefixSuffixSeparator, attributes.PrefixSuffixFormat, attributes.TrueMemberName, attributes.FalseMemberName,
                                   attributes.DateMemberNames, attributes.NumericRangesRepresent, attributes.CalcDimensionName, attributes.CalcSumMember, attributes.CalcCountMember,
                                   attributes.CalcMinimumMember, attributes.CalcMaximumMember, attributes.CalcAverageMember }, setting => Assert.False(string.IsNullOrEmpty(setting)));

                var formats = await cube.GetOutlineDateFormatsAsync(ct);
                var iso     = formats.Single(format => format.Format == @"yyyy-mm-dd");

                Assert.Contains(iso.Example, new[] { -1, 0, 1 }.Select(days => DateTime.UtcNow.AddDays(days).ToString(@"yyyy-MM-dd")));
                Assert.All(formats, format => Assert.False(string.IsNullOrEmpty(format.Example)));

                // The statistics say the cube is loaded and has the outline's ten dimensions, and a block storage cube lists none in its storage.
                var statistics = await cube.GetStatisticsAsync(ct);

                Assert.Equal(@"Loaded", statistics.General.LoadStatus);
                Assert.Equal(10,        statistics.General.NumberOfDimensions);
                Assert.True(statistics.General.ElapsedTime >= TimeSpan.Zero);
                Assert.InRange(statistics.General.StartTime, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddHours(1));
                Assert.Empty(statistics.Storage.Dimensions);
                Assert.True(statistics.Storage.BlockSize > 0);

                Assert.Equal(statistics.Storage.BlockSize, (await cube.GetStorageStatisticsAsync(ct)).BlockSize);

                // The values that belong to an aggregate storage cube are zero for a block storage cube.
                var storage = statistics.Storage;

                Assert.Equal(new long[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, new long[] { storage.MaxKeyLengthBits, storage.MaxKeyLengthBytes, storage.NumberOfInputLevelCells, storage.NumberOfIncrementalDataSlices, storage.NumberOfIncrementalInputCells,
                                                                                       storage.NumberOfAggregateViews, storage.NumberOfAggregateCells, storage.NumberOfIncrementalAggregateCells, storage.InputLevelDataSize, storage.AggregateDataSize });
                Assert.Equal(0, storage.CostOfQueryingIncrementalData);
                Assert.NotNull(await cube.GetRuntimeStatisticsAsync(ct));

                // A cube that is stopped still answers, with the status of a cube that is not loaded.
                await cube.StopAsync(ct);

                Assert.Equal(@"Not loaded", (await cube.GetStatisticsAsync(ct)).General.LoadStatus);

                // And so does a cube whose application is stopped, which has no index cache in use, though the size it is set to is as it was.
                await cube.Application.StopAsync(ct);

                var stopped = await cube.GetCacheSettingsAsync(ct);

                Assert.Equal(0, stopped.IndexCacheCurrentValue);
                Assert.Equal(caches.IndexCacheSetting, stopped.IndexCacheSetting);
                Assert.NotNull((await cube.GetSettingsAsync(ct)).Caches);
                Assert.NotNull(await cube.GetStatisticsAsync(ct));
                Assert.NotNull(await cube.GetRuntimeStatisticsAsync(ct));
                Assert.Equal(attributes.ToString(), (await cube.GetOutlineAttributeSettingsAsync(ct)).ToString());
                Assert.Equal(settings.General.ToString(), (await cube.GetSettingsAsync(ct)).General.ToString());

                await cube.StartAsync(ct);

                Assert.Equal(@"Loaded", (await cube.GetStatisticsAsync(ct)).General.LoadStatus);
                Assert.True((await cube.GetCacheSettingsAsync(ct)).IndexCacheCurrentValue > 0);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"SettingsAndStatisticsTests - 02 - Essbase_AggregateStorageCube_GivesItsSettingsAndStatistics_AndIsRefusedTheGroupsOfTheOtherType"), Priority(02)]
        public async Task Essbase_AggregateStorageCube_GivesItsSettingsAndStatistics_AndIsRefusedTheGroupsOfTheOtherType()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                await DeleteApplicationsIfPresentAsync(server);

                var application = await server.CreateApplicationAsync(AggregateApplication, @"Basic", new EssDatabaseCreationOptions(EssDatabaseType.ASO), ct);
                var cube        = await application.GetCubeAsync(@"Basic", ct);

                // The cube has the groups of an aggregate storage cube and the server leaves the others out.
                var settings = await cube.GetSettingsAsync(ct);

                Assert.NotNull(settings.General);
                Assert.NotNull(settings.Buffers);
                Assert.Empty(settings.Compression);
                Assert.Null(settings.Startup);
                Assert.Null(settings.Calculation);
                Assert.Null(settings.Caches);
                Assert.Null(settings.Transactions);

                Assert.Equal(settings.Buffers.ToString(), (await cube.GetBufferSettingsAsync(ct)).ToString());
                Assert.Empty(await cube.GetCompressionSettingsAsync(ct));

                // It is refused the groups of a block storage cube, with the server's messages.
                await AssertRefusedAsync(() => cube.GetStartupSettingsAsync(ct),     @"startup settings",     @"Startup settings are available only for BSO cube");
                await AssertRefusedAsync(() => cube.GetCalculationSettingsAsync(ct), @"calculation settings", @"Calculation settings are available only for BSO cube");
                await AssertRefusedAsync(() => cube.GetCacheSettingsAsync(ct),       @"cache settings",       @"Caches settings are available only for BSO cube");
                await AssertRefusedAsync(() => cube.GetTransactionSettingsAsync(ct), @"transaction settings", @"Transactions settings are available only for BSO cube");

                // The compression information is computed in a job: asking for it starts the job and answers a message, and the information
                // is what a later call gives, which is none for a cube that holds no data.
                Assert.Null((await cube.GetCompressionInfoAsync(cancellationToken: ct)).Message);

                var started = await cube.GetCompressionInfoAsync(fetch: true, cancellationToken: ct);

                Assert.Matches(new Regex(@"^Compression information job \d+ is in progress\.$"), started.Message);
                Assert.Empty(started.Dimensions);

                // The job takes a moment, and a request before it is done is answered with the message about it again.
                var info = await cube.GetCompressionInfoAsync(cancellationToken: ct);

                for ( var attempt = 1; info.Message is not null && attempt < 20; attempt++ )
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(500), ct);

                    info = await cube.GetCompressionInfoAsync(cancellationToken: ct);
                }

                Assert.Null(info.Message);
                Assert.NotNull(info.Dimensions);

                // An aggregate storage cube has no count, minimum, maximum or average member for the attribute calculations.
                var attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.False(string.IsNullOrEmpty(attributes.CalcDimensionName));
                Assert.False(string.IsNullOrEmpty(attributes.CalcSumMember));
                Assert.Null(attributes.CalcCountMember);
                Assert.Null(attributes.CalcMinimumMember);
                Assert.Null(attributes.CalcMaximumMember);
                Assert.Null(attributes.CalcAverageMember);

                var formats = await cube.GetOutlineDateFormatsAsync(ct);

                Assert.Contains(formats.Single(format => format.Format == @"yyyy-mm-dd").Example, new[] { -1, 0, 1 }.Select(days => DateTime.UtcNow.AddDays(days).ToString(@"yyyy-MM-dd")));
                Assert.All(formats, format => Assert.False(string.IsNullOrEmpty(format.Example)));

                var statistics = await cube.GetStatisticsAsync(ct);

                Assert.Equal(@"Loaded", statistics.General.LoadStatus);
                Assert.Empty(statistics.Storage.Dimensions);
                Assert.NotNull(statistics.Runtime);

                // A cube that holds data lists its dimensions, each with its levels and the bits it takes in a key.
                if ( (await server.GetApplicationsAsync(ct)).Any(candidate => candidate.Name == @"ASOSamp") )
                {
                    var sample  = await server.GetApplicationAsync(@"ASOSamp", ct).GetCubeAsync(@"Basic", ct);
                    var storage = await sample.GetStorageStatisticsAsync(ct);

                    Assert.NotEmpty(storage.Dimensions);
                    Assert.All(storage.Dimensions, dimension => { Assert.False(string.IsNullOrEmpty(dimension.Name)); Assert.True(int.TryParse(dimension.Levels, out var levels) && levels > 0); Assert.True(dimension.Bits > 0); });
                    Assert.True(storage.NumberOfInputLevelCells > 0);
                    Assert.True(storage.MaxKeyLengthBits > 0);

                    // The values that belong to a block storage cube are zero for an aggregate storage cube.
                    Assert.Equal(new double[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, new double[] { storage.NumberOfExistingBlocks, storage.BlockSize, storage.PotentialNumberOfBlocks, storage.ExistingLevelZeroBlocks, storage.ExistingUpperLevelBlocks,
                                                                                                  storage.BlockDensity, storage.PercentageOfMaximumBlocksExisting, storage.CompressionRatio, storage.AverageClusteringRatio, storage.PageFileSize, storage.IndexFileSize });

                    // The compression information that the server has computed is read, and the job that computes it is not started here.
                    var computed = await sample.GetCompressionInfoAsync(cancellationToken: ct);

                    Assert.Null(computed.Message);
                    Assert.All(computed.Dimensions, dimension => Assert.False(string.IsNullOrEmpty(dimension.DimensionName)));
                }
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"SettingsAndStatisticsTests - 03 - Essbase_Application_GivesItsSettingsAndStatistics_AlsoWhenItIsStopped"), Priority(03)]
        public async Task Essbase_Application_GivesItsSettingsAndStatistics_AlsoWhenItIsStopped()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                await DeleteApplicationsIfPresentAsync(server);

                var application = await server.CreateApplicationAsync(PlainApplication, @"Basic", cancellationToken: ct);

                var settings = await application.GetSettingsAsync(ct);

                Assert.NotNull(settings.General);
                Assert.NotNull(settings.Startup);
                Assert.NotNull(settings.Security);
                Assert.False(string.IsNullOrEmpty(settings.General.LogLevel));

                // Each group is what its own call gives.
                Assert.Equal(settings.Startup.ToString(),  (await application.GetStartupSettingsAsync(ct)).ToString());
                Assert.Equal(settings.Security.ToString(), (await application.GetSecuritySettingsAsync(ct)).ToString());

                var statistics = await application.GetStatisticsAsync(ct);

                Assert.Equal(@"Loaded", statistics.LoadStatus);
                Assert.True(statistics.ElapsedTime >= TimeSpan.Zero);
                Assert.InRange(statistics.StartTime, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddHours(1));

                // An application that is stopped answers all the same.
                await application.StopAsync(ct);

                var stopped = await application.GetSettingsAsync(ct);

                Assert.Equal(settings.General.ToString(),  stopped.General.ToString());
                Assert.Equal(settings.Startup.ToString(),  stopped.Startup.ToString());
                Assert.Equal(settings.Security.ToString(), stopped.Security.ToString());
                Assert.NotNull(await application.GetStatisticsAsync(ct));
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        #region Helpers

        /// <summary>
        /// Asserts that the call is refused as a request for the settings of the cube, with the message the server gives.
        /// </summary>
        /// <param name="call">The call.</param>
        /// <param name="noun">What the call gets, as the exception names it.</param>
        /// <param name="message">The server's message.</param>
        private static async Task AssertRefusedAsync( Func<Task> call, string noun, string message )
        {
            var exception = await Assert.ThrowsAsync<Exception>(call);

            Assert.StartsWith($@"Unable to get the {noun} of cube ""Basic"".", exception.Message);
            Assert.Contains(message, exception.Message);
        }

        /// <summary>
        /// Creates the application that holds a copy of Sample.Basic, and returns the copy.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            await DeleteApplicationsIfPresentAsync(server);

            var application = await server.CreateApplicationAsync(BlockApplication, @"Placeholder", cancellationToken: TestContext.Current.CancellationToken);
            var sample      = await server.GetApplicationAsync(@"Sample", TestContext.Current.CancellationToken).GetCubeAsync(@"Basic", TestContext.Current.CancellationToken);

            await sample.CopyAsync(CopyName, BlockApplication, TestContext.Current.CancellationToken);

            return await application.GetCubeAsync(CopyName, TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Deletes every application these tests create.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task DeleteApplicationsIfPresentAsync( IEssServer server )
        {
            foreach ( var name in new[] { BlockApplication, AggregateApplication, PlainApplication } )
            {
                var existing = (await server.GetApplicationsAsync(TestContext.Current.CancellationToken)).FirstOrDefault(candidate => candidate.Name == name);

                if ( existing != null )
                    await existing.DeleteAsync(TestContext.Current.CancellationToken);
            }
        }

        #endregion
    }
}
