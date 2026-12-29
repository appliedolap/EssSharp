using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;
using Newtonsoft.Json.Linq;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(GetServerObjectTests)), CollectionPriority(5)]
    public class GetServerObjectTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Tests for ability to get/validate server objects created by the prior collection.
    /// </summary>
    [Collection(nameof(GetServerObjectTests)), Trait("type", "get")]
    public class GetServerObjectTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public GetServerObjectTests( ITestOutputHelper output ) : base(output) { }

        [Fact(DisplayName = $@"GetServerObjectTests - 01 - Essbase_AfterAppCreation_CanGetAppConfigurations"), Priority(01)]
        public async Task Essbase_AfterAppCreation_CanGetAppConfigurations()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the configurations for the sample application.
            var configurations = await (await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken))
                .GetConfigurationsAsync(TestContext.Current.CancellationToken);

            // Assert that the collection of configurations is not empty.
            Assert.NotEmpty(configurations);
        }

        [Fact(DisplayName = $@"GetServerObjectTests - 02 - Essbase_AfterLockCreation_CanGetLocks"), Priority(02)]
        public async Task Essbase_AfterLockCreation_CanGetLocks()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the locked object from the server.
            var lockedObject = await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken)
                .GetLockedObjectAsync("CalcAll", TestContext.Current.CancellationToken);

            // Assert that the lock object name is the same as the one we passed. --Make better 
            Assert.Equal("CalcAll", lockedObject.Name);
        }

        [Fact(DisplayName = $@"GetServerObjectTests - 03 - Essbase_AfterScriptCreation_CannotGetContentOfNonExistentScript"), Priority(03)]
        public async Task Essbase_AfterScriptCreation_CannotGetContentOfNonExistentScript()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server.GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // Create an ephemeral mdx script in memory and verify that its content cannot be gotten (since it doesn't exist on the cube).
            var inMemoryScript = await cube.CreateScriptAsync<IEssMdxScript>("test99", saveToCube: false, cancellationToken: TestContext.Current.CancellationToken);

            // Assert that an Exception is thrown when we try to get the content of a script that does not exist on the server,
            // and capture the base exception, since this is not supported by the server.
            var exception = (await Assert.ThrowsAsync<Exception>(async () => await inMemoryScript.GetContentAsync(TestContext.Current.CancellationToken))).GetBaseException();

            // Assert that the base exception is a WebException with a WebExceptionRestResponse with status code 400 (bad request).
            Assert.True(exception is WebException { Response: EssSharp.Api.WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } });
        }

        [Fact(DisplayName = @"GetServerObjectTests - 04 - Essbase_AfterReportCreation_CanGetDrillthroughReport"), Priority(04)]
        public async Task Essbase_AfterReportCreation_CanGetDrillthroughReport()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // Declare a drillthrough report.
            var drillthroughReport = default(IEssDrillthroughReport);

            // Find the "drillthrough_samplebasic" report (if available).
            foreach ( var dtr in await cube.GetDrillthroughReportsAsync(false, TestContext.Current.CancellationToken) )
                if ( string.Equals(dtr.Name, "drillthrough_samplebasic", StringComparison.Ordinal) )
                    drillthroughReport = dtr;

            // Without the report, which CreateServerObjectTests defines when it can, there is nothing to test.
            Assert.SkipWhen(drillthroughReport is null, SampleBasicDrillthrough.ReportUnavailableMessage);

            // Assert that we were able to get the drillthrough report.
            Assert.NotNull(drillthroughReport);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 05 - Essbase_AfterReportCreation_CanGetDrillthroughReportDetails"), Priority(05)]
        public async Task Essbase_AfterReportCreation_CanGetDrillthroughReportDetails()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // Declare a drillthrough report.
            var drillthroughReport = default(IEssDrillthroughReport);

            // Find the "drillthrough_samplebasic" report (if available).
            foreach ( var dtr in await cube.GetDrillthroughReportsAsync(false, TestContext.Current.CancellationToken) )
                if ( string.Equals(dtr.Name, "drillthrough_samplebasic", StringComparison.Ordinal) )
                    drillthroughReport = dtr;

            // Without the report, which CreateServerObjectTests defines when it can, there is nothing to test.
            Assert.SkipWhen(drillthroughReport is null, SampleBasicDrillthrough.ReportUnavailableMessage);

            // Get the full report specification details.
            await drillthroughReport.GetDetailsAsync(TestContext.Current.CancellationToken);

            // Assert that we were able to get the drillthrough report specification details.
            Assert.NotNull(drillthroughReport.Details);
            // Assert that we have column mappings.
            Assert.NotEmpty(drillthroughReport.Details.ColumnMappings);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 06 - Essbase_AfterReportCreation_CannotGetDrillthroughReportDetailsAsUser"), Priority(06)]
        public async Task Essbase_AfterReportCreation_CannotGetDrillthroughReportDetailsAsUser()
        {
            // Get an unconnected server as a regular user.
            var server = GetEssServer(EssServerRole.User);

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // Declare a drillthrough report.
            var drillthroughReport = default(IEssDrillthroughReport);

            // Find the "drillthrough_samplebasic" report (if available).
            foreach ( var dtr in await cube.GetDrillthroughReportsAsync(false, TestContext.Current.CancellationToken) )
                if ( string.Equals(dtr.Name, "drillthrough_samplebasic", StringComparison.Ordinal) )
                    drillthroughReport = dtr;

            // Without the report, which CreateServerObjectTests defines when it can, there is nothing to test.
            Assert.SkipWhen(drillthroughReport is null, SampleBasicDrillthrough.ReportUnavailableMessage);

            // Assert that an exception is thrown when we try to get the drillthrough report specification details
            // as an unprivileged user, and capture the base exception.
            var exception = (await Assert.ThrowsAsync<Exception>(async () => await drillthroughReport.GetDetailsAsync(TestContext.Current.CancellationToken))).GetBaseException();

            // Assert that the base exception is a WebException with a WebExceptionRestResponse that refuses the user: with status
            // code 401 (unauthorized), or, as Essbase 26.1 answers, 400 (bad request) and a message that the user does not have
            // the access.
            Assert.True(exception is WebException { Response: EssSharp.Api.WebExceptionRestResponse { StatusCode: HttpStatusCode.Unauthorized } } ||
                        exception is WebException { Response: EssSharp.Api.WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } } && exception.Message.Contains("Does Not Have Correct Access", StringComparison.OrdinalIgnoreCase),
                $@"Expected Essbase to refuse the user the report's definition, but it failed with: {exception}");
        }

        [Fact(DisplayName = @"GetServerObjectTests - 07 - Essbase_AfterReportCreation_CanGetDefaultGridPreferences"), Priority(07)]
        public async Task Essbase_AfterReportCreation_CanGetDefaultGridPreferences()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            var preferences = await server.GetDefaultGridPreferencesAsync(TestContext.Current.CancellationToken);

            Assert.True(preferences != null);

            Assert.True(preferences.RowSupression.NoAccess == false);

            Assert.True(preferences.ZoomIn.Ancestor == ZoomInAncestor.TOP);

            Assert.True(preferences.CellText == true);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 08 - Essbase_AfterReportCreation_CanGetMembers"), Priority(08)]
        public async Task Essbase_AfterReportCreation_CanGetMembers()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            //var mem = await (await cube.GetMemberAsync("South").ConfigureAwait(false)).GetChildrenAsync().ConfigureAwait(false);

            var memberList = await cube.GetMembersAsync(cancellationToken: TestContext.Current.CancellationToken) ;

            Assert.NotNull(memberList);

            Assert.Equal(11, memberList.Count);

            Assert.Equal("Market", memberList[3].Name);

            Assert.True(memberList[10].DescentantsCount == 5);

            var childList = memberList[1].GetChildren();

            Assert.NotNull(childList);

            Assert.True(childList.Count == 3);

            Assert.Equal("Product", memberList[2].Name);

            Assert.True(memberList[1].DescentantsCount == 16);

            var memList = await cube.GetMembersSearchedAsync("new", searchType: EssMemberSearchType.wildSearch, cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(memList);

            Assert.Equal(3, memList.Count);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 08 - Essbase_AfterReportCreation_CanGetMembersSelected"), Priority(08)]
        public async Task Essbase_AfterReportCreation_CanGetMembersByAlias()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);
            
            //Get all members that contain "100" in name.
            var searchType = EssMemberSearchType.wildSearch;
            var queryOptions = EssMemberSearchOptions.membersOnly;

            var members = await cube.GetMembersSearchedAsync(search: "100", isCaseSensitive: false, searchType: searchType, searchOptions: queryOptions, fields: null, limit:500, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(5, members.Count);
            Assert.Equal("100-30", members[2].Name);
            Assert.All([members], members =>
            {
                members.ForEach(mem => mem.Name.Contains("100"));
            });

            searchType = EssMemberSearchType.dtsMembers;
            queryOptions = EssMemberSearchOptions.membersAndAliases;

            var dtsFromMembersSelected = await cube.GetMembersSearchedAsync(searchType: searchType, searchOptions: queryOptions, cancellationToken: TestContext.Current.CancellationToken);
            var dtsFromDTSMethod = await cube.GetDynamicTimeSeriesMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(2, dtsFromMembersSelected.Count);
            Assert.Equal(dtsFromDTSMethod[0].Name, dtsFromMembersSelected[0].Name);

            searchType = EssMemberSearchType.search;
            queryOptions = EssMemberSearchOptions.membersAndAliases;

            var memberByAlias = await cube.GetMembersSearchedAsync(search: "Cola", searchType: searchType, searchOptions: queryOptions, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Single(memberByAlias);
            Assert.Equal("Cola", memberByAlias[0].ActiveAliasName);

            searchType = EssMemberSearchType.wildSearch;

            var memberByAliasCaseSensitive = await cube.GetMembersSearchedAsync(search: "cola", isCaseSensitive: true, searchType: searchType, searchOptions: queryOptions, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Empty(memberByAliasCaseSensitive);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 09 - Essbase_AfterReportCreation_CanGetMember"), Priority(09)]
        public async Task Essbase_AfterReportCreation_CanGetMember()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync("Year", cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(member);

            Assert.Equal("Year", member.Name);

            Assert.Equal(EssDimensionType.TIME, member.DimensionType);

            Assert.NotNull(member.Aliases);

            Assert.Equal(6, member.Aliases.Count);

            member = await cube.GetMemberAsync("Shared Diet Cola", cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(member);

            Assert.Equal("100-20", member.Name);

            Assert.True(member.IsSharedMember);

            Assert.NotNull(member.Aliases);

            Assert.NotEmpty(member.Aliases);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 10 - Essbase_AfterReportCreation_CanGetAncestor"), Priority(10)]
        public async Task Essbase_AfterReportCreation_CanGetAncestor()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync("Year", cancellationToken: TestContext.Current.CancellationToken);

            var children = await member.GetChildrenAsync(cancellationToken: TestContext.Current.CancellationToken);

            var ancestor = await children[0].GetAncestorsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(ancestor);

            Assert.True(ancestor.Count == 1);

            Assert.Equal("Year", ancestor[0].Name);

            Assert.Equal(EssDimensionType.TIME, member.DimensionType);

            Assert.True(ancestor[0].Aliases.Count == 6);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 11 - Essbase_AfterReportCreation_CanGetDescendants"), Priority(11)]
        public async Task Essbase_AfterReportCreation_CanGetDescendants()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync("Market", cancellationToken: TestContext.Current.CancellationToken);

            var descendants = await member.GetDescendantsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(descendants);

            Assert.True(descendants.Count == 24);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 12 - Essbase_AfterReportCreation_CanGetSiblings"), Priority(12)]
        public async Task Essbase_AfterReportCreation_CanGetSiblings()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync("Qtr1", cancellationToken: TestContext.Current.CancellationToken);

            var siblings = await member.GetSiblingsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(siblings);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 13 - Essbase_AfterReportCreation_CanGetMemberWithFields"), Priority(13)]
        public async Task Essbase_AfterReportCreation_CanGetMemberWithFields()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync(uniqueName: "Shared Diet Cola", fields: EssMemberFields.activeAliasName | EssMemberFields.aliases, TestContext.Current.CancellationToken);

            Assert.True(member.IsSharedMember);

            Assert.NotNull(member.Aliases);

            Assert.Equal("Shared Diet Cola", member.ActiveAliasName);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 14 - Essbase_AfterReportCreation_CanGetMember_returnLevelNumber"), Priority(14)]
        public async Task Essbase_AfterReportCreation_CanGetMember_returnLevelNumber()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync(uniqueName: "Colas", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(1, member.LevelNumber);

            Assert.NotNull(member.Aliases);

            Assert.Equal("Colas", member.ActiveAliasName);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 15 - Essbase_AfterReportCreation_CanGetMember_returnGenerationNumber"), Priority(15)]
        public async Task Essbase_AfterReportCreation_CanGetMember_returnGenerationNumber()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync(uniqueName: "Year", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(1, member.GenerationNumber);

            Assert.NotNull(member.Aliases);

            Assert.Null(member.ActiveAliasName);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 16 - Essbase_AfterReportCreation_CanGetMemberByGen"), Priority(16)]
        public async Task Essbase_AfterReportCreation_CanGetMemberByGen()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var genMembers = await cube.GetMembersByGenerationAsync("Market", 3, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(20, genMembers.Count);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 16 - Essbase_AfterReportCreation_CanGetMemberByLevel"), Priority(16)]
        public async Task Essbase_AfterReportCreation_CanGetMemberByLevel()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var genMembers = await cube.GetMembersByLevelAsync("Market", 0, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(20, genMembers.Count);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 17 - Essbase_AfterReportCreation_CanGetDimensionMembers"), Priority(17)]
        public async Task Essbase_AfterReportCreation_CanGetDimensionMembers()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var dimMembers = await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(11, dimMembers.Count);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 18 - Essbase_AfterReportCreation_CanGetDimensionFromMember"), Priority(18)]
        public async Task Essbase_AfterReportCreation_CanGetDimensionFromMember()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync("Market", cancellationToken: TestContext.Current.CancellationToken);

            var dim = await member.GetDimensionAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("Market", dim.Name);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 19 - Essbase_AfterReportCreation_CanGetSameGenerationMembers"), Priority(19)]
        public async Task Essbase_AfterReportCreation_CanGetSameGenerationMembers()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member = await cube.GetMemberAsync("New York", cancellationToken: TestContext.Current.CancellationToken);

            var sameGenFromMember = await member.GetSameGenerationMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            var sameGenFromCube = await cube.GetMembersByLevelAsync("Market", 0, cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(20, sameGenFromMember.Count);
            Assert.Equal(20, sameGenFromCube.Count);

            Assert.All(new[] { sameGenFromMember, sameGenFromCube }, members =>
            {
                Assert.Equal("New York", members[0]?.Name);
                Assert.Equal("Massachusetts", members[1]?.Name);
                Assert.Equal("Florida", members[2]?.Name);
                Assert.Equal("Connecticut", members[3]?.Name);
            });
        }

        [Fact(DisplayName = @"GetServerObjectTests - 20 - Essbase_AfterReportCreation_CanGetDynamicTimeSeriesMembersAsync"), Priority(20)]
        public async Task Essbase_AfterReportCreation_CanGetDynamicTimeSeriesMembersAsync()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var dtsMembers = await cube.GetDynamicTimeSeriesMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(2, dtsMembers.Count);

            Assert.Equal("H-T-D", dtsMembers[0]?.Name);

            Assert.Equal("Q-T-D", dtsMembers[1]?.Name);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 21 - Essbase_AfterReportCreation_CanGetDimensionsAsync"), Priority(21)]
        public async Task Essbase_AfterReportCreation_CanGetDimensionsAsync()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var dimensions = await cube.GetDimensionsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(10, dimensions.Count);

            Assert.Equal("Year", dimensions[0]?.Name);
            Assert.Equal(EssDimensionType.TIME, dimensions[0].DimensionTag);

            Assert.Equal("Measures", dimensions[1]?.Name);
            Assert.Equal(EssDimensionType.ACCOUNTS, dimensions[1].DimensionTag);

            Assert.Equal("Product", dimensions[2]?.Name);
            Assert.Equal(EssDimensionType.REGULAR, dimensions[2].DimensionTag);

            Assert.Equal("Caffeinated", dimensions[5]?.Name);
            Assert.Equal(EssDimensionType.ATTRIBUTE, dimensions[5].DimensionTag);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 22 - Essbase_AfterReportCreation_CanGetDimensionGenerationsAsync"), Priority(22)]
        public async Task Essbase_AfterReportCreation_CanGetDimensionGenerationsAsync()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var dimension = (await cube.GetDimensionsAsync(TestContext.Current.CancellationToken))[0];

            var generations = await dimension.GetGenerationsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(3, generations.Count);

            Assert.Equal("History", generations[0].Name);
            Assert.Equal(1, generations[0].Number);

            Assert.Equal("Quarter", generations[1].Name);
            Assert.Equal(2, generations[1].Number);

            Assert.Equal("Months", generations[2].Name);
            Assert.Equal(3, generations[2].Number);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 22 - Essbase_AfterReportCreation_CanGetDimensionLevelsAsync"), Priority(22)]
        public async Task Essbase_AfterReportCreation_CanGetDimensionLevelsAsync()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var dimension = (await cube.GetDimensionsAsync(TestContext.Current.CancellationToken))[0];

            var levels = await dimension.GetLevelsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(3, levels.Count);

            Assert.Equal("Lev0", levels[0].Name);
            Assert.Equal(0, levels[0].Number);

            Assert.Equal("Lev1", levels[1].Name);
            Assert.Equal(1, levels[1].Number);

            Assert.Equal("Lev2", levels[2].Name);
            Assert.Equal(2, levels[2].Number);
        }

        [Fact(DisplayName = @"GetServerObjectTests - 23 - Essbase_AfterReportCreation_CanGetBottemLevelDescendants"), Priority(23)]
        public async Task Essbase_AfterReportCreation_CanGetBottemLevelDescendants()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var bottomLevelMembers = await (await cube.GetMemberAsync("Year", cancellationToken: TestContext.Current.CancellationToken)).GetBottomLevelDescendantsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(12, bottomLevelMembers.Count);

            Assert.Equal("Jan", bottomLevelMembers[0].Name);
            Assert.Equal("Apr", bottomLevelMembers[3].Name);
            Assert.Equal("Jul", bottomLevelMembers[6].Name);
            Assert.Equal("Oct", bottomLevelMembers[9].Name);

            Assert.All(bottomLevelMembers, member =>
            {
                Assert.Equal(0, member.LevelNumber);
                Assert.Equal("Year", member.DimensionName);
            });
        }

        [Fact(DisplayName = @"GetServerObjectTests - 24 - Essbase_AfterConnection_SupportsAgreesWithTheReportedFlags"), Priority(24)]
        public async Task Essbase_AfterConnection_SupportsAgreesWithTheReportedFlags()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Read the instance details the server reports, untyped, through the generated API.
            var connection    = GetEssConnection();
            var configuration = new EssSharp.Client.Configuration()
            {
                BasePath    = $"{connection.Server?.TrimEnd('/')}/rest/v1",
                Username    = connection.Username,
                Password    = connection.Password,
                AccessToken = connection.AccessToken is { Length: > 0 } accessToken ? accessToken : null
            };

            var client   = new EssSharp.Client.ApiClient(configuration.BasePath);
            var response = await new EssSharp.Api.AboutEssbaseApi(client, client, configuration).AboutGetInstanceDetailsWithHttpInfoAsync(cancellationToken: TestContext.Current.CancellationToken);
            var instance = JObject.Parse(response.RawContent);

            // Returns whether the server reports the flag as true, under any of its names.
            bool Flag( params string[] names ) => names.Any(name => instance[name] is JValue { Type: JTokenType.Boolean, Value: true });

            var ai = Flag("aiEnabled");

            // Assert that each feature is reported as supported exactly when the server reports its flags as true.
            Assert.Equal(ai,                                                      await server.SupportsAsync(EssFeature.AI, TestContext.Current.CancellationToken));
            Assert.Equal(ai && Flag("aiMdxEnabled"),                              await server.SupportsAsync(EssFeature.AIMdxGeneration, TestContext.Current.CancellationToken));
            Assert.Equal(ai && Flag("aiAskEssbaseEnabled"),                       await server.SupportsAsync(EssFeature.AIAskEssbase, TestContext.Current.CancellationToken));
            Assert.Equal(ai && Flag("aiCalcEnabled"),                             await server.SupportsAsync(EssFeature.AICalcGeneration, TestContext.Current.CancellationToken));
            Assert.Equal(ai && Flag("aiSemanticSearchEnabled"),                   await server.SupportsAsync(EssFeature.AISemanticSearch, TestContext.Current.CancellationToken));
            Assert.Equal(Flag("serviceRoleProvisioningSupported", "provisioningSupported"), await server.SupportsAsync(EssFeature.ServiceRoleProvisioning, TestContext.Current.CancellationToken));
            Assert.Equal(Flag("appRoleProvisioningSupported", "provisioningSupported"),     await server.SupportsAsync(EssFeature.ApplicationRoleProvisioning, TestContext.Current.CancellationToken));
            Assert.Equal(Flag("resetPasswordSupported"),                          await server.SupportsAsync(EssFeature.PasswordReset, TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = @"GetServerObjectTests - 25 - Essbase_AfterScriptCreation_CanGetRuntimeSubstitutionVariables"), Priority(25)]
        public async Task Essbase_AfterScriptCreation_CanGetRuntimeSubstitutionVariables()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // Get the runtime substitution variables of CalcProduct, which the create tests add to Sample.Basic.
            var variables = await cube
                .GetScriptAsync<IEssCalcScript>("CalcProduct", cancellationToken: TestContext.Current.CancellationToken)
                .GetRuntimeSubstitutionVariablesAsync(TestContext.Current.CancellationToken);

            // Assert that the script declares its two variables, as their prompt hints describe them.
            Assert.Equal(2, variables.Count);

            var product = Assert.Single(variables, variable => variable.Name == "CalcProduct");
            var markets = Assert.Single(variables, variable => variable.Name == "CalcMarkets");

            Assert.Equal(("Product to calculate", EssRuntimeSubstitutionVariableType.Member, "Product", true, false, @"""100-10"""),
                         (product.Description, product.Type, product.Dimension, product.SingleChoice, product.AllowMissing, product.DefaultValue));
            Assert.Equal(("Markets to calculate", EssRuntimeSubstitutionVariableType.Member, "Market", false, false, @"""New York"""),
                         (markets.Description, markets.Type, markets.Dimension, markets.SingleChoice, markets.AllowMissing, markets.DefaultValue));
            Assert.Equal("CalcProduct", product.Script.Name);

            // Assert that a calc script that declares none returns none.
            Assert.Empty(await cube
                .GetScriptAsync<IEssCalcScript>("CalcAll", cancellationToken: TestContext.Current.CancellationToken)
                .GetRuntimeSubstitutionVariablesAsync(TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// A dimension's top member belongs to its own dimension, so its <see cref="IEssMember.DimensionName"/> is its own name,
        /// though Essbase marks it with <c>dimension</c> and gives it no <c>dimensionName</c>. Before the fix it was null, so a
        /// client looking a member's dimension up by name failed for every top member.
        /// </summary>
        [Fact(DisplayName = @"GetServerObjectTests - 26 - Essbase_AfterReportCreation_DimensionTopMembersNameTheirDimension"), Priority(26)]
        public async Task Essbase_AfterReportCreation_DimensionTopMembersNameTheirDimension()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the Sample.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            // Assert that a top member fetched with every field names its own dimension.
            var product = await cube.GetMemberAsync("Product", cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(product.Dimension);
            Assert.Equal("Product", product.DimensionName);

            // Assert that a top member fetched with only its dimension name asked for still names its own dimension.
            var productDimensionNameOnly = await cube.GetMemberAsync("Product", EssMemberFields.dimensionName, TestContext.Current.CancellationToken);

            Assert.Equal("Product", productDimensionNameOnly.DimensionName);

            // Assert that every dimension's top member names its own dimension.
            var dimensionMembers = await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.All(dimensionMembers, member => Assert.Equal(member.Name, member.DimensionName));

            // Assert that a member below the top still names the dimension Essbase gives it, with every field and with only
            // its dimension name asked for.
            var colaWithEveryField = await cube.GetMemberAsync("100-10", cancellationToken: TestContext.Current.CancellationToken);
            var colaDimensionNameOnly = await cube.GetMemberAsync("100-10", EssMemberFields.dimensionName, TestContext.Current.CancellationToken);

            Assert.False(colaWithEveryField.Dimension);
            Assert.Equal("Product", colaWithEveryField.DimensionName);
            Assert.Equal("Product", colaDimensionNameOnly.DimensionName);
        }

        /// <summary>
        /// Essbase returns 50 members unless told otherwise, so a member or dimension with more children than that has to
        /// ask for them all (#96). ASOSamp's Store Manager dimension has many more.
        /// </summary>
        [Fact(DisplayName = @"GetServerObjectTests - 27 - Essbase_AfterCubeCreation_ChildrenPastTheFiftiethAreReturned"), Priority(27)]
        public async Task Essbase_AfterCubeCreation_ChildrenPastTheFiftiethAreReturned()
        {
            // Get an unconnected server.
            var server = GetEssServer();

            // Get the ASOSamp.Basic cube from the server.
            var cube = await server
                .GetApplicationAsync("ASOSamp", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            var member    = await cube.GetMemberAsync("Store Manager", cancellationToken: TestContext.Current.CancellationToken);
            var dimension = (await cube.GetDimensionsAsync(TestContext.Current.CancellationToken)).Single(dimension => dimension.Name == "Store Manager");

            Assert.True(member.NumberOfChildren > 50);
            Assert.Equal(member.NumberOfChildren, (await member.GetChildrenAsync(cancellationToken: TestContext.Current.CancellationToken)).Count);
            Assert.Equal(member.NumberOfChildren, (await dimension.GetChildrenAsync(TestContext.Current.CancellationToken)).Count);
        }
    }
}
