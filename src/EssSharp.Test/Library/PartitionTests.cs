using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the partitions of a cube (<see cref="IEssCube.GetPartitions"/>, <see cref="IEssCube.CreatePartition"/> and
    /// <see cref="IEssPartition"/>) against a loopback stub that answers as the server was seen to, and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class PartitionTests
    {
        private const string _cubePath   = "/essbase/rest/v1/applications/Sample/databases/Basic";
        private const string _serverName = "http://source:9000/essbase/agent";

        private const string _transparent = @"{""type"":""TRANSPARENT"",""locked"":false,
            ""sourceInfo"":{""serverName"":""http://source:9000/essbase/agent"",""applicationName"":""Source"",""databaseName"":""Basic"",""userName"":""admin"",""description"":""East of the source""},
            ""targetInfo"":{""serverName"":""http://target:9000/essbase/agent"",""userName"":""partitioner""},
            ""areas"":[{""sourceArea"":""\""East\"""",""targetArea"":""\""East\"""",""sourceCellCount"":0,""targetCellCount"":0,""slices"":[{""sourceMember"":""Sales"",""targetMember"":""Sales""}]}],
            ""mappings"":[{""sourceMember"":""Actual"",""targetMember"":""Budget""}]}";

        private const string _replicated = @"{""type"":""REPLICATED"",""locked"":true,
            ""sourceInfo"":{""serverName"":""http://source:9000/essbase/agent"",""applicationName"":""Source"",""databaseName"":""Basic"",""userName"":""admin""},
            ""areas"":[{""sourceArea"":""\""West\"""",""targetArea"":""\""West\""""}],""mappings"":[]}";

        private const string _federated = @"{""type"":""FEDERATED"",""sourceInfo"":{""datasourceName"":""sales"",""measuresDimensionName"":""Measures"",""applicationLevelDatasource"":true},
            ""areas"":[{""sourceArea"":""\""Jan\"""",""targetArea"":""\""Jan\""""}]}";

        #region Cube Members

        [Theory(DisplayName = "PartitionTests - GetPartitionsAsync_AsksForTheKindGiven_AndReadsThePartitions")]
        [InlineData(null,                         null)]
        [InlineData(EssPartitionType.Transparent, "TRANSPARENT")]
        [InlineData(EssPartitionType.Replicated,  "REPLICATED")]
        [InlineData(EssPartitionType.Federated,   "FEDERATED")]
        public async Task GetPartitionsAsync_AsksForTheKindGiven_AndReadsThePartitions( EssPartitionType? kind, string sent )
        {
            using var stub = Stub();

            var cube       = await GetCubeAsync(stub);
            var partitions = await cube.GetPartitionsAsync(kind, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"GET {_cubePath}/partitions", request);
            Assert.Equal(sent is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["type"] = sent }, Query(request));

            var transparent = partitions[0];

            Assert.Equal("Source.Basic",               transparent.Name);
            Assert.Equal(EssType.Partition,            transparent.Type);
            Assert.Equal(EssPartitionType.Transparent, transparent.PartitionType);
            Assert.Same(cube,                          transparent.Cube);
            Assert.False(transparent.IsLocked);
            Assert.Equal(_serverName,                  transparent.SourceServerName);
            Assert.Equal("http://target:9000/essbase/agent", transparent.TargetServerName);
            Assert.Equal("Source",                     transparent.SourceApplicationName);
            Assert.Equal("Basic",                      transparent.SourceCubeName);
            Assert.Equal("admin",                      transparent.SourceUserName);
            Assert.Equal("partitioner",                transparent.TargetUserName);
            Assert.Equal("East of the source",         transparent.Description);

            var area = Assert.Single(transparent.Areas);

            Assert.Equal((@"""East""", @"""East"""), (area.SourceArea, area.TargetArea));
            Assert.Equal(("Sales", "Sales"),         (area.Mappings.Single().SourceMember, area.Mappings.Single().TargetMember));

            // The server does not count the cells of a partition that it lists, so the zeros that it gives are not counts.
            Assert.Null(area.SourceCellCount);
            Assert.Null(area.TargetCellCount);

            Assert.Equal(("Actual", "Budget"), (transparent.Mappings.Single().SourceMember, transparent.Mappings.Single().TargetMember));

            Assert.True(partitions[1].IsLocked);
            Assert.Equal(EssPartitionType.Replicated, partitions[1].PartitionType);

            var federated = partitions[2];

            Assert.Equal("sales",    federated.Name);
            Assert.Equal("sales",    federated.DatasourceName);
            Assert.Equal("Measures", federated.MeasuresDimensionName);
            Assert.True(federated.IsDatasourceApplicationLevel);
        }

        [Fact(DisplayName = "PartitionTests - CreatePartitionAsync_PostsTheDefinition_AndReadsThePartitionFromTheList")]
        public async Task CreatePartitionAsync_PostsTheDefinition_AndReadsThePartitionFromTheList()
        {
            using var stub = Stub(refuse: Making(OnAnotherServer(_replicated)));

            var cube      = await GetCubeAsync(stub);
            var options   = new EssPartitionOptions(EssPartitionType.Replicated, "source", "BASIC")
            {
                SourceServerName = "there:1423",
                SourceUserName   = "admin",
                SourcePassword   = "one",
                TargetServerName = "here:1423",
                TargetUserName   = "partitioner",
                TargetPassword   = "two",
                Description    = "West",
                Areas          = { new EssPartitionArea(@"""West""") { Mappings = { new EssPartitionMapping("Sales", "Sales") } } },
                Mappings       = { new EssPartitionMapping("Actual", "Budget") },
            };

            var partition = await cube.CreatePartitionAsync(options, TestContext.Current.CancellationToken);

            var post = stub.Requests.Single(request => request.StartsWith("POST "));
            var body = JObject.Parse(Body(post));

            Assert.StartsWith($"POST {_cubePath}/partitions HTTP", post);
            Assert.Equal("REPLICATED",    (string)body["type"]);
            Assert.True((bool)body["isNew"]);
            Assert.Equal("source",        (string)body["sourceInfo"]["applicationName"]);
            Assert.Equal("BASIC",         (string)body["sourceInfo"]["databaseName"]);
            Assert.Equal("there:1423",    (string)body["sourceInfo"]["serverName"]);
            Assert.Equal("here:1423",     (string)body["targetInfo"]["serverName"]);
            Assert.Equal("admin",         (string)body["sourceInfo"]["userName"]);
            Assert.Equal("one",           (string)body["sourceInfo"]["password"]);
            Assert.Equal("West",          (string)body["sourceInfo"]["description"]);
            Assert.Equal("partitioner",   (string)body["targetInfo"]["userName"]);
            Assert.Equal("two",           (string)body["targetInfo"]["password"]);

            // An area with no target area is the same cells at both.
            Assert.Equal(@"""West""",     (string)body["areas"][0]["sourceArea"]);
            Assert.Equal(@"""West""",     (string)body["areas"][0]["targetArea"]);
            Assert.Equal("Sales",         (string)body["areas"][0]["slices"][0]["sourceMember"]);
            Assert.Equal("Budget",        (string)body["mappings"][0]["targetMember"]);

            // The list of the kind is read for the partition that was made, whatever the case of the names that were given.
            Assert.Equal(new Dictionary<string, string> { ["type"] = "REPLICATED" }, Query(stub.Requests.Last()));
            Assert.Equal(EssPartitionType.Replicated, partition.PartitionType);
            Assert.Equal("Source.Basic",              partition.Name);
        }

        [Fact(DisplayName = "PartitionTests - CreatePartitionAsync_WithAConnectionOrADatasource_SendsItAndNoCredentials")]
        public async Task CreatePartitionAsync_WithAConnectionOrADatasource_SendsItAndNoCredentials()
        {
            using var stub = Stub(refuse: Listing(Array.Empty<string>(), new[] { _transparent }, new[] { _transparent, _federated }));

            var cube = await GetCubeAsync(stub);

            await cube.CreatePartitionAsync(new EssPartitionOptions(EssPartitionType.Transparent, "Source", "Basic")
            {
                SourceConnectionName               = "there",
                IsSourceConnectionApplicationLevel = true,
                Areas                              = { new EssPartitionArea(@"""East""", @"""West""") },
            }, TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Last(request => request.StartsWith("POST "))));

            Assert.Equal("there",     (string)body["sourceInfo"]["connectionName"]);
            Assert.True((bool)body["sourceInfo"]["applicationLevelConnection"]);
            Assert.Null(body["sourceInfo"]["userName"]);
            Assert.Null(body["sourceInfo"]["password"]);
            Assert.Null(body["targetInfo"]);
            Assert.Equal(@"""West""", (string)body["areas"][0]["targetArea"]);

            var federated = await cube.CreatePartitionAsync(new EssPartitionOptions()
            {
                PartitionType                = EssPartitionType.Federated,
                DatasourceName               = "sales",
                IsDatasourceApplicationLevel = true,
                MeasuresDimensionName        = "Measures",
                Areas                        = { new EssPartitionArea(@"""Jan""") },
                ColumnNames                  = { ["Ounces"] = "OUNCES" },
            }, TestContext.Current.CancellationToken);

            body = JObject.Parse(Body(stub.Requests.Last(request => request.StartsWith("POST "))));

            Assert.Equal("FEDERATED", (string)body["type"]);
            Assert.Equal("sales",     (string)body["sourceInfo"]["datasourceName"]);
            Assert.Equal("Measures",  (string)body["sourceInfo"]["measuresDimensionName"]);
            Assert.True((bool)body["sourceInfo"]["applicationLevelDatasource"]);
            Assert.Equal("Ounces",    (string)body["sourceInfo"]["essbaseToColumnMap"]["arr"][0]["essbaseName"]);
            Assert.Equal("OUNCES",    (string)body["sourceInfo"]["essbaseToColumnMap"]["arr"][0]["columnName"]);
            Assert.Equal("sales",     federated.Name);
        }

        [Fact(DisplayName = "PartitionTests - TheMembersThatTakeADefinition_RefuseOneThatIsIncomplete_AndAskNothing")]
        public async Task TheMembersThatTakeADefinition_RefuseOneThatIsIncomplete_AndAskNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            var incomplete = new[]
            {
                new EssPartitionOptions() { SourceApplicationName = "Source", SourceCubeName = "Basic" },
                new EssPartitionOptions((EssPartitionType)99, "Source", "Basic"),
                new EssPartitionOptions(EssPartitionType.Transparent, "Source", " "),
                new EssPartitionOptions(EssPartitionType.Replicated, null, "Basic"),
                new EssPartitionOptions() { PartitionType = EssPartitionType.Federated, DatasourceName = "sales" },
                new EssPartitionOptions(EssPartitionType.Transparent, "Source", "Basic") { SourceUserName = "admin" },
                new EssPartitionOptions(EssPartitionType.Transparent, "Source", "Basic") { TargetPassword = "secret" },
                new EssPartitionOptions(EssPartitionType.Transparent, "Source", "Basic") { Areas = { null } },
                new EssPartitionOptions(EssPartitionType.Transparent, "Source", "Basic") { Mappings = { null } },
            };

            foreach ( var options in incomplete )
            {
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreatePartitionAsync(options, TestContext.Current.CancellationToken));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.ValidatePartitionAsync(options, TestContext.Current.CancellationToken));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.GetPartitionCellCountsAsync(options, TestContext.Current.CancellationToken));
            }

            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.CreatePartitionAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.ValidatePartitionAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.GetPartitionCellCountsAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.GetPartitionsAsync(EssPartitionType.Unknown, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "PartitionTests - CreatePartitionAsync_Refused_ThrowsWithEveryMessageTheServerGives")]
        [InlineData(@"{""errorMessage"":""Partition exists"",""errorCode"":1241122}", new[] { "Partition exists." })]
        [InlineData(@"[{""errorMessage"":""Source user name cannot be empty""},{""errorMessage"":""Source password cannot be empty""}]",
                    new[] { "Source user name cannot be empty. Source password cannot be empty." })]
        public async Task CreatePartitionAsync_Refused_ThrowsWithEveryMessageTheServerGives( string answer, string[] messages )
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, answer) : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.CreatePartitionAsync(Options(), TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to create a partition from ""Source.Basic"" on cube ""Basic"".", exception.Message);
            Assert.All(messages, message => Assert.Contains(message, exception.Message));
        }

        [Theory(DisplayName = "PartitionTests - CreatePartitionAsync_ReturnsThePartitionThatIsNew_WhereverItIsListed")]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CreatePartitionAsync_ReturnsThePartitionThatIsNew_WhereverItIsListed( bool first )
        {
            // The cube already has a partition of the kind from a cube of the same names on another server.
            var made = OnAnotherServer(_transparent);

            using var stub = Stub(refuse: Listing(new[] { _transparent }, first ? new[] { made, _transparent } : new[] { _transparent, made }));

            var cube      = await GetCubeAsync(stub);
            var partition = await cube.CreatePartitionAsync(Options(), TestContext.Current.CancellationToken);

            Assert.Equal("http://other:9000/essbase/agent", partition.SourceServerName);
        }

        [Theory(DisplayName = "PartitionTests - CreatePartitionAsync_WhenTheNewPartitionCannotBeTold_SaysThatItWasMade_AndGuessesNone")]
        [InlineData(0, "does not list a partition that it did not list before")]
        [InlineData(2, "more than one new partition")]
        public async Task CreatePartitionAsync_WhenTheNewPartitionCannotBeTold_SaysThatItWasMade_AndGuessesNone( int added, string reason )
        {
            var after = new[] { _transparent, OnAnotherServer(_transparent), _transparent.Replace("//source:9000", "//third:9000") };

            using var stub = Stub(refuse: Listing(new[] { _transparent }, after.Take(1 + added).ToArray()));

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.CreatePartitionAsync(Options(), TestContext.Current.CancellationToken));

            Assert.Contains("was made, but it could not be read", exception.Message);
            Assert.Contains(reason, exception.Message);
        }

        [Fact(DisplayName = "PartitionTests - ValidatePartitionAsync_ReturnsNothingForAValidDefinition_AndWhatIsWrongForOneThatIsNot")]
        public async Task ValidatePartitionAsync_ReturnsNothingForAValidDefinition_AndWhatIsWrongForOneThatIsNot()
        {
            var wrong = false;

            using var stub = Stub(refuse: line => wrong && line.Contains("/partitions/validate")
                ? ((HttpStatusCode)422, @"[{""atSource"":true,""errorType"":6,""lineNumber"":1,""overlapNumber"":0,""errorMessage"":""Area[1] cell count mismatch""}]")
                : null);

            var cube = await GetCubeAsync(stub);

            Assert.Empty(await cube.ValidatePartitionAsync(Options(), TestContext.Current.CancellationToken));

            var request = stub.Requests.Last();

            Assert.StartsWith($"POST {_cubePath}/partitions/validate HTTP", request);
            Assert.True((bool)JObject.Parse(Body(request))["isNew"]);

            wrong = true;

            var message = Assert.Single(await cube.ValidatePartitionAsync(Options(), TestContext.Current.CancellationToken));

            Assert.Equal("Area[1] cell count mismatch", message.Message);
            Assert.True(message.IsAtSource);
            Assert.Equal((6, 1, 0), (message.ErrorType, message.LineNumber, message.OverlapNumber));
        }

        [Fact(DisplayName = "PartitionTests - GetPartitionCellCountsAsync_PostsTheDefinition_AndReadsTheCounts")]
        public async Task GetPartitionCellCountsAsync_PostsTheDefinition_AndReadsTheCounts()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);
            var area = Assert.Single(await cube.GetPartitionCellCountsAsync(Options(), TestContext.Current.CancellationToken));

            Assert.StartsWith($"POST {_cubePath}/partitions/cellcount HTTP", stub.Requests.Last());
            Assert.Equal(@"""East""", (string)JObject.Parse(Body(stub.Requests.Last()))["areas"][0]["sourceArea"]);

            Assert.Equal(108528L, area.SourceCellCount);
            Assert.Equal(0L,      area.TargetCellCount);
        }

        [Fact(DisplayName = "PartitionTests - GetSupportedFederatedPartitionTypesAsync_ReadsTheTypes")]
        public async Task GetSupportedFederatedPartitionTypesAsync_ReadsTheTypes()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            Assert.Equal(new[] { "ANALYTIC_VIEW" }, await cube.GetSupportedFederatedPartitionTypesAsync(TestContext.Current.CancellationToken));
            Assert.StartsWith($"GET {_cubePath}/partitions/supportedfederatedtypes HTTP", stub.Requests.Last());
            Assert.Contains("Accept: application/json", stub.Requests.Last());
        }

        [Fact(DisplayName = "PartitionTests - TheCubeMembers_Refused_ThrowWithTheServersMessage")]
        public async Task TheCubeMembers_Refused_ThrowWithTheServersMessage()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No such cube""}") : null);

            var cube = await GetCubeAsync(stub);

            refusing = true;

            foreach ( var ask in new Func<Task>[]
            {
                () => cube.GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken),
                () => cube.ValidatePartitionAsync(Options(), TestContext.Current.CancellationToken),
                () => cube.GetPartitionCellCountsAsync(Options(), TestContext.Current.CancellationToken),
                () => cube.GetSupportedFederatedPartitionTypesAsync(TestContext.Current.CancellationToken),
            } )
            {
                var exception = await Assert.ThrowsAsync<Exception>(ask);

                Assert.StartsWith("Unable to ", exception.Message);
                Assert.Contains("No such cube", exception.Message);
            }
        }

        #endregion

        #region Partition Members

        [Theory(DisplayName = "PartitionTests - DeleteLockAndUnlock_NameThePartitionByItsSource")]
        [InlineData("Delete", "DELETE", "/partitions")]
        [InlineData("Lock",   "POST",   "/partitions/lock")]
        [InlineData("Unlock", "POST",   "/partitions/unlock")]
        public async Task DeleteLockAndUnlock_NameThePartitionByItsSource( string member, string method, string path )
        {
            using var stub = Stub();

            var partitions = await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken);

            await RunAsync(partitions[0], member, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"{method} {_cubePath}{path}?", request);
            Assert.Equal(new Dictionary<string, string> { ["type"] = "TRANSPARENT", ["serverName"] = _serverName, ["applicationName"] = "Source", ["databaseName"] = "Basic" }, Query(request));
            Assert.Equal(member == "Lock", partitions[0].IsLocked);

            // A federated partition is named by its datasource.
            await RunAsync(partitions[2], member, TestContext.Current.CancellationToken);

            Assert.Equal(
                new Dictionary<string, string> { ["type"] = "FEDERATED", ["datasourceName"] = "sales", ["measuresDimensionName"] = "Measures", ["applicationLevelDatasource"] = "true" },
                Query(stub.Requests.Last()));
        }

        [Theory(DisplayName = "PartitionTests - ReplicateDataAsync_SendsTheSourceAndTheOption")]
        [InlineData(null,                                     "UPDATED_CELLS")]
        [InlineData(EssPartitionReplicateOption.UpdatedCells, "UPDATED_CELLS")]
        [InlineData(EssPartitionReplicateOption.AllCells,     "ALL_CELLS")]
        public async Task ReplicateDataAsync_SendsTheSourceAndTheOption( EssPartitionReplicateOption? option, string sent )
        {
            using var stub = Stub();

            var replicated = (await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken))[1];

            if ( option is { } given )
                await replicated.ReplicateDataAsync(given, TestContext.Current.CancellationToken);
            else
                await replicated.ReplicateDataAsync(cancellationToken: TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();

            Assert.StartsWith($"POST {_cubePath}/partitions/replicatedata?", request);
            Assert.Equal(new Dictionary<string, string> { ["serverName"] = _serverName, ["applicationName"] = "Source", ["databaseName"] = "Basic", ["replicateOption"] = sent }, Query(request));
        }

        [Fact(DisplayName = "PartitionTests - ReplicateDataAsync_OfAnotherKind_OrWithAnOptionThatIsNotOne_AsksNothing")]
        public async Task ReplicateDataAsync_OfAnotherKind_OrWithAnOptionThatIsNotOne_AsksNothing()
        {
            using var stub = Stub();

            var partitions = await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken);
            var requests   = stub.Requests.Count;

            await Assert.ThrowsAsync<InvalidOperationException>(() => partitions[0].ReplicateDataAsync(cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<InvalidOperationException>(() => partitions[2].ReplicateDataAsync(cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => partitions[1].ReplicateDataAsync((EssPartitionReplicateOption)9, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "PartitionTests - UpdateAsync_PatchesTheDefinitionOfThePartition_AndReadsItAgain")]
        public async Task UpdateAsync_PatchesTheDefinitionOfThePartition_AndReadsItAgain()
        {
            var changed = false;

            using var stub = Stub(refuse: line =>
            {
                changed |= line.StartsWith("PATCH ");

                return changed && line.StartsWith($"GET {_cubePath}/partitions")
                    ? (HttpStatusCode.OK, $@"{{""items"":[{_transparent.Replace("East of the source", "Changed")}]}}")
                    : null;
            });

            var partition = (await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken))[0];

            await partition.UpdateAsync(new EssPartitionOptions() { Description = "Changed", Areas = { new EssPartitionArea(@"""West""") } }, TestContext.Current.CancellationToken);

            var patch = stub.Requests.Single(request => request.StartsWith("PATCH "));
            var body  = JObject.Parse(Body(patch));

            Assert.StartsWith($"PATCH {_cubePath}/partitions HTTP", patch);
            Assert.Equal("TRANSPARENT", (string)body["type"]);
            Assert.False((bool)body["isNew"]);
            Assert.Equal(_serverName,   (string)body["sourceInfo"]["serverName"]);
            Assert.Equal("Source",      (string)body["sourceInfo"]["applicationName"]);
            Assert.Equal("Basic",       (string)body["sourceInfo"]["databaseName"]);
            Assert.Equal("Changed",     (string)body["sourceInfo"]["description"]);
            Assert.False((bool)body["sourceInfo"]["alterCredentials"]);
            Assert.Null(body["sourceInfo"]["password"]);
            Assert.Null(body["targetInfo"]);
            Assert.Equal(@"""West""",   (string)body["areas"][0]["sourceArea"]);
            Assert.Empty(body["mappings"]);

            Assert.Equal("Changed", partition.Description);

            // The server keeps what it holds of a user name and a password unless it is told to change them.
            await partition.UpdateAsync(new EssPartitionOptions(EssPartitionType.Transparent, "SOURCE", "basic")
            {
                SourceUserName = "other",
                SourcePassword = "one",
                TargetUserName = "another",
                TargetPassword = "two",
                Areas          = { new EssPartitionArea(@"""West""") },
            }, TestContext.Current.CancellationToken);

            body = JObject.Parse(Body(stub.Requests.Last(request => request.StartsWith("PATCH "))));

            Assert.True((bool)body["sourceInfo"]["alterCredentials"]);
            Assert.True((bool)body["targetInfo"]["alterCredentials"]);
            Assert.Equal("other",   (string)body["sourceInfo"]["userName"]);
            Assert.Equal("another", (string)body["targetInfo"]["userName"]);

            // The server names are those that the partition holds, whatever names it was made with.
            Assert.Equal(_serverName,                          (string)body["sourceInfo"]["serverName"]);
            Assert.Equal("http://target:9000/essbase/agent",   (string)body["targetInfo"]["serverName"]);
        }

        [Fact(DisplayName = "PartitionTests - UpdateAsync_AndValidateAsync_RefuseAChangeOfKindSourceOrConnection_AndAskNothing")]
        public async Task UpdateAsync_AndValidateAsync_RefuseAChangeOfKindSourceOrConnection_AndAskNothing()
        {
            using var stub = Stub();

            var partition = (await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken))[0];
            var requests  = stub.Requests.Count;

            var refused = new[]
            {
                new EssPartitionOptions() { PartitionType = EssPartitionType.Replicated },
                new EssPartitionOptions() { SourceApplicationName = "Elsewhere" },
                new EssPartitionOptions() { SourceCubeName = "Other" },
                new EssPartitionOptions() { DatasourceName = "sales" },
                new EssPartitionOptions() { SourceConnectionName = "there" },
                new EssPartitionOptions() { SourcePassword = "secret" },
                new EssPartitionOptions() { TargetServerName = "elsewhere:1423" },
            };

            foreach ( var options in refused )
            {
                await Assert.ThrowsAsync<ArgumentException>(() => partition.UpdateAsync(options, TestContext.Current.CancellationToken));
                await Assert.ThrowsAsync<ArgumentException>(() => partition.ValidateAsync(options, TestContext.Current.CancellationToken));
            }

            await Assert.ThrowsAsync<ArgumentNullException>(() => partition.UpdateAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "PartitionTests - ValidateAsync_OfThePartition_SendsItAsItIs_OrAsItWouldBeChanged")]
        public async Task ValidateAsync_OfThePartition_SendsItAsItIs_OrAsItWouldBeChanged()
        {
            using var stub = Stub();

            var partition = (await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken))[0];

            Assert.Empty(await partition.ValidateAsync(cancellationToken: TestContext.Current.CancellationToken));

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.StartsWith($"POST {_cubePath}/partitions/validate HTTP", stub.Requests.Last());
            Assert.False((bool)body["isNew"]);
            Assert.Equal("Source",             (string)body["sourceInfo"]["applicationName"]);
            Assert.Equal("East of the source", (string)body["sourceInfo"]["description"]);
            Assert.Equal(@"""East""",          (string)body["areas"][0]["sourceArea"]);
            Assert.Equal("Sales",              (string)body["areas"][0]["slices"][0]["sourceMember"]);
            Assert.Equal("Budget",             (string)body["mappings"][0]["targetMember"]);

            await partition.ValidateAsync(new EssPartitionOptions() { Areas = { new EssPartitionArea(@"""West""") } }, TestContext.Current.CancellationToken);

            body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.Equal(@"""West""", (string)body["areas"][0]["sourceArea"]);
            Assert.Null(body["sourceInfo"]["description"]);
        }

        [Theory(DisplayName = "PartitionTests - ThePartitionMembers_Refused_ThrowWithTheServersMessage")]
        [InlineData("Delete")]
        [InlineData("Lock")]
        [InlineData("Unlock")]
        [InlineData("ReplicateData")]
        [InlineData("Update")]
        [InlineData("Validate")]
        public async Task ThePartitionMembers_Refused_ThrowWithTheServersMessage( string member )
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No partition exists that matches provided information""}") : null);

            var partition = (await (await GetCubeAsync(stub)).GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken))[1];
            var locked    = partition.IsLocked;

            refusing = true;

            var exception = await Assert.ThrowsAsync<Exception>(() => RunAsync(partition, member, TestContext.Current.CancellationToken));

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("No partition exists that matches provided information", exception.Message);
            Assert.Equal(locked, partition.IsLocked);
        }

        #endregion

        #region Cancellation And Synchronous Forms

        [Fact(DisplayName = "PartitionTests - EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped()
        {
            using var stub      = Stub();
            using var cancelled = new CancellationTokenSource();

            var cube      = await GetCubeAsync(stub);
            var partition = (await cube.GetPartitionsAsync(cancellationToken: TestContext.Current.CancellationToken))[1];

            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.GetPartitionsAsync(cancellationToken: cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CreatePartitionAsync(Options(), cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.ValidatePartitionAsync(Options(), cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.GetPartitionCellCountsAsync(Options(), cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.GetSupportedFederatedPartitionTypesAsync(cancelled.Token));

            foreach ( var member in new[] { "Delete", "Lock", "Unlock", "ReplicateData", "Update", "Validate" } )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunAsync(partition, member, cancelled.Token));
        }

        [Fact(DisplayName = "PartitionTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            using var stub = Stub(refuse: Making(OnAnotherServer(_transparent)));

            var cube = await GetCubeAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                var partition = cube.GetPartitions()[1];

                cube.CreatePartition(Options());
                cube.ValidatePartition(Options());
                cube.GetPartitionCellCounts(Options());
                cube.GetSupportedFederatedPartitionTypes();

                partition.Lock();
                partition.Unlock();
                partition.ReplicateData();
                partition.Update(new EssPartitionOptions() { Areas = { new EssPartitionArea(@"""West""") } });
                partition.Validate();
                partition.Delete();
            });
        }

        #endregion

        #region Helpers

        private static EssPartitionOptions Options() => new EssPartitionOptions(EssPartitionType.Transparent, "Source", "Basic")
        {
            SourceUserName = "admin",
            SourcePassword = "password",
            Areas          = { new EssPartitionArea(@"""East""") },
        };

        private static Task RunAsync( IEssPartition partition, string member, CancellationToken cancellationToken ) => member switch
        {
            "Delete"        => partition.DeleteAsync(cancellationToken),
            "Lock"          => partition.LockAsync(cancellationToken),
            "Unlock"        => partition.UnlockAsync(cancellationToken),
            "ReplicateData" => partition.ReplicateDataAsync(cancellationToken: cancellationToken),
            "Update"        => partition.UpdateAsync(new EssPartitionOptions() { Areas = { new EssPartitionArea(@"""West""") } }, cancellationToken),
            _               => partition.ValidateAsync(cancellationToken: cancellationToken)
        };

        private static string OnAnotherServer( string partition ) => partition.Replace("//source:9000", "//other:9000");

        /// <summary>
        /// Returns answers for the list of the partitions that change each time a partition is posted.
        /// </summary>
        /// <param name="lists">The partitions listed before the first post, after it, and after each later one.</param>
        private static Func<string, (HttpStatusCode StatusCode, string Body)?> Listing( params string[][] lists )
        {
            var posted = 0;

            return line =>
            {
                if ( line.StartsWith($"POST {_cubePath}/partitions HTTP") )
                    posted++;

                return line.StartsWith($"GET {_cubePath}/partitions")
                    ? (HttpStatusCode.OK, $@"{{""items"":[{string.Join(",", lists[Math.Min(posted, lists.Length - 1)])}]}}")
                    : null;
            };
        }

        /// <summary>
        /// Returns answers for a list that has the three usual partitions, and also the one given once a partition is posted.
        /// </summary>
        /// <param name="made">The partition that the post makes.</param>
        private static Func<string, (HttpStatusCode StatusCode, string Body)?> Making( string made ) =>
            Listing(new[] { _transparent, _replicated, _federated }, new[] { _transparent, _replicated, _federated, made });

        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns the query of a request.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static Dictionary<string, string> Query( string request )
        {
            var target = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal)).Split(' ')[1];

            return target.IndexOf('?') is var start && start < 0
                ? new Dictionary<string, string>()
                : target.Substring(start + 1).Split('&').Select(pair => pair.Split('=')).ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        }

        /// <summary>
        /// Returns a stub of a server that has the application Sample and its cube Basic, which has a transparent, a replicated and a
        /// federated partition. It accepts every change and finds every definition valid.
        /// </summary>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke(requestLine) is { } refusal )
                    return refusal;

                var parts  = requestLine.Split(' ');
                var method = parts[0];
                var path   = parts[1].Split('?')[0];

                if ( method == "GET" && path.EndsWith("/applications/Sample") )
                    return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                if ( method == "GET" && path.EndsWith("/applications/Sample/databases/Basic") )
                    return (HttpStatusCode.OK, @"{""name"":""Basic"",""type"":""BSO"",""status"":""started""}");

                if ( method == "GET" && path.EndsWith("/partitions") )
                    return (HttpStatusCode.OK, $@"{{""items"":[{_transparent},{_replicated},{_federated}]}}");

                if ( method == "GET" && path.EndsWith("/partitions/supportedfederatedtypes") )
                    return (HttpStatusCode.OK, @"[""ANALYTIC_VIEW""]");

                if ( path.EndsWith("/partitions/cellcount") )
                    return (HttpStatusCode.OK, @"{""type"":""TRANSPARENT"",""areas"":[{""sourceArea"":""\""East\"""",""targetArea"":""\""Nowhere\"""",""sourceCellCount"":108528,""targetCellCount"":0}]}");

                return (HttpStatusCode.NoContent, string.Empty);
            }
        };

        #endregion
    }
}
