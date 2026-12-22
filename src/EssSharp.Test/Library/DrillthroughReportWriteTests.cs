using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

using static EssSharp.Test.Library.CubeOperationStub;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of creating and updating the drill-through reports of a cube against a loopback stub that scripts the
    /// server's responses and keeps the requests it receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class DrillthroughReportWriteTests
    {
        private const string _reports = Cube + "/reports";

        private const string _list       = @"{""items"":[{""name"":""Sales""}]}";
        private const string _definition = @"{""name"":""Sales"",""type"":""DATASOURCE"",""dataSourceName"":""warehouse"",""columns"":[""STATE""],""drillableRegions"":[""\""Sales\""""],""useTempTables"":true,
            ""columnMapping"":{""STATE"":{""dimension"":""Market"",""generation"":""Gen3"",""type"":""PARENT_CHILD"",""generationNumber"":3}},
            ""parameterMapping"":{""MONTH"":{""dimension"":""Year"",""level"":""Lev0"",""type"":""LEVEL0""}}}";

        [Fact(DisplayName = "DrillthroughReportWriteTests - CreateAsync_PostsTheDefinition_AndReadsBackWhatTheServerSaved")]
        public async Task CreateAsync_PostsTheDefinition_AndReadsBackWhatTheServerSaved()
        {
            using var stub = Stub();

            var report = await (await CubeAsync(stub)).CreateDrillthroughReportAsync(new EssDrillthroughDetails()
            {
                Name              = "Sales",
                Type              = "DATASOURCE",
                DataSourceName    = "warehouse",
                Columns           = new List<string>() { "STATE" },
                DrillableRegions  = new List<string>() { @"""Sales""" },
                UseTempTables     = true,
                ColumnMappings    = new() { ["STATE"] = new() { Dimension = "Market", Generation = "Gen3", Type = "parent_child", GenerationNumber = 3 } },
                ParameterMappings = new() { ["MONTH"] = new() { Dimension = "Year", Level = "Lev0", Type = "LEVEL0" } }
            }, TestContext.Current.CancellationToken);

            Assert.Equal($"POST {_reports}", Sent(stub));
            AssertJson(_definition, Body(stub));

            Assert.Equal("Sales",        report.Name);
            Assert.Equal("PARENT_CHILD", report.Details.ColumnMappings["STATE"].Type);
            Assert.Equal(3,              report.Details.ColumnMappings["STATE"].GenerationNumber);
            Assert.Equal("LEVEL0",       report.Details.ParameterMappings["MONTH"].Type);
        }

        [Fact(DisplayName = "DrillthroughReportWriteTests - UpdateAsync_OfTheDetailsThatWereRead_PutsAllOfThemBack")]
        public async Task UpdateAsync_OfTheDetailsThatWereRead_PutsAllOfThemBack()
        {
            using var stub = Stub();

            var report  = await (await CubeAsync(stub)).GetDrillthroughReportAsync("Sales", true, TestContext.Current.CancellationToken);
            var details = report.Details;

            // Another spelling of the case of the name is the same report, and no name is its name.
            details.Name = "SALES";

            Assert.Same(report, await report.UpdateAsync(details, TestContext.Current.CancellationToken));

            Assert.Equal($"PUT {_reports}/Sales", Sent(stub));
            AssertJson(_definition, Body(stub));

            details.Name = null;

            await report.UpdateAsync(details, TestContext.Current.CancellationToken);

            Assert.Equal("Sales", report.Name);
        }

        /// <summary>
        /// Definitions that lack what the server needs, or name a type of mapping that there is none of.
        /// </summary>
        public static TheoryData<EssDrillthroughDetails> IncompleteDefinitions => new()
        {
            Url(details => details.Type = " "),
            Url(details => details.DrillableRegions = null),
            Url(details => details.DrillableRegions = new List<string>()),
            Url(details => details.Url = null),
            Url(details => details.ColumnMappings = new() { ["STATE"] = new() { Type = "CHILD" } }),
            Url(details => details.ParameterMappings = new() { ["MONTH"] = new() { Type = "3" } })
        };

        [Theory(DisplayName = "DrillthroughReportWriteTests - CreateAndUpdateAsync_OfAnIncompleteDefinition_ThrowAndSendNothing"), MemberData(nameof(IncompleteDefinitions), DisableDiscoveryEnumeration = true)]
        public async Task CreateAndUpdateAsync_OfAnIncompleteDefinition_ThrowAndSendNothing( EssDrillthroughDetails details )
        {
            using var stub = Stub();

            var cube     = await CubeAsync(stub);
            var report   = await cube.GetDrillthroughReportAsync("Sales", cancellationToken: TestContext.Current.CancellationToken);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateDrillthroughReportAsync(details, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => report.UpdateAsync(details, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "DrillthroughReportWriteTests - CreateAndUpdateAsync_WithoutADefinitionOrWithTheWrongName_ThrowAndSendNothing")]
        public async Task CreateAndUpdateAsync_WithoutADefinitionOrWithTheWrongName_ThrowAndSendNothing()
        {
            using var stub = Stub();

            var cube     = await CubeAsync(stub);
            var report   = await cube.GetDrillthroughReportAsync("Sales", cancellationToken: TestContext.Current.CancellationToken);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.CreateDrillthroughReportAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentNullException>(() => report.UpdateAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateDrillthroughReportAsync(Url(details => details.Name = " "), TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => report.UpdateAsync(Url(details => details.Name = "Costs"), TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "DrillthroughReportWriteTests - CreateAndUpdateAsync_WhenRefused_ThrowWithTheServersMessage")]
        public async Task CreateAndUpdateAsync_WhenRefused_ThrowWithTheServersMessage()
        {
            using var stub = Stub(refuse: true);

            var cube   = await CubeAsync(stub);
            var report = await cube.GetDrillthroughReportAsync("Sales", cancellationToken: TestContext.Current.CancellationToken);

            var created = await Assert.ThrowsAsync<Exception>(() => cube.CreateDrillthroughReportAsync(Url(), TestContext.Current.CancellationToken));
            var updated = await Assert.ThrowsAsync<Exception>(() => report.UpdateAsync(Url(), TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to create drill-through report ""Sales"" in cube ""Basic"".", created.Message);
            Assert.StartsWith(@"Unable to update report ""Sales"".", updated.Message);
            Assert.Contains("is already present", created.Message);
            Assert.Contains("is already present", updated.Message);
            Assert.Null(report.Details);
        }

        [Fact(DisplayName = "DrillthroughReportWriteTests - CreateAndUpdate_WhenCancelledOrBlocked_DoNotWrapOrDeadlock")]
        public async Task CreateAndUpdate_WhenCancelledOrBlocked_DoNotWrapOrDeadlock()
        {
            using var stub = Stub();
            using var cancelled = new CancellationTokenSource();

            cancelled.Cancel();

            var cube   = await CubeAsync(stub);
            var report = await cube.GetDrillthroughReportAsync("Sales", cancellationToken: TestContext.Current.CancellationToken);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cube.CreateDrillthroughReportAsync(Url(), cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => report.UpdateAsync(Url(), cancelled.Token));

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal("Sales", cube.CreateDrillthroughReport(Url()).Name);
                report.Update(Url());
            });

            Assert.Equal($"PUT {_reports}/Sales", Sent(stub));
        }

        /// <summary>
        /// Returns a definition of a URL report named Sales, with the given change.
        /// </summary>
        private static EssDrillthroughDetails Url( Action<EssDrillthroughDetails> change = null )
        {
            var details = new EssDrillthroughDetails() { Name = "Sales", Type = "URL", Url = "http://example.com/", DrillableRegions = new List<string>() { @"""Sales""" } };

            change?.Invoke(details);

            return details;
        }

        /// <summary />
        private static void AssertJson( string expected, string actual ) => Assert.True(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(actual)), actual);

        /// <summary>
        /// Returns a stub with one report, Sales, which answers a create and an update with its definition, or refuses them.
        /// </summary>
        private static LoopbackEssbaseStub Stub( bool refuse = false ) => Create(( method, path ) => (method, path) switch
        {
            ("GET", _reports)                => (HttpStatusCode.OK, _list),
            ("GET", _reports + "/Sales")     => (HttpStatusCode.OK, _definition),
            ("POST", _reports) or ("PUT", _) => refuse
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Drill through Url [Sales] is already present""}")
                : (HttpStatusCode.OK, _definition),
            _ => null
        });
    }
}
