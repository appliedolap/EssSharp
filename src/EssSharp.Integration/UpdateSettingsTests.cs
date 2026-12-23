using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(UpdateSettingsTests), DisableParallelization = true), CollectionPriority(22)]
    public class UpdateSettingsTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What a cube and an application do to change their settings against Essbase, and what the server does with an update that it
    /// takes only in part: a block storage cube, an aggregate storage cube with the query tracking and the active alias table it has,
    /// and an application. The tests work on a copy of Sample.Basic, a copy of the application ASOSamp, and an application they create
    /// themselves, under names no other test uses, and delete all of them at the end (and at the start, should a failed run have left
    /// them), so no cube the server holds is changed. They only read Sample.Basic and ASOSamp.
    /// </summary>
    [Collection(nameof(UpdateSettingsTests)), Trait("type", "execute")]
    public class UpdateSettingsTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public UpdateSettingsTests( ITestOutputHelper output ) : base(output) { }

        private const string BlockApplication     = @"esssharp_upd_a";
        private const string AggregateApplication = @"esssharp_upd_b";
        private const string PlainApplication     = @"esssharp_upd_c";
        private const string CopyName             = @"BasicCopy";

        [Fact(DisplayName = @"UpdateSettingsTests - 01 - Essbase_BlockStorageCube_ChangesItsSettings_KeepsTheOutlinesCaseSensitivity_AndTakesAnUpdateInPartWithoutSayingSo"), Priority(01)]
        public async Task Essbase_BlockStorageCube_ChangesItsSettings_KeepsTheOutlinesCaseSensitivity_AndTakesAnUpdateInPartWithoutSayingSo()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                // The settings of each group change, and the cube gives them back as they were changed.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges
                {
                    Description                    = "Changed by a test",
                    AllowUsersToStartCube          = true,
                    StartCubeWhenApplicationStarts = false,
                    AggregateMissingValues         = true,
                    CreateBlocksOnEquations        = true,
                    TwoPassCalculation             = false,
                    DataRetrievalBufferSize        = 30720,
                    DataRetrievalSortBufferSize    = 40960,
                    IndexCacheSetting              = 2097152,
                    DataFileCacheSetting           = 34603008,
                    CommitBlocks                   = 2000,
                    CommitRows                     = 100
                }, ct);

                var settings = await cube.GetSettingsAsync(ct);

                Assert.Equal("Changed by a test", settings.General.Description);
                Assert.True(settings.Startup.AllowUsersToStartCube);
                Assert.False(settings.Startup.StartCubeWhenApplicationStarts);
                Assert.True(settings.Calculation.AggregateMissingValues);
                Assert.True(settings.Calculation.CreateBlocksOnEquations);
                Assert.False(settings.Calculation.TwoPassCalculation);
                Assert.Equal(30720, settings.Buffers.DataRetrievalBufferSize);
                Assert.Equal(40960, settings.Buffers.DataRetrievalSortBufferSize);
                Assert.Equal(2097152, settings.Caches.IndexCacheSetting);
                Assert.Equal(34603008, settings.Caches.DataFileCacheSetting);
                Assert.Equal(2000, settings.Transactions.CommitBlocks);
                Assert.Equal(100, settings.Transactions.CommitRows);

                // The server takes a change of the wait and the pre-image access only while committed access is on, and of the commit blocks
                // and rows only while it is off, and it keeps the others as they were without saying so.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { ConcurrencyWaitSeconds = 30, ConcurrencyPreImageAccess = false }, ct);

                var transactions = await cube.GetTransactionSettingsAsync(ct);

                Assert.False(transactions.CommittedAccess);
                Assert.Equal(20, transactions.ConcurrencyWaitSeconds);
                Assert.True(transactions.ConcurrencyPreImageAccess);

                // Committed access can be changed in the same update as the settings that depend on it.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { CommittedAccess = true, ConcurrencyWaitSeconds = 30, ConcurrencyPreImageAccess = false, CommitBlocks = 1500, CommitRows = 50 }, ct);

                transactions = await cube.GetTransactionSettingsAsync(ct);

                Assert.True(transactions.CommittedAccess);
                Assert.Equal(30, transactions.ConcurrencyWaitSeconds);
                Assert.False(transactions.ConcurrencyPreImageAccess);
                Assert.Equal(2000, transactions.CommitBlocks);
                Assert.Equal(100, transactions.CommitRows);

                // A value that the server does not take is not refused: it answers as if it had made the change, and keeps what it had, or
                // stores the smallest for a cache size that is smaller.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { IndexCacheSetting = 100, DataRetrievalBufferSize = 1000, DataRetrievalSortBufferSize = 10000 }, ct);

                settings = await cube.GetSettingsAsync(ct);

                Assert.Equal(1048576, settings.Caches.IndexCacheSetting);
                Assert.Equal(30720, settings.Buffers.DataRetrievalBufferSize);
                Assert.Equal(40960, settings.Buffers.DataRetrievalSortBufferSize);

                // A wait of -1 seconds is a wait with no end, which the server stores as the largest number it holds.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { ConcurrencyWaitSeconds = -1 }, ct);

                Assert.Equal(int.MaxValue, (await cube.GetTransactionSettingsAsync(ct)).ConcurrencyWaitSeconds);

                // A setting that the cube does not have is refused with the server's message.
                var queryTracking = await Assert.ThrowsAsync<Exception>(() => cube.UpdateSettingsAsync(new EssCubeSettingsChanges { QueryTracking = true }, ct));

                Assert.StartsWith($@"Unable to update the settings of cube ""{CopyName}"".", queryTracking.Message);
                Assert.Contains("Following settings cannot be edited : /general/queryTracking", queryTracking.Message);

                var longDescription = await Assert.ThrowsAsync<Exception>(() => cube.UpdateSettingsAsync(new EssCubeSettingsChanges { Description = new string('d', 81) }, ct));

                Assert.Contains("Cannot exceed 80 Characters", longDescription.Message);
                Assert.Equal("Changed by a test", (await cube.GetSettingsAsync(ct)).General.Description);

                // An update that the server refuses in part is not undone: the change before the refusal was made, and so was one after it.
                var partial = await Assert.ThrowsAsync<Exception>(() => cube.UpdateSettingsAsync(new EssCubeSettingsChanges { Description = "Changed in part", QueryTracking = true, TwoPassCalculation = true }, ct));

                Assert.Contains("Following settings cannot be edited : /general/queryTracking", partial.Message);

                settings = await cube.GetSettingsAsync(ct);

                Assert.Equal("Changed in part", settings.General.Description);
                Assert.True(settings.Calculation.TwoPassCalculation);

                // Changing the settings of the outline: the server turns the outline's case sensitivity off in every update that does not set it on,
                // and the cube gives it the value the outline has, so that an update changes only what it names.
                Assert.False((await cube.GetOutlineSettingsAsync(ct)).CaseSensitiveMembers);

                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { CaseSensitiveMembers = true, CalcSumMember = "Total" }, ct);

                Assert.True((await cube.GetOutlineSettingsAsync(ct)).CaseSensitiveMembers);
                Assert.Equal("Total", (await cube.GetOutlineAttributeSettingsAsync(ct)).CalcSumMember);

                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { CalcCountMember = "Number" }, ct);

                Assert.True((await cube.GetOutlineSettingsAsync(ct)).CaseSensitiveMembers);

                var attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.Equal("Total",  attributes.CalcSumMember);
                Assert.Equal("Number", attributes.CalcCountMember);

                // A change to the case sensitivity that the caller makes is the one that is made.
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { CaseSensitiveMembers = false }, ct);

                Assert.False((await cube.GetOutlineSettingsAsync(ct)).CaseSensitiveMembers);
                Assert.Equal("Number", (await cube.GetOutlineAttributeSettingsAsync(ct)).CalcCountMember);

                // A date format is the name of one of the cube's, which the server changes to, and it keeps the format it had for another.
                // The library does not give the format, so it is read through the generated API.
                var format = (await cube.GetOutlineDateFormatsAsync(ct)).First(candidate => candidate.Format != "yyyy-mm-dd").Format;

                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { DateFormat = format }, ct);

                Assert.Equal(format, await GetDateFormatAsync(cube));

                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { DateFormat = "not a format" }, ct);

                Assert.Equal(format, await GetDateFormatAsync(cube));

                // This cube has attribute dimensions, and the server keeps a name that stands for true or false that is changed alone, though it
                // answers as if it had changed it.
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { TrueMemberName = "Yes" }, ct);
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { FalseMemberName = "No" }, ct);

                attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.Equal("True",  attributes.TrueMemberName);
                Assert.Equal("False", attributes.FalseMemberName);

                // Given together they are changed.
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { TrueMemberName = "Yes", FalseMemberName = "No" }, ct);

                attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.Equal("Yes", attributes.TrueMemberName);
                Assert.Equal("No",  attributes.FalseMemberName);

                // So is one of them given with a change of the prefix or suffix.
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { PrefixSuffixSeparator = EssPrefixSuffixSeparator.Pipe, TrueMemberName = "True" }, ct);

                attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.Equal("Pipe", attributes.PrefixSuffixSeparator);
                Assert.Equal("True", attributes.TrueMemberName);

                // A block storage cube does not track queries, so there is nothing to export or import.
                var export = await Assert.ThrowsAsync<Exception>(() => cube.ExportQueryTrackingAsync("tracking.txt", ct));
                var import = await Assert.ThrowsAsync<Exception>(() => cube.ImportQueryTrackingAsync("tracking.txt", ct));

                Assert.StartsWith($@"Unable to export the query tracking of cube ""{CopyName}"" to ""tracking.txt"".", export.Message);
                Assert.StartsWith($@"Unable to import the query tracking of cube ""{CopyName}"" from ""tracking.txt"".", import.Message);
                Assert.Contains("MaxL requires an aggregate storage application for this operation", export.Message);
                Assert.Contains("MaxL requires an aggregate storage application for this operation", import.Message);

                // The active alias table is one the cube has, whatever the case of its name, and the server answers with nothing.
                var aliases = await cube.GetAliasesAsync(ct);

                Assert.Contains("Long Names", aliases);

                await cube.SetActiveAliasAsync("Long Names", ct);
                await cube.SetActiveAliasAsync("long names", ct);

                var missing = await Assert.ThrowsAsync<Exception>(() => cube.SetActiveAliasAsync("No such alias table", ct));

                Assert.StartsWith($@"Unable to set the active alias table of cube ""{CopyName}"" to ""No such alias table"".", missing.Message);
                Assert.Contains("Alias [No such alias table] does not exist for database [BasicCopy]", missing.Message);

                // The server does not report the table that was set: the active alias table is as it was.
                Assert.Equal("Default", await cube.GetActiveAliasAsync(ct));
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"UpdateSettingsTests - 02 - Essbase_AggregateStorageCube_ChangesItsSettings_AndExportsAndImportsItsQueryTracking"), Priority(02)]
        public async Task Essbase_AggregateStorageCube_ChangesItsSettings_AndExportsAndImportsItsQueryTracking()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                var cube = await CreateCopyOfAsoSampAsync(server);

                await cube.StartAsync(ct);

                // The settings of an aggregate storage cube, which are fewer.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges
                {
                    Description                 = "Changed by a test",
                    DataRetrievalBufferSize     = 21504,
                    DataRetrievalSortBufferSize = 22528
                }, ct);

                var settings = await cube.GetSettingsAsync(ct);

                Assert.Equal("Changed by a test", settings.General.Description);
                Assert.Equal(21504, settings.Buffers.DataRetrievalBufferSize);
                Assert.Equal(22528, settings.Buffers.DataRetrievalSortBufferSize);

                // A setting that a block storage cube has is refused for it.
                var cache = await Assert.ThrowsAsync<Exception>(() => cube.UpdateSettingsAsync(new EssCubeSettingsChanges { IndexCacheSetting = 2097152 }, ct));

                Assert.StartsWith($@"Unable to update the settings of cube ""Basic"".", cache.Message);
                Assert.Contains("Following settings cannot be edited : /caches/indexCacheSetting", cache.Message);

                // The outline's case sensitivity is kept as it is, and the update does not ask for the automatic configuration, which the server
                // refuses to change for an aggregate storage outline, so that the update is made and not refused.
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { CaseSensitiveMembers = true }, ct);
                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { CalcSumMember = "Total" }, ct);

                Assert.True((await cube.GetOutlineSettingsAsync(ct)).CaseSensitiveMembers);
                Assert.Equal("Total", (await cube.GetOutlineAttributeSettingsAsync(ct)).CalcSumMember);

                var automatic = await Assert.ThrowsAsync<Exception>(() => cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { AutoConfigure = false }, ct));

                Assert.Contains("Following settings cannot be edited : /general/autoConfigure", automatic.Message);

                var count = await Assert.ThrowsAsync<Exception>(() => cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { CalcCountMember = "Number" }, ct));

                Assert.Contains("Following settings cannot be edited : /attributes/calcCountMember", count.Message);

                // A setting that only a block storage application has is refused, and the change before it is made.
                var partial = await Assert.ThrowsAsync<Exception>(() => cube.Application.UpdateSettingsAsync(new EssApplicationSettingsChanges { Description = "Changed in part", TimeoutOnDataBlockLocks = 65 }, ct));

                Assert.StartsWith($@"Unable to update the settings of application ""{AggregateApplication}"".", partial.Message);
                Assert.Contains("Following settings cannot be edited : /general/timeoutOnDataBlockLocks", partial.Message);
                Assert.Equal("Changed in part", (await cube.Application.GetSettingsAsync(ct)).General.Description);

                // A cube that has tracked no query exports a file with nothing in it, which the server refuses to import. The query tracking is
                // turned on first, since not every server has it on for a cube.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { QueryTracking = true }, ct);

                Assert.True((await cube.GetSettingsAsync(ct)).General.QueryTracking);

                await cube.ExportQueryTrackingAsync("empty_tracking.txt", ct);

                var empty = await Assert.ThrowsAsync<Exception>(() => cube.ImportQueryTrackingAsync("empty_tracking.txt", ct));

                Assert.StartsWith($@"Unable to import the query tracking of cube ""Basic"" from ""empty_tracking.txt"".", empty.Message);
                Assert.Contains("is empty", empty.Message);

                // The queries that run are tracked, and exported, and the file they are in is imported again.
                foreach ( var rows in new[] { "[Years].Children", "[Stores].Children", "[Products].Children", "CrossJoin([Years].Children, [Products].Children)" } )
                    await cube.ExecuteMdxQueryAsync($"SELECT {{[Measures].Members}} ON COLUMNS, {{{rows}}} ON ROWS FROM {AggregateApplication}.Basic", cancellationToken: ct);

                await cube.ExportQueryTrackingAsync("tracking.txt", ct);
                await cube.ImportQueryTrackingAsync("tracking.txt", ct);

                // A file that the cube does not have is refused with the server's message, and a name that is a path is refused before it asks.
                var missing = await Assert.ThrowsAsync<Exception>(() => cube.ImportQueryTrackingAsync("no_such_tracking.txt", ct));

                Assert.StartsWith($@"Unable to import the query tracking of cube ""Basic"" from ""no_such_tracking.txt"".", missing.Message);
                Assert.Contains("file not found", missing.Message);

                await Assert.ThrowsAsync<ArgumentException>(() => cube.ExportQueryTrackingAsync("../escaped_tracking.txt", ct));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.ImportQueryTrackingAsync("sub/tracking.txt", ct));

                // A cube that does not track queries has nothing to export or import, and the server says so.
                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { QueryTracking = false }, ct);

                Assert.False((await cube.GetSettingsAsync(ct)).General.QueryTracking);

                var off = await Assert.ThrowsAsync<Exception>(() => cube.ExportQueryTrackingAsync("tracking_off.txt", ct));

                Assert.StartsWith($@"Unable to export the query tracking of cube ""Basic"" to ""tracking_off.txt"".", off.Message);
                Assert.Contains("Query tracking is not enabled or no queries were executed since the last reset of the tracking data", off.Message);

                await cube.UpdateSettingsAsync(new EssCubeSettingsChanges { QueryTracking = true }, ct);

                Assert.True((await cube.GetSettingsAsync(ct)).General.QueryTracking);

                // The alias tables of an aggregate storage cube are the default one and what it has made.
                await cube.SetActiveAliasAsync("Default", ct);

                Assert.Equal("Default", await cube.GetActiveAliasAsync(ct));
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"UpdateSettingsTests - 03 - Essbase_Application_ChangesItsSettings_AndKeepsWhatTheServerDoesNotTake"), Priority(03)]
        public async Task Essbase_Application_ChangesItsSettings_AndKeepsWhatTheServerDoesNotTake()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                await DeleteApplicationsIfPresentAsync(server);

                var application = await server.CreateApplicationAsync(PlainApplication, @"Basic", cancellationToken: ct);

                await application.UpdateSettingsAsync(new EssApplicationSettingsChanges
                {
                    Description                      = "Changed by a test",
                    LogLevel                         = EssApplicationLogLevel.Info,
                    TimeoutOnDataBlockLocks          = 65,
                    MaxAttachmentFileSizeInKbs       = 7,
                    AllowUsersToStartApplication     = false,
                    StartApplicationWhenServerStarts = true,
                    AllowCommands                    = false,
                    AllowUpdates                     = false
                }, ct);

                var settings = await application.GetSettingsAsync(ct);

                Assert.Equal("Changed by a test", settings.General.Description);
                Assert.Equal("INFO", settings.General.LogLevel);
                Assert.Equal(65, settings.General.TimeoutOnDataBlockLocks);
                Assert.Equal(7, settings.General.MaxAttachmentFileSizeInKbs);
                Assert.False(settings.Startup.AllowUsersToStartApplication);
                Assert.True(settings.Startup.StartApplicationWhenServerStarts);
                Assert.False(settings.Security.AllowCommands);
                Assert.True(settings.Security.AllowConnects);
                Assert.False(settings.Security.AllowUpdates);

                // The server takes every log level.
                foreach ( var (level, name) in new[] { (EssApplicationLogLevel.Error, "ERROR"), (EssApplicationLogLevel.Warn, "WARN"), (EssApplicationLogLevel.Info, "INFO"), (EssApplicationLogLevel.Debug, "DEBUG") } )
                {
                    await application.UpdateSettingsAsync(new EssApplicationSettingsChanges { LogLevel = level }, ct);

                    Assert.Equal(name, (await application.GetSettingsAsync(ct)).General.LogLevel);
                }

                // The server lists two configurations once the settings of an application were updated, though none was configured.
                Assert.Equal(new[] { "ASODEFAULTCACHESIZE", "LOGMESSAGELEVEL" }, (await application.GetConfigurationsAsync(ct)).Select(item => item.Key).Order(StringComparer.Ordinal));
                Assert.Equal("DEBUG", (await application.GetConfigurationAsync("LOGMESSAGELEVEL", ct)).Value, ignoreCase: true);

                // An application that the server does not have is refused with its message.
                var other = await server.GetApplicationAsync(PlainApplication, ct);

                await application.DeleteAsync(ct);

                var missing = await Assert.ThrowsAsync<Exception>(() => other.UpdateSettingsAsync(new EssApplicationSettingsChanges { Description = "x" }, ct));

                Assert.StartsWith($@"Unable to update the settings of application ""{PlainApplication}"".", missing.Message);
                Assert.Contains("does not exist", missing.Message);
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"UpdateSettingsTests - 04 - Essbase_CubeWithNoAttributeDimensions_TakesEveryAttributeSetting_AndEveryValueOfThem"), Priority(04)]
        public async Task Essbase_CubeWithNoAttributeDimensions_TakesEveryAttributeSetting_AndEveryValueOfThem()
        {
            var server = GetEssServer();
            var ct     = TestContext.Current.CancellationToken;

            try
            {
                await DeleteApplicationsIfPresentAsync(server);

                var cube = await (await server.CreateApplicationAsync(PlainApplication, @"Basic", cancellationToken: ct)).GetCubeAsync(@"Basic", ct);

                await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges
                {
                    TrueMemberName    = "Yes",
                    FalseMemberName   = "No",
                    CalcDimensionName = "Calculations",
                    CalcSumMember     = "Total",
                    CalcCountMember   = "Number",
                    CalcMinimumMember = "Lowest",
                    CalcMaximumMember = "Highest",
                    CalcAverageMember = "Mean"
                }, ct);

                var attributes = await cube.GetOutlineAttributeSettingsAsync(ct);

                Assert.Equal("Yes",          attributes.TrueMemberName);
                Assert.Equal("No",           attributes.FalseMemberName);
                Assert.Equal("Calculations", attributes.CalcDimensionName);
                Assert.Equal("Total",        attributes.CalcSumMember);
                Assert.Equal("Number",       attributes.CalcCountMember);
                Assert.Equal("Lowest",       attributes.CalcMinimumMember);
                Assert.Equal("Highest",      attributes.CalcMaximumMember);
                Assert.Equal("Mean",         attributes.CalcAverageMember);

                // The server keeps what it had for a value that it does not know, so each value is read back. The first of each is what the
                // outline has to begin with, so it is set last.
                foreach ( var (value, name) in new[] { (EssPrefixSuffixValue.Parent, "Parent"), (EssPrefixSuffixValue.GrandparentAndParent, "Grandparent and parent"), (EssPrefixSuffixValue.AllAncestors, "All ancestors"), (EssPrefixSuffixValue.Dimension, "Dimension"), (EssPrefixSuffixValue.None, "None") } )
                {
                    await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { PrefixSuffixValue = value }, ct);

                    Assert.Equal(name, (await cube.GetOutlineAttributeSettingsAsync(ct)).PrefixSuffixValue);
                }

                foreach ( var (value, name) in new[] { (EssPrefixSuffixSeparator.Pipe, "Pipe"), (EssPrefixSuffixSeparator.Caret, "Caret"), (EssPrefixSuffixSeparator.Underscore, "Underscore") } )
                {
                    await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { PrefixSuffixSeparator = value }, ct);

                    Assert.Equal(name, (await cube.GetOutlineAttributeSettingsAsync(ct)).PrefixSuffixSeparator);
                }

                foreach ( var (value, name) in new[] { (EssPrefixSuffixFormat.Suffix, "Suffix"), (EssPrefixSuffixFormat.Prefix, "Prefix") } )
                {
                    await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { PrefixSuffixFormat = value }, ct);

                    Assert.Equal(name, (await cube.GetOutlineAttributeSettingsAsync(ct)).PrefixSuffixFormat);
                }

                foreach ( var (value, name) in new[] { (EssDateMemberNames.DayFirst, "Day First (dd-mm-yyyy)"), (EssDateMemberNames.MonthFirst, "Month First (mm-dd-yyyy)") } )
                {
                    await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { DateMemberNames = value }, ct);

                    Assert.Equal(name, (await cube.GetOutlineAttributeSettingsAsync(ct)).DateMemberNames);
                }

                foreach ( var (value, name) in new[] { (EssNumericRanges.LowerBoundInclusive, "Lower bound inclusive"), (EssNumericRanges.UpperBoundInclusive, "Upper bound inclusive") } )
                {
                    await cube.UpdateOutlineSettingsAsync(new EssOutlineSettingsChanges { NumericRangesRepresent = value }, ct);

                    Assert.Equal(name, (await cube.GetOutlineAttributeSettingsAsync(ct)).NumericRangesRepresent);
                }
            }
            finally
            {
                await DeleteApplicationsIfPresentAsync(server);
            }
        }

        #region Helpers

        /// <summary>
        /// Reads the date format that the outline of a cube writes dates in, which the library does not give, through the generated API.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private async Task<string> GetDateFormatAsync( IEssCube cube )
        {
            var connection    = GetEssConnection();
            var configuration = new EssSharp.Client.Configuration()
            {
                BasePath    = $"{connection.Server?.TrimEnd('/')}/rest/v1",
                Username    = connection.Username,
                Password    = connection.Password,
                AccessToken = connection.AccessToken is { Length: > 0 } accessToken ? accessToken : null
            };

            var client   = new EssSharp.Client.ApiClient(configuration.BasePath);
            var settings = await new EssSharp.Api.DatabaseSettingsAndStatisticsApi(client, client, configuration).DatabaseSettingsStatisticsGetOutlineSettingsAsync(applicationName: cube.Application.Name, databaseName: cube.Name, cancellationToken: TestContext.Current.CancellationToken);

            return settings.General.DateFormat;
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
        /// Copies the application ASOSamp, whose cube Basic is an aggregate storage cube that has members, and returns the copy's cube. An
        /// aggregate storage application has one cube, so the copy is of the whole application. ASOSamp is only read. For a few seconds
        /// after the copy a server may refuse requests about the new cube, so its settings are read until it takes them.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfAsoSampAsync( IEssServer server )
        {
            var ct = TestContext.Current.CancellationToken;

            await DeleteApplicationsIfPresentAsync(server);

            await (await server.GetApplicationAsync(@"ASOSamp", ct)).CopyAsync(AggregateApplication, ct);

            var cube = await server.GetApplicationAsync(AggregateApplication, ct).GetCubeAsync(@"Basic", ct);

            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    await cube.GetSettingsAsync(ct);

                    return cube;
                }
                catch ( Exception e ) when ( attempt < 30 && e.Message.Contains("Client Commands are currently not being accepted") )
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), ct);
                }
            }
        }

        /// <summary>
        /// Deletes every application these tests create.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task DeleteApplicationsIfPresentAsync( IEssServer server )
        {
            foreach ( var name in new[] { BlockApplication, AggregateApplication, PlainApplication } )
            {
                var existing = (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == name);

                if ( existing != null )
                    await existing.DeleteAsync(CancellationToken.None);
            }
        }

        #endregion
    }
}
