using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of what a cube and an application can tell of their settings and statistics, against a loopback stub that
    /// answers as the server does: each section as an object named for it, a cube of each storage type that has the sections of its
    /// type, and a refusal of the sections that it does not have. The stub holds the application Sample with the block storage cube
    /// Basic and the aggregate storage cube Aso. Its values are numbered, so that a value read from the wrong place is told from the
    /// right one, and what the server answers for real cubes is what the live tests find.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class SettingsTests
    {
        private const string _root = "/essbase/rest/v1/applications/Sample";

        #region Cube Settings

        [Fact(DisplayName = "SettingsTests - GetSettingsAsync_OfABlockStorageCube_AsksForEveryGroup_AndGivesEachWithItsValues")]
        public async Task GetSettingsAsync_OfABlockStorageCube_AsksForEveryGroup_AndGivesEachWithItsValues()
        {
            using var stub = Stub();

            var settings = await (await GetCubeAsync(stub, "Basic")).GetSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Basic/settings?expand=all HTTP/1.1", RequestLine(stub.Requests.Last()));

            Assert.Equal("Basic cube",    settings.General.Description);
            Assert.True(settings.General.QueryTracking);

            Assert.False(settings.Startup.AllowUsersToStartCube);
            Assert.True(settings.Startup.StartCubeWhenApplicationStarts);

            AssertNumbered(settings.Calculation);
            AssertNumbered(settings.Buffers);
            AssertNumbered(settings.Caches);
            AssertNumbered(settings.Transactions);

            // The groups of an aggregate storage cube are not the groups of this cube.
            Assert.Null(settings.Compression);
        }

        [Fact(DisplayName = "SettingsTests - GetSettingsAsync_OfAnAggregateStorageCube_GivesItsGroups_AndNullForTheOthers")]
        public async Task GetSettingsAsync_OfAnAggregateStorageCube_GivesItsGroups_AndNullForTheOthers()
        {
            using var stub = Stub();

            var settings = await (await GetCubeAsync(stub, "Aso")).GetSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("Aso cube", settings.General.Description);
            Assert.False(settings.General.QueryTracking);

            AssertNumbered(settings.Buffers);

            Assert.Equal(2, settings.Compression.Count);
            AssertCompression(settings.Compression[0], "Measures", true,  5, 4.5, 2.5, 6.25);
            AssertCompression(settings.Compression[1], "Years",    false, 2, 1.5, 2.25, 16.75);

            Assert.Null(settings.Startup);
            Assert.Null(settings.Calculation);
            Assert.Null(settings.Caches);
            Assert.Null(settings.Transactions);
        }

        [Fact(DisplayName = "SettingsTests - GetSettingsAsync_WhenTheAnswerHasNoGeneralSettings_Throws")]
        public async Task GetSettingsAsync_WhenTheAnswerHasNoGeneralSettings_Throws()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_root}/databases/Basic/settings?") ? (HttpStatusCode.OK, "{}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub, "Basic")).GetSettingsAsync(TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to get the settings of cube ""Basic"". The server returned no general settings.", exception.Message);
        }

        [Fact(DisplayName = "SettingsTests - ASectionOfABlockStorageCube_IsGotFromItsOwnEndpoint_WithItsOwnValues")]
        public async Task ASectionOfABlockStorageCube_IsGotFromItsOwnEndpoint_WithItsOwnValues()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, "Basic");
            var ct   = TestContext.Current.CancellationToken;

            var startup = await cube.GetStartupSettingsAsync(ct);
            Assert.Equal($"GET {_root}/databases/Basic/settings/startup HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.False(startup.AllowUsersToStartCube);
            Assert.True(startup.StartCubeWhenApplicationStarts);

            AssertNumbered(await cube.GetCalculationSettingsAsync(ct));
            Assert.Equal($"GET {_root}/databases/Basic/settings/calculation HTTP/1.1", RequestLine(stub.Requests.Last()));

            AssertNumbered(await cube.GetBufferSettingsAsync(ct));
            Assert.Equal($"GET {_root}/databases/Basic/settings/buffers HTTP/1.1", RequestLine(stub.Requests.Last()));

            AssertNumbered(await cube.GetCacheSettingsAsync(ct));
            Assert.Equal($"GET {_root}/databases/Basic/settings/caches HTTP/1.1", RequestLine(stub.Requests.Last()));

            AssertNumbered(await cube.GetTransactionSettingsAsync(ct));
            Assert.Equal($"GET {_root}/databases/Basic/settings/transactions HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        [Fact(DisplayName = "SettingsTests - TheBufferSettings_OfAnAggregateStorageCube_AreGivenToo")]
        public async Task TheBufferSettings_OfAnAggregateStorageCube_AreGivenToo()
        {
            using var stub = Stub();

            AssertNumbered(await (await GetCubeAsync(stub, "Aso")).GetBufferSettingsAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "SettingsTests - GetCompressionSettingsAsync_ListsEachDimension_AndGivesNoneAsAnEmptyList")]
        public async Task GetCompressionSettingsAsync_ListsEachDimension_AndGivesNoneAsAnEmptyList()
        {
            var none = false;

            using var stub = Stub(refuse: line => none && line.Contains("/settings/compression ") ? (HttpStatusCode.OK, @"{""compression"":[]}") : null);

            var cube = await GetCubeAsync(stub, "Aso");

            var compression = await cube.GetCompressionSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Aso/settings/compression HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal(2, compression.Count);
            AssertCompression(compression[0], "Measures", true,  5, 4.5, 2.5, 6.25);
            AssertCompression(compression[1], "Years",    false, 2, 1.5, 2.25, 16.75);

            none = true;

            Assert.Empty(await cube.GetCompressionSettingsAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "SettingsTests - GetCompressionInfoAsync_GivesTheDimensions_AndWithFetchAsksTheServerToStartItsJob")]
        public async Task GetCompressionInfoAsync_GivesTheDimensions_AndWithFetchAsksTheServerToStartItsJob()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, "Aso");
            var ct   = TestContext.Current.CancellationToken;

            var info = await cube.GetCompressionInfoAsync(cancellationToken: ct);

            // Without fetch, the request does not say so.
            Assert.Equal($"GET {_root}/databases/Aso/settings/compressioninfo HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Null(info.Message);
            Assert.Equal(2, info.Dimensions.Count);
            AssertCompression(info.Dimensions[0], "<No Compression Dimension>", false, 0, 1, 8, 19.5);
            AssertCompression(info.Dimensions[1], "Measures",                   true,  5, 4.5, 2.5, 6.25);

            var started = await cube.GetCompressionInfoAsync(fetch: true, cancellationToken: ct);

            Assert.Equal($"GET {_root}/databases/Aso/settings/compressioninfo?fetch=true HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("Compression information job 14 is in progress.", started.Message);
            Assert.Empty(started.Dimensions);
        }

        [Fact(DisplayName = "SettingsTests - GetCompressionInfoAsync_OfACubeWithNoInformation_GivesNoMessageAndNoDimensions")]
        public async Task GetCompressionInfoAsync_OfACubeWithNoInformation_GivesNoMessageAndNoDimensions()
        {
            // The server answers an empty object for a cube that never had the job.
            using var stub = Stub(refuse: line => line.Contains("/settings/compressioninfo ") ? (HttpStatusCode.OK, "{}") : null);

            var info = await (await GetCubeAsync(stub, "Aso")).GetCompressionInfoAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Null(info.Message);
            Assert.Empty(info.Dimensions);
        }

        [Fact(DisplayName = "SettingsTests - GetOutlineAttributeSettingsAsync_GivesEachSetting_AndNullForThoseAnAggregateStorageCubeLacks")]
        public async Task GetOutlineAttributeSettingsAsync_GivesEachSetting_AndNullForThoseAnAggregateStorageCubeLacks()
        {
            using var stub = Stub();

            var block = await (await GetCubeAsync(stub, "Basic")).GetOutlineAttributeSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Basic/settings/outline/attributes HTTP/1.1", RequestLine(stub.Requests.Last()));
            AssertNumbered(block);

            var aggregate = await (await GetCubeAsync(stub, "Aso")).GetOutlineAttributeSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("Parent",       aggregate.PrefixSuffixValue);
            Assert.Equal("Sum",          aggregate.CalcSumMember);
            Assert.Null(aggregate.CalcCountMember);
            Assert.Null(aggregate.CalcMinimumMember);
            Assert.Null(aggregate.CalcMaximumMember);
            Assert.Null(aggregate.CalcAverageMember);
        }

        [Fact(DisplayName = "SettingsTests - GetOutlineDateFormatsAsync_ListsTheFormatsWithTheirExamples")]
        public async Task GetOutlineDateFormatsAsync_ListsTheFormatsWithTheirExamples()
        {
            using var stub = Stub();

            var formats = await (await GetCubeAsync(stub, "Basic")).GetOutlineDateFormatsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Basic/settings/outline/dateformats HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal(new[] { "mon dd yyyy", "yyyy-mm-dd" }, formats.Select(format => format.Format));
            Assert.Equal(new[] { "Dec 15 2026", "2026-12-15" }, formats.Select(format => format.Example));
        }

        #endregion

        #region Cube Statistics

        [Fact(DisplayName = "SettingsTests - GetStatisticsAsync_AsksForEveryGroup_AndGivesEachWithItsValues")]
        public async Task GetStatisticsAsync_AsksForEveryGroup_AndGivesEachWithItsValues()
        {
            using var stub = Stub();

            var statistics = await (await GetCubeAsync(stub, "Basic")).GetStatisticsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Basic/statistics?expand=all HTTP/1.1", RequestLine(stub.Requests.Last()));

            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1797342392000).DateTime, statistics.General.StartTime);
            Assert.Equal(new TimeSpan(0, 1, 28, 10), statistics.General.ElapsedTime);
            Assert.Equal(10,       statistics.General.NumberOfConnections);
            Assert.Equal(11,       statistics.General.NumberOfDimensions);
            Assert.Equal("Loaded", statistics.General.LoadStatus);

            AssertNumbered(statistics.Storage, nameof(EssCubeStorageStatistics.Dimensions));
            AssertNumbered(statistics.Runtime);
        }

        [Fact(DisplayName = "SettingsTests - GetStorageStatisticsAsync_GivesNoDimensionsForABlockStorageCube_AndListsThemForAnAggregateStorageCube")]
        public async Task GetStorageStatisticsAsync_GivesNoDimensionsForABlockStorageCube_AndListsThemForAnAggregateStorageCube()
        {
            using var stub = Stub();

            var block = await (await GetCubeAsync(stub, "Basic")).GetStorageStatisticsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Basic/statistics/storage HTTP/1.1", RequestLine(stub.Requests.Last()));
            AssertNumbered(block, nameof(EssCubeStorageStatistics.Dimensions));
            Assert.Empty(block.Dimensions);

            var aggregate = await (await GetCubeAsync(stub, "Aso")).GetStorageStatisticsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "Income Level", "Geography" }, aggregate.Dimensions.Select(dimension => dimension.Name));
            Assert.Equal(new[] { "2", "7" },                    aggregate.Dimensions.Select(dimension => dimension.Levels));
            Assert.Equal(new[] { 3.0, 22.0 },                   aggregate.Dimensions.Select(dimension => dimension.Bits));
        }

        [Fact(DisplayName = "SettingsTests - GetRuntimeStatisticsAsync_GivesEachValue")]
        public async Task GetRuntimeStatisticsAsync_GivesEachValue()
        {
            using var stub = Stub();

            AssertNumbered(await (await GetCubeAsync(stub, "Basic")).GetRuntimeStatisticsAsync(TestContext.Current.CancellationToken));

            Assert.Equal($"GET {_root}/databases/Basic/statistics/runtime HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        #endregion

        #region Application

        [Fact(DisplayName = "SettingsTests - GetSettingsAsync_OfAnApplication_AsksForEveryGroup_AndGivesEachWithItsValues")]
        public async Task GetSettingsAsync_OfAnApplication_AsksForEveryGroup_AndGivesEachWithItsValues()
        {
            using var stub = Stub();

            var settings = await (await GetApplicationAsync(stub)).GetSettingsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/settings?expand=all HTTP/1.1", RequestLine(stub.Requests.Last()));

            Assert.Equal("Sample application", settings.General.Description);
            Assert.Equal("WARNING",            settings.General.LogLevel);
            Assert.Equal(61,                   settings.General.TimeoutOnDataBlockLocks);
            Assert.Equal(62,                   settings.General.MaxAttachmentFileSizeInKbs);
            Assert.Equal(63,                   settings.General.PendingCacheSizeLimitInMbs);

            Assert.False(settings.Startup.AllowUsersToStartApplication);
            Assert.True(settings.Startup.StartApplicationWhenServerStarts);

            Assert.True(settings.Security.AllowCommands);
            Assert.False(settings.Security.AllowConnects);
            Assert.True(settings.Security.AllowUpdates);
        }

        [Fact(DisplayName = "SettingsTests - ASectionOfAnApplication_IsGotFromItsOwnEndpoint")]
        public async Task ASectionOfAnApplication_IsGotFromItsOwnEndpoint()
        {
            using var stub = Stub();

            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            var startup = await application.GetStartupSettingsAsync(ct);

            Assert.Equal($"GET {_root}/settings/startup HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.False(startup.AllowUsersToStartApplication);
            Assert.True(startup.StartApplicationWhenServerStarts);

            var security = await application.GetSecuritySettingsAsync(ct);

            Assert.Equal($"GET {_root}/settings/security HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.True(security.AllowCommands);
            Assert.False(security.AllowConnects);
            Assert.True(security.AllowUpdates);
        }

        [Fact(DisplayName = "SettingsTests - GetStatisticsAsync_OfAnApplication_GivesItsValues")]
        public async Task GetStatisticsAsync_OfAnApplication_GivesItsValues()
        {
            using var stub = Stub();

            var statistics = await (await GetApplicationAsync(stub)).GetStatisticsAsync(TestContext.Current.CancellationToken);

            // The server answers the values themselves, not an object for each group.
            Assert.Equal($"GET {_root}/statistics HTTP/1.1", RequestLine(stub.Requests.Last()));

            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1797347689000).DateTime, statistics.StartTime);
            Assert.Equal(new TimeSpan(2, 3, 4, 5), statistics.ElapsedTime);
            Assert.Equal(7,        statistics.NumberOfConnections);
            Assert.Equal("Loaded", statistics.LoadStatus);
        }

        #endregion

        #region Elapsed Time

        [Theory(DisplayName = "SettingsTests - TheElapsedTime_IsTheServersDaysHoursMinutesAndSeconds_OrNullWhenItIsNotInThatForm")]
        [InlineData("0:0:0:5",    "0.00:00:05")]
        [InlineData("0:1:28:10",  "0.01:28:10")]
        [InlineData("123:23:59:59", "123.23:59:59")]
        [InlineData("1:2:3",      null)]
        [InlineData("1:2:3:4:5",  null)]
        [InlineData("a:b:c:d",    null)]
        [InlineData("1:-2:3:4",   null)]
        [InlineData("1: 2:3:4",   null)]
        [InlineData("",           null)]
        [InlineData("2147483648:0:0:0", null)]
        [InlineData("99999999:0:0:0",   null)]
        public async Task TheElapsedTime_IsTheServersDaysHoursMinutesAndSeconds_OrNullWhenItIsNotInThatForm( string text, string expected )
        {
            using var stub = Stub(elapsed: text);

            var cube        = await GetCubeAsync(stub, "Basic");
            var application = await GetApplicationAsync(stub);

            var expectedTime = expected is null ? (TimeSpan?)null : TimeSpan.Parse(expected, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(expectedTime, (await cube.GetStatisticsAsync(TestContext.Current.CancellationToken)).General.ElapsedTime);
            Assert.Equal(expectedTime, (await application.GetStatisticsAsync(TestContext.Current.CancellationToken)).ElapsedTime);
        }

        #endregion

        #region What an Answer Leaves Out

        [Fact(DisplayName = "SettingsTests - AnAnswerOfASectionThatIsNotThere_GivesNullForIt_AndAStandaloneCallForItThrows")]
        public async Task AnAnswerOfASectionThatIsNotThere_GivesNullForIt_AndAStandaloneCallForItThrows()
        {
            // A group that the answer to the call for the whole leaves out is null, and the general group is the one that the call needs.
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_root}/databases/Basic/settings?expand=all ")  ? (HttpStatusCode.OK, @"{""general"":{""description"":""d"",""queryTracking"":false}}")
                                                : line.StartsWith($"GET {_root}/settings?expand=all ")                  ? (HttpStatusCode.OK, @"{""general"":{""description"":""d""}}")
                                                : line.StartsWith($"GET {_root}/databases/Basic/statistics?expand=all ") ? (HttpStatusCode.OK, @"{""general"":{""databaseStartTime"":1797342392123,""databaseElapsedTime"":""0:0:0:1"",""numberOfConnections"":1,""numberOfDimensions"":2,""loadStatus"":""Not loaded""}}")
                                                : line.StartsWith($"GET {_root}/databases/Basic/settings/buffers ")      ? (HttpStatusCode.OK, "{}")
                                                : null);

            var cube        = await GetCubeAsync(stub, "Basic");
            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            var settings = await cube.GetSettingsAsync(ct);

            Assert.Equal("d", settings.General.Description);
            Assert.Null(settings.Buffers);
            Assert.Null(settings.Compression);

            var applicationSettings = await application.GetSettingsAsync(ct);

            Assert.Equal("d", applicationSettings.General.Description);
            Assert.Null(applicationSettings.Startup);
            Assert.Null(applicationSettings.Security);

            var statistics = await cube.GetStatisticsAsync(ct);

            Assert.Null(statistics.Storage);
            Assert.Null(statistics.Runtime);
            Assert.Equal("Not loaded", statistics.General.LoadStatus);

            // The start time is the server's, to the millisecond. A time that the server gives is the clock of the time zone it counts
            // the milliseconds from, as every time of the library is, so its kind is not given.
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1797342392123).DateTime, statistics.General.StartTime);
            Assert.Equal(123, statistics.General.StartTime.Millisecond);
            Assert.Equal(DateTimeKind.Unspecified, statistics.General.StartTime.Kind);

            // The call for the group itself has nothing to give when the answer leaves it out.
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.GetBufferSettingsAsync(ct));

            Assert.Equal(@"Unable to get the buffer settings of cube ""Basic"". The server returned no buffer settings.", exception.Message);
        }

        [Fact(DisplayName = "SettingsTests - AnEntryOfAListThatIsNull_IsLeftOut_OfEveryList")]
        public async Task AnEntryOfAListThatIsNull_IsLeftOut_OfEveryList()
        {
            const string dimension = @"{""dimensionName"":""A"",""isCompression"":true,""storedLevel0Members"":1.0,""averageBundleFill"":1.0,""averageValueLength"":1.0,""level0MB"":1.0}";

            using var stub = Stub(refuse: line =>
                line.StartsWith($"GET {_root}/databases/Aso/settings?expand=all ")           ? (HttpStatusCode.OK, @"{""general"":{""description"":""d""},""compression"":[null," + dimension + "]}")
              : line.StartsWith($"GET {_root}/databases/Aso/settings/compression ")          ? (HttpStatusCode.OK, @"{""compression"":[null," + dimension + "]}")
              : line.StartsWith($"GET {_root}/databases/Aso/settings/compressioninfo ")      ? (HttpStatusCode.OK, @"{""compressionInfo"":[null," + dimension + "]}")
              : line.StartsWith($"GET {_root}/databases/Aso/statistics/storage ")           ? (HttpStatusCode.OK, @"{""storage"":{""dimensions"":[null,{""name"":""D"",""levels"":""1"",""bits"":1.0}]}}")
              : line.StartsWith($"GET {_root}/databases/Aso/settings/outline/dateformats ") ? (HttpStatusCode.OK, @"[null,{""name"":""n"",""value"":""v""}]")
              : null);

            var cube = await GetCubeAsync(stub, "Aso");
            var ct   = TestContext.Current.CancellationToken;

            Assert.Single((await cube.GetSettingsAsync(ct)).Compression);
            Assert.Single(await cube.GetCompressionSettingsAsync(ct));
            Assert.Single((await cube.GetCompressionInfoAsync(cancellationToken: ct)).Dimensions);
            Assert.Single((await cube.GetStorageStatisticsAsync(ct)).Dimensions);
            Assert.Single(await cube.GetOutlineDateFormatsAsync(ct));
        }

        [Fact(DisplayName = "SettingsTests - ACompressionInformationWithAnEmptyMessage_GivesNoMessage")]
        public async Task ACompressionInformationWithAnEmptyMessage_GivesNoMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_root}/databases/Aso/settings/compressioninfo ") ? (HttpStatusCode.OK, @"{""message"":"""",""compressionInfo"":[]}") : null);

            var info = await (await GetCubeAsync(stub, "Aso")).GetCompressionInfoAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Null(info.Message);
            Assert.Empty(info.Dimensions);
        }

        [Fact(DisplayName = "SettingsTests - TheSecuritySettingsOfAnApplication_AreEachGivenToTheirOwnProperty")]
        public async Task TheSecuritySettingsOfAnApplication_AreEachGivenToTheirOwnProperty()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_root}/settings/security ") ? (HttpStatusCode.OK, @"{""security"":{""allowCommands"":true,""allowConnects"":true,""allowUpdates"":false}}") : null);

            var security = await (await GetApplicationAsync(stub)).GetSecuritySettingsAsync(TestContext.Current.CancellationToken);

            Assert.True(security.AllowCommands);
            Assert.True(security.AllowConnects);
            Assert.False(security.AllowUpdates);
        }

        #endregion

        #region Text of the Results

        [Fact(DisplayName = "SettingsTests - ToString_OfEachResult_NamesEachOfItsValues")]
        public async Task ToString_OfEachResult_NamesEachOfItsValues()
        {
            using var stub = Stub();

            var block       = await GetCubeAsync(stub, "Basic");
            var aggregate   = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            var compression = (await aggregate.GetCompressionSettingsAsync(ct))[0];

            Assert.Equal("EssCubeCompressionSettings { DimensionName = Measures, IsCompressionDimension = True, StoredLevel0Members = 5, AverageBundleFill = 4.5, AverageValueLength = 2.5, Level0Megabytes = 6.25 }", compression.ToString());

            // A result that holds others is the names of its values and the text of each of them, and null is left empty, as in the others.
            var settings = (await block.GetSettingsAsync(ct)).ToString();

            Assert.StartsWith("EssCubeSettings { General = EssCubeGeneralSettings { ", settings);
            Assert.Contains(", Caches = EssCubeCacheSettings { ", settings);
            Assert.EndsWith(", Compression = null }", settings);

            Assert.Contains(", Compression = [EssCubeCompressionSettings { DimensionName = Measures,", (await aggregate.GetSettingsAsync(ct)).ToString());
            Assert.Contains(", Startup = , ", (await aggregate.GetSettingsAsync(ct)).ToString());

            var statistics = (await block.GetStatisticsAsync(ct)).ToString();

            Assert.StartsWith("EssCubeStatistics { General = EssCubeGeneralStatistics { ", statistics);
            Assert.Contains(", Storage = EssCubeStorageStatistics { Dimensions = [], MaxKeyLengthBits = ", statistics);
            Assert.EndsWith(", IndexFileSize = " + (await block.GetStorageStatisticsAsync(ct)).IndexFileSize + " }, Runtime = " + (await block.GetRuntimeStatisticsAsync(ct)) + " }", statistics);

            Assert.StartsWith("EssCubeRuntimeStatistics { CacheHitRatio = ", (await block.GetRuntimeStatisticsAsync(ct)).ToString());
            Assert.StartsWith("EssCubeStorageStatistics { Dimensions = [EssCubeStatisticsDimension { Name = ", (await aggregate.GetStorageStatisticsAsync(ct)).ToString());
            Assert.StartsWith("EssCubeCompressionInfo { Message = , Dimensions = [EssCubeCompressionSettings { ", (await aggregate.GetCompressionInfoAsync(cancellationToken: ct)).ToString());
            Assert.StartsWith("EssCubeCompressionInfo { Message = Compression information job 14 is in progress., Dimensions = [] }", (await aggregate.GetCompressionInfoAsync(true, ct)).ToString());

            var applicationSettings = (await application.GetSettingsAsync(ct)).ToString();

            Assert.StartsWith("EssApplicationSettings { General = EssApplicationGeneralSettings { ", applicationSettings);
            Assert.Contains(", Security = EssApplicationSecuritySettings { ", applicationSettings);

            // Each of them names every one of its values, and so does each result that it holds, down to the last.
            foreach ( var result in new object[]
            {
                compression,
                await block.GetSettingsAsync(ct),
                await aggregate.GetSettingsAsync(ct),
                await block.GetStatisticsAsync(ct),
                await block.GetRuntimeStatisticsAsync(ct),
                await aggregate.GetStorageStatisticsAsync(ct),
                await aggregate.GetCompressionInfoAsync(cancellationToken: ct),
                new EssOutlineSettings(true, false),
                new EssOutlineAttributeSettings("Suffix", "_", "Ancestor", "True", "False", "Date", "Tops", "Attribute Calculations", "Sum", "Count", "Min", "Max", "Avg"),
                await application.GetSettingsAsync(ct)
            } )
            {
                AssertNamesEachValue(result);
            }
        }

        /// <summary>
        /// Asserts that the text of a result names each of its properties, and that so does the text of each result that it holds.
        /// </summary>
        /// <param name="result">The result.</param>
        private static void AssertNamesEachValue( object result )
        {
            var text = result.ToString();

            foreach ( var property in result.GetType().GetProperties() )
            {
                Assert.Contains($"{property.Name} = ", text);

                var value = property.GetValue(result);

                foreach ( var held in value is System.Collections.IEnumerable items && value is not string ? items.Cast<object>() : new[] { value } )
                {
                    if ( held is not null && held.GetType().Namespace == "EssSharp" && !held.GetType().IsEnum )
                        AssertNamesEachValue(held);
                }
            }
        }

        #endregion

        #region Refusals and Failures

        [Theory(DisplayName = "SettingsTests - ASectionThatTheCubesStorageTypeLacks_ThrowsWithTheServersMessage")]
        [InlineData("Aso",   "startup settings",     "Startup settings are available only for BSO cube")]
        [InlineData("Aso",   "calculation settings", "Calculation settings are available only for BSO cube")]
        [InlineData("Aso",   "cache settings",       "Caches settings are available only for BSO cube")]
        [InlineData("Aso",   "transaction settings", "Transactions settings are available only for BSO cube")]
        [InlineData("Basic", "compression settings", "Compression settings are available only for ASO cube")]
        [InlineData("Basic", "compression information", "Compression settings are available only for ASO cube")]
        public async Task ASectionThatTheCubesStorageTypeLacks_ThrowsWithTheServersMessage( string cubeName, string noun, string refusal )
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub, cubeName);
            var ct   = TestContext.Current.CancellationToken;

            var exception = await Assert.ThrowsAsync<Exception>(() => noun switch
            {
                "startup settings"         => cube.GetStartupSettingsAsync(ct),
                "calculation settings"     => cube.GetCalculationSettingsAsync(ct),
                "cache settings"           => cube.GetCacheSettingsAsync(ct),
                "transaction settings"     => cube.GetTransactionSettingsAsync(ct),
                "compression settings"     => cube.GetCompressionSettingsAsync(ct),
                "compression information"  => cube.GetCompressionInfoAsync(cancellationToken: ct),
                _                          => throw new InvalidOperationException()
            });

            Assert.StartsWith($@"Unable to get the {noun} of cube ""{cubeName}"".", exception.Message);
            Assert.Contains(refusal, exception.Message);
        }

        [Fact(DisplayName = "SettingsTests - ASectionThatTheAnswerLacks_Throws_AsDoesAnAnswerOfNothing")]
        public async Task ASectionThatTheAnswerLacks_Throws_AsDoesAnAnswerOfNothing()
        {
            // The sections are objects named for them, so an answer without the object has no section.
            using var stub = Stub(refuse: line => line.Contains("/settings/") || line.Contains("/statistics/") || line.Contains("/settings/outline/dateformats") ? (HttpStatusCode.OK, "{}") : null);

            var cube = await GetCubeAsync(stub, "Basic");
            var ct   = TestContext.Current.CancellationToken;

            async Task AssertNoneAsync( Task call, string noun )
            {
                var exception = await Assert.ThrowsAsync<Exception>(() => call);

                Assert.Equal($@"Unable to get the {noun} of cube ""Basic"". The server returned no {noun}.", exception.Message);
            }

            await AssertNoneAsync(cube.GetStartupSettingsAsync(ct),         "startup settings");
            await AssertNoneAsync(cube.GetCalculationSettingsAsync(ct),     "calculation settings");
            await AssertNoneAsync(cube.GetBufferSettingsAsync(ct),          "buffer settings");
            await AssertNoneAsync(cube.GetCacheSettingsAsync(ct),           "cache settings");
            await AssertNoneAsync(cube.GetTransactionSettingsAsync(ct),     "transaction settings");
            await AssertNoneAsync(cube.GetCompressionSettingsAsync(ct),     "compression settings");
            await AssertNoneAsync(cube.GetOutlineAttributeSettingsAsync(ct), "outline attribute settings");
            await AssertNoneAsync(cube.GetRuntimeStatisticsAsync(ct),       "runtime statistics");
            await AssertNoneAsync(cube.GetStorageStatisticsAsync(ct),       "storage statistics");
        }

        [Fact(DisplayName = "SettingsTests - AnApplicationsSectionThatTheAnswerLacks_Throws_AsDoesAnAnswerOfNothing")]
        public async Task AnApplicationsSectionThatTheAnswerLacks_Throws_AsDoesAnAnswerOfNothing()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_root}/settings") || line.StartsWith($"GET {_root}/statistics") ? (HttpStatusCode.OK, "{}") : null);

            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            var startup  = await Assert.ThrowsAsync<Exception>(() => application.GetStartupSettingsAsync(ct));
            var security = await Assert.ThrowsAsync<Exception>(() => application.GetSecuritySettingsAsync(ct));
            var settings = await Assert.ThrowsAsync<Exception>(() => application.GetSettingsAsync(ct));

            Assert.Equal(@"Unable to get the startup settings of application ""Sample"". The server returned no startup settings.",   startup.Message);
            Assert.Equal(@"Unable to get the security settings of application ""Sample"". The server returned no security settings.", security.Message);
            Assert.Equal(@"Unable to get the settings of application ""Sample"". The server returned no general settings.",           settings.Message);

            // The statistics are the values themselves, which an empty object gives each as its default.
            Assert.Null((await application.GetStatisticsAsync(ct)).ElapsedTime);
        }

        [Fact(DisplayName = "SettingsTests - AnAnswerThatTheServerRefusesWithoutAMessage_ThrowsTheStatusAlone")]
        public async Task AnAnswerThatTheServerRefusesWithoutAMessage_ThrowsTheStatusAlone()
        {
            // A list of date formats is the answer that is not an object, and its refusal is read as an error of the client's own, which
            // gives what the server said, if it said anything, after the status.
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_root}/databases/Basic/settings/outline/dateformats ") ? (HttpStatusCode.BadRequest, "{}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub, "Basic")).GetOutlineDateFormatsAsync(TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to get the outline date formats of cube ""Basic"". The request failed with status code 400 (BadRequest).", exception.Message);
        }

        [Fact(DisplayName = "SettingsTests - AnAnswerThatIsNull_Throws_AsDoesAnAnswerOfNothing")]
        public async Task AnAnswerThatIsNull_Throws_AsDoesAnAnswerOfNothing()
        {
            using var stub = Stub(refuse: line => line.Contains("/settings/outline/dateformats") || line.Contains("/settings/compressioninfo") || line.StartsWith($"GET {_root}/statistics ") || line.Contains("/statistics?expand=all")
                                                    ? (HttpStatusCode.OK, "null") : null);

            var cube        = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            Assert.Equal(@"Unable to get the outline date formats of cube ""Aso"". The server returned no outline date formats.",       (await Assert.ThrowsAsync<Exception>(() => cube.GetOutlineDateFormatsAsync(ct))).Message);
            Assert.Equal(@"Unable to get the compression information of cube ""Aso"". The server returned no compression information.", (await Assert.ThrowsAsync<Exception>(() => cube.GetCompressionInfoAsync(cancellationToken: ct))).Message);
            Assert.Equal(@"Unable to get the statistics of cube ""Aso"". The server returned no general statistics.",                  (await Assert.ThrowsAsync<Exception>(() => cube.GetStatisticsAsync(ct))).Message);
            Assert.Equal(@"Unable to get the statistics of application ""Sample"". The server returned no statistics.",                (await Assert.ThrowsAsync<Exception>(() => application.GetStatisticsAsync(ct))).Message);
        }

        [Fact(DisplayName = "SettingsTests - AnAnswerOfNoGeneralGroup_Throws_ForTheWholeOfACubeAndOfAnApplication")]
        public async Task AnAnswerOfNoGeneralGroup_Throws_ForTheWholeOfACubeAndOfAnApplication()
        {
            using var stub = Stub(refuse: line => line.Contains("?expand=all") ? (HttpStatusCode.OK, "{}") : null);

            var cube        = await GetCubeAsync(stub, "Basic");
            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            Assert.Equal(@"Unable to get the settings of cube ""Basic"". The server returned no general settings.",        (await Assert.ThrowsAsync<Exception>(() => cube.GetSettingsAsync(ct))).Message);
            Assert.Equal(@"Unable to get the statistics of cube ""Basic"". The server returned no general statistics.",    (await Assert.ThrowsAsync<Exception>(() => cube.GetStatisticsAsync(ct))).Message);
            Assert.Equal(@"Unable to get the settings of application ""Sample"". The server returned no general settings.", (await Assert.ThrowsAsync<Exception>(() => application.GetSettingsAsync(ct))).Message);
        }

        [Fact(DisplayName = "SettingsTests - AnApplicationThatTheServerRefuses_ThrowsWithTheServersMessage")]
        public async Task AnApplicationThatTheServerRefuses_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.Contains("/settings") || line.Contains("/statistics") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Application Sample does not exist"",""errorCode"":1051030}") : null);

            var application = await GetApplicationAsync(stub);
            var ct          = TestContext.Current.CancellationToken;

            var exception = await Assert.ThrowsAsync<Exception>(() => application.GetStatisticsAsync(ct));

            Assert.StartsWith(@"Unable to get the statistics of application ""Sample"".", exception.Message);
            Assert.Contains("Application Sample does not exist", exception.Message);

            exception = await Assert.ThrowsAsync<Exception>(() => application.GetSecuritySettingsAsync(ct));

            Assert.StartsWith(@"Unable to get the security settings of application ""Sample"".", exception.Message);

            exception = await Assert.ThrowsAsync<Exception>(() => application.GetSettingsAsync(ct));

            Assert.StartsWith(@"Unable to get the settings of application ""Sample"".", exception.Message);
            Assert.Contains("Application Sample does not exist", exception.Message);

            exception = await Assert.ThrowsAsync<Exception>(() => application.GetStartupSettingsAsync(ct));

            Assert.StartsWith(@"Unable to get the startup settings of application ""Sample"".", exception.Message);
            Assert.Contains("Application Sample does not exist", exception.Message);
        }

        [Fact(DisplayName = "SettingsTests - ACubeThatTheServerRefuses_ThrowsWithTheServersMessage_ForEveryMember")]
        public async Task ACubeThatTheServerRefuses_ThrowsWithTheServersMessage_ForEveryMember()
        {
            var refuse = false;

            using var stub = Stub(refuse: line => refuse && (line.Contains("/settings") || line.Contains("/statistics")) ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Database \""Basic\"" does not exist."",""errorCode"":1051032}") : null);

            var cube = await GetCubeAsync(stub, "Basic");
            var ct   = TestContext.Current.CancellationToken;

            refuse = true;

            foreach ( var call in AllCubeCalls(cube, ct) )
            {
                var exception = await Assert.ThrowsAsync<Exception>(call.Call);

                Assert.StartsWith($@"Unable to get the {call.Noun} of cube ""Basic"".", exception.Message);
                Assert.Contains("does not exist", exception.Message);
            }
        }

        [Fact(DisplayName = "SettingsTests - EveryMember_WhenCancelled_ThrowsTheCancellation_NotAWrappedException")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellation_NotAWrappedException()
        {
            using var stub = Stub();

            var cube        = await GetCubeAsync(stub, "Basic");
            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            foreach ( var call in AllCubeCalls(cube, cancelled.Token) )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(call.Call);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetSettingsAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetStartupSettingsAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetSecuritySettingsAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetStatisticsAsync(cancelled.Token));

            // Nothing was sent for a token that was cancelled already.
            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Synchronous Members

        [Fact(DisplayName = "SettingsTests - TheSynchronousMembers_GiveWhatTheAsynchronousOnesGive_WithoutBlockingACallerOnAWindowsThread")]
        public async Task TheSynchronousMembers_GiveWhatTheAsynchronousOnesGive_WithoutBlockingACallerOnAWindowsThread()
        {
            using var stub = Stub();

            var block       = await GetCubeAsync(stub, "Basic");
            var aggregate   = await GetCubeAsync(stub, "Aso");
            var application = await GetApplicationAsync(stub);

            // A caller on a window's thread would never be given the thread back for anything awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal("Basic cube", block.GetSettings().General.Description);
                Assert.False(block.GetStartupSettings().AllowUsersToStartCube);
                AssertNumbered(block.GetCalculationSettings());
                AssertNumbered(block.GetBufferSettings());
                AssertNumbered(block.GetCacheSettings());
                AssertNumbered(block.GetTransactionSettings());
                AssertNumbered(block.GetOutlineAttributeSettings());
                Assert.Equal(2, block.GetOutlineDateFormats().Count);
                Assert.Equal(10, block.GetStatistics().General.NumberOfConnections);
                AssertNumbered(block.GetStorageStatistics(), nameof(EssCubeStorageStatistics.Dimensions));
                AssertNumbered(block.GetRuntimeStatistics());

                Assert.Equal(2, aggregate.GetCompressionSettings().Count);
                Assert.Equal(2, aggregate.GetCompressionInfo().Dimensions.Count);
                Assert.Equal("Compression information job 14 is in progress.", aggregate.GetCompressionInfo(true).Message);

                Assert.Equal("Sample application", application.GetSettings().General.Description);
                Assert.False(application.GetStartupSettings().AllowUsersToStartApplication);
                Assert.False(application.GetSecuritySettings().AllowConnects);
                Assert.Equal(7, application.GetStatistics().NumberOfConnections);
            });
        }

        [Fact(DisplayName = "SettingsTests - ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt()
        {
            using var stub = Stub(refuse: line => line.Contains("/settings/caches") || line.Contains("/statistics") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""nope"",""errorCode"":1}") : null);

            var cube        = await GetCubeAsync(stub, "Basic");
            var application = await GetApplicationAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => cube.GetCacheSettings()).GetType());
                Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(() => application.GetStatistics()).GetType());
            });
        }

        [Fact(DisplayName = "SettingsTests - TheCompressionInformationOfTheClass_IsNotFetchedUnlessAskedFor")]
        public async Task TheCompressionInformationOfTheClass_IsNotFetchedUnlessAskedFor()
        {
            using var stub = Stub();

            // The member's default is that of the interface's, whichever of them the caller holds.
            await ((EssCube)await GetCubeAsync(stub, "Aso")).GetCompressionInfoAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_root}/databases/Aso/settings/compressioninfo HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gets the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssApplication> GetApplicationAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets a cube of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        /// <param name="name">The name of the cube: Basic, which is block storage, or Aso, which is aggregate storage.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub, string name ) =>
            await (await GetApplicationAsync(stub)).GetCubeAsync(name, TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the request line of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Returns a call of each member of the cube that gets settings or statistics, with the noun its message names.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="ct">The cancellation token to give each call.</param>
        private static IEnumerable<(string Noun, Func<Task> Call)> AllCubeCalls( IEssCube cube, CancellationToken ct )
        {
            yield return ("settings",                    () => cube.GetSettingsAsync(ct));
            yield return ("startup settings",            () => cube.GetStartupSettingsAsync(ct));
            yield return ("calculation settings",        () => cube.GetCalculationSettingsAsync(ct));
            yield return ("buffer settings",             () => cube.GetBufferSettingsAsync(ct));
            yield return ("cache settings",              () => cube.GetCacheSettingsAsync(ct));
            yield return ("transaction settings",        () => cube.GetTransactionSettingsAsync(ct));
            yield return ("compression settings",        () => cube.GetCompressionSettingsAsync(ct));
            yield return ("compression information",     () => cube.GetCompressionInfoAsync(cancellationToken: ct));
            yield return ("compression information",     () => cube.GetCompressionInfoAsync(fetch: true, cancellationToken: ct));
            yield return ("outline attribute settings",  () => cube.GetOutlineAttributeSettingsAsync(ct));
            yield return ("outline date formats",        () => cube.GetOutlineDateFormatsAsync(ct));
            yield return ("statistics",                  () => cube.GetStatisticsAsync(ct));
            yield return ("storage statistics",          () => cube.GetStorageStatisticsAsync(ct));
            yield return ("runtime statistics",          () => cube.GetRuntimeStatisticsAsync(ct));
        }

        /// <summary>
        /// Asserts the values of one dimension's compression.
        /// </summary>
        private static void AssertCompression( EssCubeCompressionSettings actual, string name, bool isCompressionDimension, double stored, double fill, double length, double megabytes )
        {
            Assert.Equal(name,                   actual.DimensionName);
            Assert.Equal(isCompressionDimension, actual.IsCompressionDimension);
            Assert.Equal(stored,                 actual.StoredLevel0Members);
            Assert.Equal(fill,                   actual.AverageBundleFill);
            Assert.Equal(length,                 actual.AverageValueLength);
            Assert.Equal(megabytes,              actual.Level0Megabytes);
        }

        /// <summary>
        /// Returns the JSON member name that the server writes a property of an object under: the name of the property, begun in lower case.
        /// </summary>
        /// <param name="name">The name of the property.</param>
        private static string JsonName( string name ) => char.ToLowerInvariant(name[0]) + name.Substring(1);

        /// <summary>
        /// Returns an object of the JSON the server writes for the type, in which each property of the type has a value of its own: its number
        /// for a number, whether its number is even for a Boolean, and its number after an s for a string.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <param name="skip">The names of the properties to leave out.</param>
        private static JObject Numbered( Type type, params string[] skip )
        {
            var json = new JObject();
            var i    = 0;

            foreach ( var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => !skip.Contains(property.Name)) )
            {
                i++;

                json[JsonName(property.Name)] = property.PropertyType == typeof(bool) ? i % 2 == 0 : property.PropertyType == typeof(string) ? (JToken)$"s{i}" : i;
            }

            return json;
        }

        /// <summary>
        /// Asserts that each property of the object has the value that <see cref="Numbered"/> numbers it with, which tells a value that was
        /// read from another property's place in the answer.
        /// </summary>
        /// <param name="actual">The object.</param>
        /// <param name="skip">The names of the properties to leave out.</param>
        private static void AssertNumbered( object actual, params string[] skip )
        {
            var i = 0;

            foreach ( var property in actual.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => !skip.Contains(property.Name)) )
            {
                i++;

                var value = property.GetValue(actual);

                if ( property.PropertyType == typeof(bool) )
                    Assert.True((bool)value == (i % 2 == 0), $"{actual.GetType().Name}.{property.Name} is {value}, which is not the value numbered {i}.");
                else if ( property.PropertyType == typeof(string) )
                    Assert.True((string)value == $"s{i}", $"{actual.GetType().Name}.{property.Name} is {value}, which is not the value numbered {i}.");
                else
                    Assert.True(Convert.ToDouble(value) == i, $"{actual.GetType().Name}.{property.Name} is {value}, which is not the value numbered {i}.");
            }

            Assert.True(i > 0);
        }

        /// <summary>
        /// Returns a stub of a server that has the application Sample, with the block storage cube Basic and the aggregate storage cube Aso,
        /// and answers a get of their settings and statistics as the server does: each section is an object named for it, a cube refuses the
        /// sections of the other storage type with the server's messages, and the answer to the compression information is the dimensions or,
        /// for a call that asks for the job, a message.
        /// </summary>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        /// <param name="elapsed">The elapsed time to answer the statistics of a cube and of the application with.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null, string elapsed = null )
        {
            JObject Block( string section, JToken body ) => new JObject { [section] = body };

            var buffers       = Numbered(typeof(EssCubeBufferSettings));
            var blockSettings = new JObject
            {
                ["general"]      = new JObject { ["description"] = "Basic cube", ["queryTracking"] = true },
                ["startup"]      = new JObject { ["allowUsersToStartDatabase"] = false, ["startDatabaseWhenApplicationStarts"] = true },
                ["calculation"]  = Numbered(typeof(EssCubeCalculationSettings)),
                ["buffers"]      = buffers,
                ["caches"]       = Numbered(typeof(EssCubeCacheSettings)),
                ["transactions"] = Numbered(typeof(EssCubeTransactionSettings))
            };
            var asoSettings   = new JObject
            {
                ["general"]     = new JObject { ["description"] = "Aso cube", ["queryTracking"] = false },
                ["buffers"]     = buffers,
                ["compression"] = JArray.Parse(@"[{""dimensionName"":""Measures"",""isCompression"":true,""storedLevel0Members"":5.0,""averageBundleFill"":4.5,""averageValueLength"":2.5,""level0MB"":6.25},
                                                  {""dimensionName"":""Years"",""isCompression"":false,""storedLevel0Members"":2.0,""averageBundleFill"":1.5,""averageValueLength"":2.25,""level0MB"":16.75}]")
            };
            var attributes    = Numbered(typeof(EssOutlineAttributeSettings));
            var storage       = Numbered(typeof(EssCubeStorageStatistics), nameof(EssCubeStorageStatistics.Dimensions));
            var runtime       = Numbered(typeof(EssCubeRuntimeStatistics));
            var general       = new JObject { ["databaseStartTime"] = 1797342392000, ["databaseElapsedTime"] = elapsed ?? "0:1:28:10", ["numberOfConnections"] = 10, ["numberOfDimensions"] = 11, ["loadStatus"] = "Loaded" };

            string Refusal( string text ) => new JObject { ["errorMessage"] = text, ["errorCode"] = 1051032 }.ToString();

            return new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine =>
                {
                    if ( refuse?.Invoke(requestLine) is { } refusal )
                        return refusal;

                    var parts = requestLine.Split(' ');
                    var url   = parts[1];
                    var path  = url.Split('?')[0];
                    var query = url.Contains('?') ? url.Substring(url.IndexOf('?') + 1) : string.Empty;

                    if ( parts[0] != "GET" || Regex.Match(path, @"^/essbase/rest/v1/applications/Sample(?:/databases/(?<cube>Basic|Aso))?(?<rest>/.*)?$") is not { Success: true } match )
                        return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");

                    var cube = match.Groups["cube"].Success ? match.Groups["cube"].Value : null;
                    var rest = match.Groups["rest"].Value;
                    var isAso = cube == "Aso";

                    JObject Json( string text ) => JObject.Parse(text);

                    // The application.
                    if ( cube is null )
                    {
                        switch ( rest )
                        {
                            case "":
                                return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");
                            case "/settings":
                                return (HttpStatusCode.OK, Json(@"{""general"":{""description"":""Sample application"",""logLevelAsString"":""WARNING"",""timeoutOnDataBlockLocks"":61,""maxAttachmentFileSizeInKbs"":62,""pendingCacheSizeLimitInMbs"":63},
                                                                    ""startup"":{""allowUsersToStartApplication"":false,""startApplicationWhenServerStarts"":true},
                                                                    ""security"":{""allowCommands"":true,""allowConnects"":false,""allowUpdates"":true}}").ToString());
                            case "/settings/startup":
                                return (HttpStatusCode.OK, @"{""startup"":{""allowUsersToStartApplication"":false,""startApplicationWhenServerStarts"":true}}");
                            case "/settings/security":
                                return (HttpStatusCode.OK, @"{""security"":{""allowCommands"":true,""allowConnects"":false,""allowUpdates"":true}}");
                            case "/statistics":
                                return (HttpStatusCode.OK, new JObject { ["applicationStartTime"] = 1797347689000, ["applicationElapsedTime"] = elapsed ?? "2:3:4:5", ["numberOfConnections"] = 7, ["loadStatus"] = "Loaded" }.ToString());
                        }

                        return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
                    }

                    // The cube.
                    var settings = isAso ? asoSettings : blockSettings;

                    JObject Section( string name ) => Block(name, settings[name]);

                    switch ( rest )
                    {
                        case "":
                            return (HttpStatusCode.OK, $@"{{""name"":""{cube}"",""type"":""{(isAso ? "ASO" : "BSO")}"",""status"":""started""}}");

                        case "/settings":
                            return (HttpStatusCode.OK, query == "expand=all" ? settings.ToString() : new JObject { ["general"] = settings["general"] }.ToString());

                        case "/settings/startup":      return isAso ? (HttpStatusCode.BadRequest, Refusal("Startup settings are available only for BSO cube"))      : (HttpStatusCode.OK, Section("startup").ToString());
                        case "/settings/calculation":  return isAso ? (HttpStatusCode.BadRequest, Refusal("Calculation settings are available only for BSO cube"))  : (HttpStatusCode.OK, Section("calculation").ToString());
                        case "/settings/caches":       return isAso ? (HttpStatusCode.BadRequest, Refusal("Caches settings are available only for BSO cube"))       : (HttpStatusCode.OK, Section("caches").ToString());
                        case "/settings/transactions": return isAso ? (HttpStatusCode.BadRequest, Refusal("Transactions settings are available only for BSO cube")) : (HttpStatusCode.OK, Section("transactions").ToString());
                        case "/settings/buffers":      return (HttpStatusCode.OK, Section("buffers").ToString());

                        case "/settings/compression":
                            return isAso ? (HttpStatusCode.OK, Section("compression").ToString()) : (HttpStatusCode.BadRequest, Refusal("Compression settings are available only for ASO cube"));

                        case "/settings/compressioninfo":
                            if ( !isAso )
                                return (HttpStatusCode.BadRequest, Refusal("Compression settings are available only for ASO cube"));

                            return (HttpStatusCode.OK, query == "fetch=true"
                                ? @"{""message"":""Compression information job 14 is in progress.""}"
                                : @"{""compressionInfo"":[{""dimensionName"":""<No Compression Dimension>"",""isCompression"":false,""storedLevel0Members"":0.0,""averageBundleFill"":1.0,""averageValueLength"":8.0,""level0MB"":19.5,""aft"":0,""lck"":false},
                                                          {""dimensionName"":""Measures"",""isCompression"":true,""storedLevel0Members"":5.0,""averageBundleFill"":4.5,""averageValueLength"":2.5,""level0MB"":6.25,""aft"":0,""lck"":false}]}");

                        case "/settings/outline/attributes":
                            return (HttpStatusCode.OK, Block("attributes", isAso ? Json(@"{""prefixSuffixValue"":""Parent"",""calcSumMember"":""Sum""}") : attributes).ToString());

                        case "/settings/outline/dateformats":
                            return (HttpStatusCode.OK, @"[{""name"":""mon dd yyyy"",""value"":""Dec 15 2026""},{""name"":""yyyy-mm-dd"",""value"":""2026-12-15""}]");

                        case "/statistics":
                            return (HttpStatusCode.OK, query == "expand=all"
                                ? new JObject { ["general"] = general, ["storage"] = storage, ["runtime"] = runtime }.ToString()
                                : new JObject { ["general"] = general }.ToString());

                        case "/statistics/runtime":
                            return (HttpStatusCode.OK, Block("runtime", runtime).ToString());

                        case "/statistics/storage":
                            return (HttpStatusCode.OK, Block("storage", isAso
                                ? new JObject(storage) { ["dimensions"] = JArray.Parse(@"[{""name"":""Income Level"",""levels"":""2"",""bits"":3.0},{""name"":""Geography"",""levels"":""7"",""bits"":22.0}]") }
                                : storage).ToString());
                    }

                    return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
                }
            };
        }

        #endregion
    }
}
