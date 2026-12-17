using System;
using System.Collections.Generic;
using System.Globalization;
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
    [CollectionDefinition(nameof(MdxReportTests), DisableParallelization = true), CollectionPriority(27)]
    public class MdxReportTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What the MDX reports that are saved in a cube do against Essbase: how they are saved, read, listed, changed, renamed, run and deleted, which names the server
    /// takes and refuses, how it treats the case of a name, what a change keeps of a report, and what a cube that is stopped or deleted does with them. The tests work
    /// in two applications that they create themselves, one with a copy of Sample.Basic, which Sample.Basic is only read for, and delete both at the end (and at the
    /// start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(MdxReportTests)), Trait("type", "execute")]
    public class MdxReportTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public MdxReportTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName = @"esssharp_mr_a";
        private const string OtherApplication = @"esssharp_mr_b";
        private const string CopyName        = @"BasicCopy";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        /// <summary>
        /// The MDX of a report that runs against the copy: two measures for two quarters of the actual figures of the east.
        /// </summary>
        private static readonly string QuartersMdx = $"SELECT {{[Sales],[COGS]}} ON COLUMNS, {{[Qtr1],[Qtr2]}} ON ROWS FROM {ApplicationName}.{CopyName} WHERE ([Actual],[East])";

        /// <summary>
        /// The MDX of a report that has the products of the copy for its rows, which have aliases in the alias table Default and none in Long Names.
        /// </summary>
        private static readonly string ProductsMdx = $"SELECT {{[Sales]}} ON COLUMNS, {{[100],[200]}} ON ROWS FROM {ApplicationName}.{CopyName} WHERE ([Actual],[East],[Qtr1])";

        [Fact(DisplayName = @"MdxReportTests - 01 - Essbase_Cube_SavesReadsListsAndDeletesMdxReports_KeepsTheTextOfTheMdxAndThePreferences_AndRefusesTheNamesItDoesNotTake"), Priority(01)]
        public async Task Essbase_Cube_SavesReadsListsAndDeletesMdxReports_KeepsTheTextOfTheMdxAndThePreferences_AndRefusesTheNamesItDoesNotTake()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);

                Assert.Empty(await cube.GetMdxReportsAsync(cancellationToken: Token));

                // A report is a name for an MDX query. The server keeps the text of the query as it is given, with the white space in it and around it, and does not check it.
                var mdx  = $"SELECT\r\n  {{[Sales]}}   ON COLUMNS,\n\t{{[Year]}} ON ROWS\n  FROM {ApplicationName}.{CopyName}  \n";
                var made = await cube.CreateMdxReportAsync("esssharp_mr_1", mdx, new EssMdxReportOptions { Description = "The first\r\nreport", NaturalLanguageQuery = "sales by year" }, Token);

                Assert.Equal("esssharp_mr_1", made.Name);
                Assert.Equal(EssType.MdxReport, made.Type);
                Assert.Same(cube, made.Cube);
                Assert.Equal(NamedQueryType.MDX, made.QueryType);
                Assert.Equal(mdx, made.Mdx);
                Assert.Equal("The first\r\nreport", made.Description);
                Assert.Equal("sales by year", made.NaturalLanguageQuery);
                Assert.True(made.IsAiGenerated);

                var got = await cube.GetMdxReportAsync("esssharp_mr_1", Token);

                Assert.Equal(mdx, got.Mdx);
                Assert.Equal("The first\r\nreport", got.Description);
                Assert.Equal("sales by year", got.NaturalLanguageQuery);
                Assert.True(got.IsAiGenerated);

                // The server matches the name of a report exactly, so a report is not got by a name that differs from its own in case, and it has no report that is not there.
                await RefusedAsync("No query exists with this name", () => cube.GetMdxReportAsync("ESSSHARP_MR_1", Token));
                await RefusedAsync("No query exists with this name", () => cube.GetMdxReportAsync("esssharp_mr_missing", Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.GetMdxReportAsync(" ", Token));

                // A report with no question is not AI generated. The preferences of a report that has them come back as they were saved, with the alias table and how members are named.
                var options = new EssMdxReportOptions
                {
                    Preferences = new EssQueryPreferences
                    {
                        AliasTable = "Long Names", Dataless = true, HideRestrictedData = true, CellAttributes = true, FormatString = false, FormatValues = true,
                        MeaninglessCells = true, TextList = true, UrlDrillThrough = true, MemberIdentifier = EssQueryReport.ReportMemberIdentifier.UniqueName
                    }
                };

                var preferred = await cube.CreateMdxReportAsync("esssharp_mr_2", QuartersMdx, options, Token);

                Assert.False(preferred.IsAiGenerated);
                Assert.Null(preferred.NaturalLanguageQuery);
                Assert.Null(preferred.Description);

                var read = (await cube.GetMdxReportAsync("esssharp_mr_2", Token)).Preferences;

                Assert.NotNull(read);
                Assert.True(read.Dataless);
                Assert.True(read.HideRestrictedData);
                Assert.True(read.CellAttributes);
                Assert.False(read.FormatString);
                Assert.True(read.FormatValues);
                Assert.True(read.MeaninglessCells);
                Assert.True(read.TextList);
                Assert.True(read.UrlDrillThrough);
                Assert.Equal("Long Names", read.AliasTable);
                Assert.Equal(EssQueryReport.ReportMemberIdentifier.UniqueName, read.MemberIdentifier);

                // The reports are listed with their kind, their description and whether they are AI generated, and without the MDX, the preferences and the question, which
                // a read of each of them gives. The server does not list them in the order of their names.
                var listed = await cube.GetMdxReportsAsync(cancellationToken: Token);

                Assert.Equal(new[] { "esssharp_mr_1", "esssharp_mr_2" }, listed.Select(report => report.Name).Order(StringComparer.Ordinal));
                Assert.All(listed, report => Assert.Same(cube, report.Cube));
                Assert.All(listed, report => Assert.Equal(NamedQueryType.MDX, report.QueryType));
                Assert.All(listed, report => Assert.Null(report.Mdx));
                Assert.All(listed, report => Assert.Null(report.Preferences));
                Assert.All(listed, report => Assert.Null(report.NaturalLanguageQuery));

                var first  = listed.Single(report => report.Name == "esssharp_mr_1");
                var second = listed.Single(report => report.Name == "esssharp_mr_2");

                Assert.Equal("The first\r\nreport", first.Description);
                Assert.True(first.IsAiGenerated);
                Assert.Null(second.Description);
                Assert.False(second.IsAiGenerated);

                await first.GetDetailsAsync(Token);

                Assert.Equal(mdx, first.Mdx);
                Assert.Equal("sales by year", first.NaturalLanguageQuery);
                Assert.True(first.IsAiGenerated);

                foreach ( var detailed in await cube.GetMdxReportsAsync(getDetails: true, Token) )
                    Assert.NotNull(detailed.Mdx);

                // A name that the cube has a report of is refused, whatever its case, and the report is as it was.
                await RefusedAsync("already exists", () => cube.CreateMdxReportAsync("esssharp_mr_1", QuartersMdx, cancellationToken: Token));
                await RefusedAsync("already exists", () => cube.CreateMdxReportAsync("ESSSHARP_MR_1", QuartersMdx, cancellationToken: Token));
                Assert.Equal(mdx, (await cube.GetMdxReportAsync("esssharp_mr_1", Token)).Mdx);

                // The library refuses what the server would take for nothing, and asks it nothing.
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateMdxReportAsync(" ", QuartersMdx, cancellationToken: Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateMdxReportAsync("esssharp_mr_3", " ", cancellationToken: Token));

                // The server keeps a name as it is given, spaces at its ends included, and takes a name of a character, of unicode letters, with a percent sign, and of 255 characters.
                foreach ( var name in new[] { " esssharp_mr_pad ", "x", "ünïçödé", "esssharp_100%_mr", new string('n', 255) } )
                {
                    var saved = await cube.CreateMdxReportAsync(name, QuartersMdx, cancellationToken: Token);

                    Assert.Equal(name, saved.Name);
                    Assert.Equal(name, (await cube.GetMdxReportAsync(name, Token)).Name);
                    Assert.Contains(name, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(report => report.Name));

                    await saved.DeleteAsync(Token);
                }

                // It refuses a name of more than 255 characters, and one with a space between characters or a character that it does not take.
                foreach ( var name in new[] { new string('n', 256), "a b", "a.b", "a/b", "a?b", "a\"b", "a;b", "a'b", "a:b", "a*b", "a<b", "a\\b" } )
                    await RefusedAsync("Invalid report name", () => cube.CreateMdxReportAsync(name, QuartersMdx, cancellationToken: Token));

                Assert.Equal(new[] { "esssharp_mr_1", "esssharp_mr_2" }, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(report => report.Name).Order(StringComparer.Ordinal));

                // A report is deleted by its name, and the server answers the deletion of a report that it does not have as done.
                await first.DeleteAsync(Token);
                await first.DeleteAsync(Token);
                await RefusedAsync("No query exists with this name", () => cube.GetMdxReportAsync("esssharp_mr_1", Token));
                await RefusedAsync("No query exists with this name", () => first.GetDetailsAsync(Token));

                Assert.Equal(new[] { "esssharp_mr_2" }, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(report => report.Name));

                await second.DeleteAsync(Token);

                Assert.Empty(await cube.GetMdxReportsAsync(cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"MdxReportTests - 02 - Essbase_MdxReport_UpdateReplacesAllOfTheReport_AndRenameKeepsIt_AndFailsForAReportTheServerDoesNotHave"), Priority(02)]
        public async Task Essbase_MdxReport_UpdateReplacesAllOfTheReport_AndRenameKeepsIt_AndFailsForAReportTheServerDoesNotHave()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube   = await CreateCopyAsync(server);
                var report = await cube.CreateMdxReportAsync("esssharp_mr_1", QuartersMdx, new EssMdxReportOptions
                {
                    Description = "Before", NaturalLanguageQuery = "a question", Preferences = new EssQueryPreferences { Dataless = true, MeaninglessCells = true }
                }, Token);

                // A change takes the whole of the report, so what it does not give is gone, and the name and the kind of the report are kept.
                await report.UpdateAsync(ProductsMdx, new EssMdxReportOptions { Description = "After" }, Token);

                Assert.Equal("esssharp_mr_1", report.Name);
                Assert.Equal(NamedQueryType.MDX, report.QueryType);
                Assert.Equal(ProductsMdx, report.Mdx);
                Assert.Equal("After", report.Description);
                Assert.Null(report.NaturalLanguageQuery);
                Assert.False(report.IsAiGenerated);

                var read = await cube.GetMdxReportAsync("esssharp_mr_1", Token);

                Assert.Equal(ProductsMdx, read.Mdx);
                Assert.Equal("After", read.Description);
                Assert.Null(read.NaturalLanguageQuery);
                Assert.False(read.IsAiGenerated);
                Assert.Equal(NamedQueryType.MDX, read.QueryType);

                // The preferences are not kept: a report that has none runs with what the server has for it, which has values.
                Assert.True(read.Preferences is null || (!read.Preferences.Dataless && !read.Preferences.MeaninglessCells));
                Assert.NotEmpty(Numbers((await read.GetReportAsync(cancellationToken: Token)).Data));

                await report.UpdateAsync(QuartersMdx, cancellationToken: Token);

                Assert.Null((await cube.GetMdxReportAsync("esssharp_mr_1", Token)).Description);
                Assert.Single(await cube.GetMdxReportsAsync(cancellationToken: Token));

                // The server does not check the MDX that it is given to keep, so it is refused when the report is run.
                await report.UpdateAsync("SELECT nonsense", cancellationToken: Token);

                Assert.Equal("SELECT nonsense", (await cube.GetMdxReportAsync("esssharp_mr_1", Token)).Mdx);
                await RefusedAsync("Unknown Member nonsense used in query", () => report.GetReportAsync(cancellationToken: Token));

                await Assert.ThrowsAsync<ArgumentException>(() => report.UpdateAsync(" ", cancellationToken: Token));
                await report.UpdateAsync(ProductsMdx, new EssMdxReportOptions { Description = "Keeps through a rename" }, Token);

                // A rename keeps what the report holds and gives it the new name, and no report is left by the old one.
                await report.RenameAsync("esssharp_mr_renamed", Token);

                Assert.Equal("esssharp_mr_renamed", report.Name);
                Assert.Equal(ProductsMdx, report.Mdx);
                Assert.Equal("Keeps through a rename", report.Description);

                var renamed = await cube.GetMdxReportAsync("esssharp_mr_renamed", Token);

                Assert.Equal(ProductsMdx, renamed.Mdx);
                Assert.Equal("Keeps through a rename", renamed.Description);
                Assert.Equal(new[] { "esssharp_mr_renamed" }, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(item => item.Name));
                await RefusedAsync("No query exists with this name", () => cube.GetMdxReportAsync("esssharp_mr_1", Token));

                // A rename to its own name is answered as done and changes nothing. One to a name that another report has is refused, as one to that name in another case is, and
                // so is one to its own name in another case, which is the same report, as the server looks the name up without regard to case. The reports are as they were.
                var other = await cube.CreateMdxReportAsync("esssharp_mr_other", QuartersMdx, new EssMdxReportOptions { Description = "Other" }, Token);

                await report.RenameAsync("esssharp_mr_renamed", Token);
                await RefusedAsync("Unable to rename", () => report.RenameAsync("esssharp_mr_other", Token));
                await RefusedAsync("DUPLICATE.QUERY.EXISTS", () => report.RenameAsync("ESSSHARP_MR_OTHER", Token));
                await RefusedAsync("DUPLICATE.QUERY.EXISTS", () => report.RenameAsync("ESSSHARP_MR_RENAMED", Token));

                Assert.Equal("esssharp_mr_renamed", report.Name);
                Assert.Equal("Other", (await cube.GetMdxReportAsync("esssharp_mr_other", Token)).Description);
                Assert.Equal("Keeps through a rename", (await cube.GetMdxReportAsync("esssharp_mr_renamed", Token)).Description);
                Assert.Equal(2, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Count);

                await Assert.ThrowsAsync<ArgumentException>(() => report.RenameAsync(" ", Token));

                // The server answers a rename of a report that it does not have as done, and changes nothing, so the library reads the report by its new name, and fails for the
                // one that was renamed by another object, which has its old name still, and holds on to it.
                var stale = await cube.GetMdxReportAsync("esssharp_mr_other", Token);

                await other.RenameAsync("esssharp_mr_moved", Token);

                var exception = await Assert.ThrowsAsync<Exception>(() => stale.RenameAsync("esssharp_mr_never", Token));

                _output.WriteLine(exception.Message);

                Assert.StartsWith("The server answered the rename", exception.Message);
                Assert.Contains("No query exists with this name", exception.Message);
                Assert.Equal("esssharp_mr_other", stale.Name);

                // The change and the deletion of a report that is not there are not the same: a change is refused, and a deletion is answered as done.
                await RefusedAsync("No query exists with this name", () => stale.UpdateAsync(QuartersMdx, cancellationToken: Token));
                await stale.DeleteAsync(Token);

                // A report that is named rename cannot be changed: the request for it is the one of a rename, which the server answers with nothing and changes nothing, so
                // the change fails and the report is as it was. It is read and deleted by its name as another is.
                var named = await cube.CreateMdxReportAsync("rename", QuartersMdx, new EssMdxReportOptions { Description = "Before" }, Token);
                var fails = await Assert.ThrowsAsync<Exception>(() => named.UpdateAsync(ProductsMdx, new EssMdxReportOptions { Description = "After" }, Token));

                _output.WriteLine(fails.Message);

                Assert.Contains("Received an empty or invalid response.", fails.Message);
                Assert.Equal(QuartersMdx, named.Mdx);
                Assert.Equal(QuartersMdx, (await cube.GetMdxReportAsync("rename", Token)).Mdx);
                Assert.Equal("Before", (await cube.GetMdxReportAsync("rename", Token)).Description);

                await named.DeleteAsync(Token);

                Assert.Equal(new[] { "esssharp_mr_moved", "esssharp_mr_renamed" }, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(item => item.Name).Order(StringComparer.Ordinal));
            });
        }

        [Fact(DisplayName = @"MdxReportTests - 03 - Essbase_MdxReport_RunsByItsName_LikeTheQueryItHolds_WithTheAliasTableAndThePreferencesItIsGiven_AndFailsWithTheServersMessage"), Priority(03)]
        public async Task Essbase_MdxReport_RunsByItsName_LikeTheQueryItHolds_WithTheAliasTableAndThePreferencesItIsGiven_AndFailsWithTheServersMessage()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube    = await CreateCopyAsync(server);
                var quarter = await cube.CreateMdxReportAsync("esssharp_mr_quarters", QuartersMdx, cancellationToken: Token);
                var product = await cube.CreateMdxReportAsync("esssharp_mr_products", ProductsMdx, cancellationToken: Token);

                // A report is run by its name and gives what the query gives when it is run on its own.
                var expected = await cube.ExecuteMdxQueryAsync(QuartersMdx, cancellationToken: Token);
                var run      = await quarter.GetReportAsync(cancellationToken: Token);

                Assert.Equal(Flatten(expected.Data), Flatten(run.Data));
                Assert.Equal(expected.Metadata.ColumnDimensionMembers, run.Metadata.ColumnDimensionMembers);
                Assert.Equal(expected.Metadata.RowDimensionMembers, run.Metadata.RowDimensionMembers);
                Assert.Equal(expected.Metadata.PageDimensionMembers, run.Metadata.PageDimensionMembers);

                Assert.Contains("Sales", Flatten(run.Data));
                Assert.Contains("Qtr2", Flatten(run.Data));
                Assert.Equal(4, Numbers(run.Data).Count);

                // The layout is the one that the preferences ask for, as it is for a query that is run on its own.
                var layout = new EssQueryPreferences { Axes = EssQueryReport.ReportAxes.Rows };

                Assert.Equal(Flatten((await cube.ExecuteMdxQueryAsync(QuartersMdx, layout, Token)).Data), Flatten((await quarter.GetReportAsync(preferences: layout, cancellationToken: Token)).Data));

                // The members are named by their names, unless the report is run with an alias table, which names them by their aliases in it, and by their names where it has
                // none for them. A blank alias table is no alias table.
                Assert.Equal(new[] { "100", "200" }, Labels(await product.GetReportAsync(cancellationToken: Token)));
                Assert.Equal(new[] { "100", "200" }, Labels(await product.GetReportAsync(" ", cancellationToken: Token)));
                Assert.Equal(new[] { "Colas", "Root Beer" }, Labels(await product.GetReportAsync("Default", cancellationToken: Token)));
                Assert.Equal(new[] { "100", "200" }, Labels(await product.GetReportAsync("Long Names", cancellationToken: Token)));

                await RefusedAsync("NoSuchTable", () => product.GetReportAsync("NoSuchTable", cancellationToken: Token));

                // A preference that the server keeps with the report takes effect when it is run: a report that is saved dataless has no values, and one that is not has them.
                var dataless = await cube.CreateMdxReportAsync("esssharp_mr_dataless", QuartersMdx, new EssMdxReportOptions { Preferences = new EssQueryPreferences { Dataless = true } }, Token);

                Assert.Empty(Numbers((await dataless.GetReportAsync(cancellationToken: Token)).Data));
                Assert.Contains("Sales", Flatten((await dataless.GetReportAsync(cancellationToken: Token)).Data));

                // A query that cannot be run is saved all the same, and refused with the server's message when it is run, as is one that is for another cube, which the server
                // matches with the cube that holds the report. A query with no FROM runs against the cube that holds it.
                var broken = await cube.CreateMdxReportAsync("esssharp_mr_broken", "SELECT nonsense", cancellationToken: Token);
                var other  = await cube.CreateMdxReportAsync("esssharp_mr_other", "SELECT {[Sales]} ON COLUMNS FROM Sample.Basic", cancellationToken: Token);
                var nofrom = await cube.CreateMdxReportAsync("esssharp_mr_nofrom", "SELECT {[Sales]} ON COLUMNS", cancellationToken: Token);

                await RefusedAsync("Unknown Member nonsense used in query", () => broken.GetReportAsync(cancellationToken: Token));
                await RefusedAsync("does not match with current application/database", () => other.GetReportAsync(cancellationToken: Token));

                Assert.Contains("Sales", Flatten((await nofrom.GetReportAsync(cancellationToken: Token)).Data));

                // The server answers a report that it does not have with its message.
                await product.DeleteAsync(Token);
                await RefusedAsync("No query exists with this name", () => product.GetReportAsync(cancellationToken: Token));

                // A run does not change the report.
                Assert.Equal(QuartersMdx, (await cube.GetMdxReportAsync("esssharp_mr_quarters", Token)).Mdx);
            });
        }

        [Fact(DisplayName = @"MdxReportTests - 04 - Essbase_MdxReports_OfAStoppedCube_AreSavedChangedRenamedAndDeleted_AndRunningOneStartsTheCube"), Priority(04)]
        public async Task Essbase_MdxReports_OfAStoppedCube_AreSavedChangedRenamedAndDeleted_AndRunningOneStartsTheCube()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube     = await CreateCopyAsync(server);
                var existing = await cube.CreateMdxReportAsync("esssharp_mr_1", QuartersMdx, cancellationToken: Token);

                await cube.StopAsync(Token);

                Assert.Equal(EssApplicationStatus.Stopped, await CubeStatusAsync(server));

                // The server keeps the reports in a store of its own, so a cube does not have to be running for any of its requests, which do not start it.
                var made = await cube.CreateMdxReportAsync("esssharp_mr_2", ProductsMdx, new EssMdxReportOptions { Description = "Made while stopped" }, Token);

                Assert.Equal("Made while stopped", (await cube.GetMdxReportAsync("esssharp_mr_2", Token)).Description);
                Assert.Equal(2, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Count);

                await made.UpdateAsync(ProductsMdx, new EssMdxReportOptions { Description = "Changed while stopped" }, Token);
                await made.RenameAsync("esssharp_mr_3", Token);
                await existing.DeleteAsync(Token);

                Assert.Equal(new[] { "esssharp_mr_3" }, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Select(report => report.Name));
                Assert.Equal("Changed while stopped", (await cube.GetMdxReportAsync("esssharp_mr_3", Token)).Description);
                Assert.Equal(EssApplicationStatus.Stopped, await CubeStatusAsync(server));

                // Running a report starts the cube, and gives the values of the report.
                var run = await made.GetReportAsync("Default", cancellationToken: Token);

                Assert.Equal(new[] { "Colas", "Root Beer" }, Labels(run));
                Assert.NotEmpty(Numbers(run.Data));
                Assert.Equal(EssApplicationStatus.Started, await CubeStatusAsync(server));
            });
        }

        [Fact(DisplayName = @"MdxReportTests - 05 - Essbase_MdxReports_AreDeletedWithTheirApplication_AndAreNotLeftForANewApplicationOfTheSameName"), Priority(05)]
        public async Task Essbase_MdxReports_AreDeletedWithTheirApplication_AndAreNotLeftForANewApplicationOfTheSameName()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var application = await server.CreateApplicationAsync(OtherApplication, CopyName, cancellationToken: Token);
                var cube        = await application.GetCubeAsync(CopyName, Token);

                await cube.CreateMdxReportAsync("esssharp_mr_1", $"SELECT {{[Year]}} ON COLUMNS FROM {OtherApplication}.{CopyName}", cancellationToken: Token);
                await cube.CreateMdxReportAsync("esssharp_mr_2", $"SELECT {{[Year]}} ON COLUMNS FROM {OtherApplication}.{CopyName}", cancellationToken: Token);

                Assert.Equal(2, (await cube.GetMdxReportsAsync(cancellationToken: Token)).Count);

                await application.DeleteAsync(Token);

                // The reports go with the application, so the application that is made again has none, and the server does not keep them for a name.
                var again = await (await server.CreateApplicationAsync(OtherApplication, CopyName, cancellationToken: Token)).GetCubeAsync(CopyName, Token);

                Assert.Empty(await again.GetMdxReportsAsync(cancellationToken: Token));
                await RefusedAsync("No query exists with this name", () => again.GetMdxReportAsync("esssharp_mr_1", Token));
            });
        }

        #region Helpers

        /// <summary>
        /// Runs the test with the applications it uses cleaned away before it and after it, and without hiding why the test failed when the clean up after it fails as well.
        /// </summary>
        /// <param name="server">The server.</param>
        /// <param name="test">The test.</param>
        private async Task RunAsync( IEssServer server, Func<Task> test )
        {
            Exception failure = null;

            try
            {
                await CleanUpAsync(server);
                await test();
            }
            catch ( Exception exception )
            {
                failure = exception;
                throw;
            }
            finally
            {
                try
                {
                    await CleanUpAsync(server);
                }
                catch ( Exception cleanUp ) when ( failure is not null )
                {
                    _output.WriteLine($"The clean up failed as well: {cleanUp.Message}");
                }
            }
        }

        /// <summary>
        /// Asserts that the action is refused by the server: it throws an exception of the library, whose message has the server's refusal after it, which is HTTP 400, and the
        /// part of it that the given text names.
        /// </summary>
        /// <param name="reason">A part of the server's message.</param>
        /// <param name="action">The action.</param>
        private async Task RefusedAsync( string reason, Func<Task> action )
        {
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine(exception.Message);

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);
            Assert.Contains(reason, exception.Message, StringComparison.OrdinalIgnoreCase);
            Assert.NotNull(exception.InnerException);
        }

        /// <summary>
        /// Copies Sample.Basic into a new application and returns the copy. The application's own cube, Placeholder, has an empty outline. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyAsync( IEssServer server )
        {
            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: Token);
            var sample      = await server.GetApplicationAsync(@"Sample", Token).GetCubeAsync(@"Basic", Token);

            await sample.CopyAsync(CopyName, ApplicationName, Token);

            return await application.GetCubeAsync(CopyName, Token);
        }

        /// <summary>
        /// Returns the status of the copy, as the server has it now.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<EssApplicationStatus> CubeStatusAsync( IEssServer server ) =>
            (await (await server.GetApplicationAsync(ApplicationName, Token)).GetCubeAsync(CopyName, Token)).Status;

        /// <summary>
        /// Returns the cells of the data of a report in the order they are in, as the text they have.
        /// </summary>
        /// <param name="data">The data of a report.</param>
        private static List<string> Flatten( object[,] data ) => data.Cast<object>().Select(cell => cell?.ToString() ?? string.Empty).ToList();

        /// <summary>
        /// Returns the cells of the data of a report that are numbers, which are its values, as the headings of a report of this test are names.
        /// </summary>
        /// <param name="data">The data of a report.</param>
        private static List<string> Numbers( object[,] data ) => Flatten(data).Where(cell => double.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out _)).ToList();

        /// <summary>
        /// Returns the names that a report of the products gives its rows, which are the first cells of the rows after the heading.
        /// </summary>
        /// <param name="report">The report.</param>
        private static string[] Labels( EssQueryReport report ) => Enumerable.Range(0, report.Data.GetLength(0)).Select(row => report.Data[row, 0]?.ToString()).Where(label => !string.IsNullOrEmpty(label)).ToArray();

        /// <summary>
        /// Deletes the applications of these tests, if the server has them, which it does when a failed run left them. The reports of a cube go with it.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    foreach ( var name in new[] { ApplicationName, OtherApplication } )
                    {
                        if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == name) is { } application )
                            await application.DeleteAsync(CancellationToken.None);
                    }

                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).Any(candidate => candidate.Name == ApplicationName || candidate.Name == OtherApplication) )
                        throw new InvalidOperationException("An application of the test is still listed.");

                    return;
                }
                catch when ( attempt < 4 )
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), CancellationToken.None);
                }
            }
        }

        #endregion
    }
}
