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
    /// Client-side tests of the MDX reports that are saved in a cube, against a loopback stub that answers as the server does: the report that was saved or
    /// changed for a save and a change, nothing for a rename and a deletion, the report by the name it is asked for or the reports in a list, the answer of a run
    /// as the octet stream that the server sends it as, and a refusal with the server's message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class MdxReportTests
    {
        private const string _base    = "/essbase/rest/v1";
        private const string _root    = _base + "/applications/Sample";
        private const string _reports = _root + "/databases/Basic/queries";
        private const string _run     = _root + "/databases/Basic/mdx";

        private const string _refusal = @"{""errorMessage"":""nope"",""errorCode"":1}";

        #region Make

        [Fact(DisplayName = "MdxReportTests - CreateMdxReportAsync_PostsTheNameTheTypeAndWhatItIsToSave_AndGivesTheReportTheServerAnswers")]
        public async Task CreateMdxReportAsync_PostsTheNameTheTypeAndWhatItIsToSave_AndGivesTheReportTheServerAnswers()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var report = await cube.CreateMdxReportAsync("Made", "SELECT {[Sales]} ON COLUMNS FROM Sample.Basic", new EssMdxReportOptions
            {
                Description          = "A description",
                NaturalLanguageQuery = "sales",
                Preferences          = new EssQueryPreferences { Dataless = true, FormatString = false, AliasTable = "Long Names", MemberIdentifier = EssQueryReport.ReportMemberIdentifier.UniqueName }
            }, TestContext.Current.CancellationToken);

            var post = stub.Requests.Single(request => request.StartsWith("POST "));

            Assert.Equal($"POST {_reports} HTTP/1.1", RequestLine(post));
            Assert.Contains("Content-Type: application/json", post);

            var body = JObject.Parse(Body(post));

            Assert.Equal(new[] { "name", "query", "type" }, body.Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("Made", (string)body["name"]);
            Assert.Equal("MDX", (string)body["type"]);
            Assert.Equal("A description", (string)body["query"]["description"]);
            Assert.Equal("SELECT {[Sales]} ON COLUMNS FROM Sample.Basic", (string)body["query"]["spec"]);
            Assert.Equal("sales", (string)body["query"]["nlq"]);

            // The preferences that the server keeps are sent as it keeps them, with the alias table, which running a query does not send.
            var preferences = (JObject)body["query"]["preferences"];

            Assert.True((bool)preferences["dataless"]);
            Assert.False((bool)preferences["formatString"]);
            Assert.False((bool)preferences["hideRestrictedData"]);
            Assert.Equal("Long Names", (string)preferences["aliasTableName"]);
            Assert.Equal("UNIQUE_NAME", (string)preferences["memberIdentifierType"]);

            // No read back follows, as the server answered with the report that it saved.
            Assert.Equal(stub.Requests.Count - 1, stub.Requests.IndexOf(post));

            Assert.Equal("Made", report.Name);
            Assert.Equal(EssType.MdxReport, report.Type);
            Assert.Same(cube, report.Cube);
            Assert.Equal(NamedQueryType.MDX, report.QueryType);

            // What the report holds is what the server answered, and not what was sent.
            Assert.Equal("SELECT 1", report.Mdx);
            Assert.Equal("The description", report.Description);
            Assert.Equal("a question", report.NaturalLanguageQuery);
            Assert.True(report.IsAiGenerated);
        }

        [Fact(DisplayName = "MdxReportTests - CreateMdxReportAsync_WithNoOptions_SendsOnlyTheMdx_AndSavesNoPreferences")]
        public async Task CreateMdxReportAsync_WithNoOptions_SendsOnlyTheMdx_AndSavesNoPreferences()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, Report("Made", description: null, nlq: null, preferences: false)) : null);

            var report = await (await GetCubeAsync(stub)).CreateMdxReportAsync("Made", "SELECT 1", cancellationToken: TestContext.Current.CancellationToken);

            var query = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["query"];

            Assert.Equal(new[] { "spec" }, query.Properties().Select(property => property.Name));
            Assert.Null(report.Description);
            Assert.Null(report.Preferences);
            Assert.False(report.IsAiGenerated);
        }

        [Fact(DisplayName = "MdxReportTests - CreateMdxReportAsync_WhenTheServerAnswersWithoutAName_GivesTheReportTheNameItWasMadeWith")]
        public async Task CreateMdxReportAsync_WhenTheServerAnswersWithoutAName_GivesTheReportTheNameItWasMadeWith()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, @"{""type"":""MDX"",""query"":{""spec"":""SELECT 1""}}") : null);

            Assert.Equal("Made", (await (await GetCubeAsync(stub)).CreateMdxReportAsync("Made", "SELECT 1", cancellationToken: TestContext.Current.CancellationToken)).Name);
        }

        [Fact(DisplayName = "MdxReportTests - CreateMdxReportAsync_GivenABlankNameOrBlankMdx_Throws_AndAsksTheServerNothing")]
        public async Task CreateMdxReportAsync_GivenABlankNameOrBlankMdx_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var (name, mdx) in new[] { (null, "SELECT 1"), ("", "SELECT 1"), (" ", "SELECT 1"), ("Made", null), ("Made", ""), ("Made", " \r\n") } )
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateMdxReportAsync(name, mdx, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "MdxReportTests - CreateMdxReportAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReportAndHoldsTheServersMessage")]
        public async Task CreateMdxReportAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReportAndHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Report 'Made' already exists."",""errorCode"":200001}") : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.CreateMdxReportAsync("Made", "SELECT 1", cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to create MDX report ""Made"" in cube ""Basic""", exception.Message);
            Assert.Contains("Report 'Made' already exists.", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        #endregion

        #region Read

        [Fact(DisplayName = "MdxReportTests - GetMdxReportAsync_GetsTheReportByItsEscapedName_AndGivesWhatTheServerHolds")]
        public async Task GetMdxReportAsync_GetsTheReportByItsEscapedName_AndGivesWhatTheServerHolds()
        {
            using var stub = Stub();

            var report = await (await GetCubeAsync(stub)).GetMdxReportAsync("a b%/c", TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_reports}/a b%/c HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal($"GET {_reports}/a%20b%25%2Fc HTTP/1.1", RawRequestLine(stub.Requests.Last()));

            Assert.Equal("a b%/c", report.Name);
            Assert.Equal("SELECT 1", report.Mdx);
            Assert.Equal("The description", report.Description);
            Assert.Equal("a question", report.NaturalLanguageQuery);
            Assert.True(report.IsAiGenerated);
            Assert.Equal(NamedQueryType.MDX, report.QueryType);
        }

        [Fact(DisplayName = "MdxReportTests - TheReportsPreferences_AreThoseTheServerKeeps_AndForTheOthersWhatANewQueryPreferencesHas")]
        public async Task TheReportsPreferences_AreThoseTheServerKeeps_AndForTheOthersWhatANewQueryPreferencesHas()
        {
            using var stub = Stub();

            var preferences = (await (await GetCubeAsync(stub)).GetMdxReportAsync("Existing", TestContext.Current.CancellationToken)).Preferences;

            Assert.True(preferences.Dataless);
            Assert.True(preferences.HideRestrictedData);
            Assert.True(preferences.CellAttributes);
            Assert.False(preferences.FormatString);
            Assert.True(preferences.FormatValues);
            Assert.True(preferences.MeaninglessCells);
            Assert.True(preferences.TextList);
            Assert.True(preferences.UrlDrillThrough);
            Assert.Equal("Long Names", preferences.AliasTable);
            Assert.Equal(EssQueryReport.ReportMemberIdentifier.UniqueName, preferences.MemberIdentifier);

            var others = new EssQueryPreferences();

            Assert.Equal(others.Axes, preferences.Axes);
            Assert.Equal(others.CaptureCellTypes, preferences.CaptureCellTypes);
            Assert.Equal(others.LockForUpdate, preferences.LockForUpdate);
            Assert.Equal(others.PrefixStringValuesForExcel, preferences.PrefixStringValuesForExcel);
            Assert.Equal(others.RelocateDimensionPropertyColumnsAndRows, preferences.RelocateDimensionPropertyColumnsAndRows);
        }

        [Fact(DisplayName = "MdxReportTests - GetMdxReportAsync_GivenABlankName_Throws_AndAsksTheServerNothing")]
        public async Task GetMdxReportAsync_GivenABlankName_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var name in new[] { null, "", " " } )
                await Assert.ThrowsAsync<ArgumentException>(() => cube.GetMdxReportAsync(name, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "MdxReportTests - GetMdxReportAsync_WhenTheServerHasNoReportOfTheName_ThrowsAnExceptionThatHoldsTheServersMessage")]
        public async Task GetMdxReportAsync_WhenTheServerHasNoReportOfTheName_ThrowsAnExceptionThatHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No query exists with this name""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetCubeAsync(stub)).GetMdxReportAsync("Nothing", TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get MDX report ""Nothing"" of cube ""Basic""", exception.Message);
            Assert.Contains("No query exists with this name", exception.Message);
        }

        [Fact(DisplayName = "MdxReportTests - GetMdxReportsAsync_ListsTheReports_WithWhatTheServerListsOfThem_AndNoDetails")]
        public async Task GetMdxReportsAsync_ListsTheReports_WithWhatTheServerListsOfThem_AndNoDetails()
        {
            using var stub = Stub();

            var requests = 0;
            var cube     = await GetCubeAsync(stub);

            requests = stub.Requests.Count;

            var reports = await cube.GetMdxReportsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"GET {_reports} HTTP/1.1" }, stub.Requests.Skip(requests).Select(RawRequestLine));

            Assert.Equal(new[] { "First", "Second" }, reports.Select(report => report.Name));
            Assert.All(reports, report => Assert.Same(cube, report.Cube));
            Assert.All(reports, report => Assert.Equal(EssType.MdxReport, report.Type));

            Assert.Equal(NamedQueryType.MDX, reports[0].QueryType);
            Assert.Equal("The first", reports[0].Description);
            Assert.False(reports[0].IsAiGenerated);

            Assert.Equal(NamedQueryType.DATASOURCE, reports[1].QueryType);
            Assert.Null(reports[1].Description);
            Assert.True(reports[1].IsAiGenerated);

            // The server lists no MDX, preferences or question.
            Assert.All(reports, report => Assert.Null(report.Mdx));
            Assert.All(reports, report => Assert.Null(report.Preferences));
            Assert.All(reports, report => Assert.Null(report.NaturalLanguageQuery));
        }

        [Fact(DisplayName = "MdxReportTests - GetMdxReportsAsync_WithDetails_ReadsEachReportAfterTheList")]
        public async Task GetMdxReportsAsync_WithDetails_ReadsEachReportAfterTheList()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;
            var reports  = await cube.GetMdxReportsAsync(getDetails: true, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"GET {_reports} HTTP/1.1", $"GET {_reports}/First HTTP/1.1", $"GET {_reports}/Second HTTP/1.1" }, stub.Requests.Skip(requests).Select(RawRequestLine));
            Assert.All(reports, report => Assert.Equal("SELECT 1", report.Mdx));
            Assert.All(reports, report => Assert.NotNull(report.Preferences));
        }

        [Fact(DisplayName = "MdxReportTests - GetMdxReportsAsync_WhenTheServerListsNone_GivesAnEmptyList")]
        public async Task GetMdxReportsAsync_WhenTheServerListsNone_GivesAnEmptyList()
        {
            foreach ( var answer in new[] { @"{""items"":[]}", "{}", @"{""items"":[null]}" } )
            {
                using var stub = Stub(refuse: line => line == $"GET {_reports} HTTP/1.1" ? (HttpStatusCode.OK, answer) : null);

                Assert.Empty(await (await GetCubeAsync(stub)).GetMdxReportsAsync(cancellationToken: TestContext.Current.CancellationToken));
            }
        }

        [Fact(DisplayName = "MdxReportTests - GetDetailsAsync_ReadsTheReport_AndTakesWhatTheServerHoldsNow")]
        public async Task GetDetailsAsync_ReadsTheReport_AndTakesWhatTheServerHoldsNow()
        {
            var changed = false;

            using var stub = Stub(refuse: line => changed && line.StartsWith($"GET {_reports}/First ") ? (HttpStatusCode.OK, Report("First", spec: "SELECT 2", description: "Changed", nlq: null)) : null);

            var report = (await (await GetCubeAsync(stub)).GetMdxReportsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            Assert.True(!changed && report.Mdx is null);

            changed = true;

            await report.GetDetailsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("SELECT 2", report.Mdx);
            Assert.Equal("Changed", report.Description);
            Assert.False(report.IsAiGenerated);
            Assert.Equal("First", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - GetDetailsAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport")]
        public async Task GetDetailsAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && line.StartsWith($"GET {_reports}/First ") ? (HttpStatusCode.BadRequest, _refusal) : null);

            var report = (await (await GetCubeAsync(stub)).GetMdxReportsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            refusing = true;

            var exception = await Assert.ThrowsAsync<Exception>(() => report.GetDetailsAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get the details of MDX report ""First"" of cube ""Basic""", exception.Message);
            Assert.Contains("nope", exception.Message);
        }

        #endregion

        #region Change, Rename And Delete

        [Fact(DisplayName = "MdxReportTests - UpdateAsync_PutsTheWholeReportByItsName_AndTakesTheReportTheServerAnswers")]
        public async Task UpdateAsync_PutsTheWholeReportByItsName_AndTakesTheReportTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, Report("Existing", spec: "SELECT 2", description: "New", nlq: null, preferences: false)) : null);

            var report = await GetExistingAsync(stub);

            await report.UpdateAsync("SELECT 2", new EssMdxReportOptions { Description = "New" }, TestContext.Current.CancellationToken);

            var put = stub.Requests.Single(request => request.StartsWith("PUT "));

            Assert.Equal($"PUT {_reports}/Existing HTTP/1.1", RequestLine(put));

            // The report is sent as the whole of what it is to hold: what the options leave out is not sent, so the server clears it. The name and the type are the path's and the server's.
            var body = JObject.Parse(Body(put));

            Assert.Equal(new[] { "description", "spec" }, body.Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("SELECT 2", (string)body["spec"]);
            Assert.Equal("New", (string)body["description"]);

            Assert.Equal("Existing", report.Name);
            Assert.Equal("SELECT 2", report.Mdx);
            Assert.Equal("New", report.Description);
            Assert.Null(report.NaturalLanguageQuery);
            Assert.Null(report.Preferences);
            Assert.False(report.IsAiGenerated);
        }

        [Fact(DisplayName = "MdxReportTests - UpdateAsync_GivenBlankMdx_Throws_AndAsksTheServerNothing")]
        public async Task UpdateAsync_GivenBlankMdx_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var report   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var mdx in new[] { null, "", " \t" } )
                await Assert.ThrowsAsync<ArgumentException>(() => report.UpdateAsync(mdx, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "MdxReportTests - UpdateAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport_AndLeavesTheReportAsItWas")]
        public async Task UpdateAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport_AndLeavesTheReportAsItWas()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No query exists with this name""}") : null);

            var report    = await GetExistingAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => report.UpdateAsync("SELECT 2", cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to update MDX report ""Existing"" of cube ""Basic""", exception.Message);
            Assert.Contains("No query exists with this name", exception.Message);
            Assert.Equal("SELECT 1", report.Mdx);
        }

        [Fact(DisplayName = "MdxReportTests - RenameAsync_SendsTheNamesAsQueryValues_ThenReadsTheReportBackByTheNewName")]
        public async Task RenameAsync_SendsTheNamesAsQueryValues_ThenReadsTheReportBackByTheNewName()
        {
            using var stub = Stub();

            var report   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            await report.RenameAsync("R&D = 1%", TestContext.Current.CancellationToken);

            var sent = stub.Requests.Skip(requests).ToList();

            Assert.Equal(2, sent.Count);

            var put = RawRequestLine(sent[0]);

            Assert.StartsWith($"PUT {_reports}/rename?", put);

            // Each name is one value of the query, whatever characters it has.
            var query = put.Substring(put.IndexOf('?') + 1, put.LastIndexOf(" HTTP/", StringComparison.Ordinal) - put.IndexOf('?') - 1).Split('&').Select(pair => pair.Split('=')).ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));

            Assert.Equal(new[] { "dest", "source" }, query.Keys.Order(StringComparer.Ordinal));
            Assert.Equal("Existing", query["source"]);
            Assert.Equal("R&D = 1%", query["dest"]);

            Assert.Equal($"GET {_reports}/R&D = 1% HTTP/1.1", RequestLine(sent[1]));
            Assert.Equal("R&D = 1%", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - RenameAsync_GivenABlankName_Throws_AndAsksTheServerNothing")]
        public async Task RenameAsync_GivenABlankName_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var report   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var name in new[] { null, "", " ", "\t\r\n" } )
                await Assert.ThrowsAsync<ArgumentException>(() => report.RenameAsync(name, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("Existing", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - RenameAsync_WhenTheServerAnswersAndHasNoReportOfTheNewName_Throws_AndLeavesTheNameAsItWas")]
        public async Task RenameAsync_WhenTheServerAnswersAndHasNoReportOfTheNewName_Throws_AndLeavesTheNameAsItWas()
        {
            // The server answers the rename of a report that it does not have as done, and changes nothing.
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/Renamed ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No query exists with this name""}") : null);

            var report    = await GetExistingAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => report.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.Contains(@"The server answered the rename of MDX report ""Existing"" of cube ""Basic"" to ""Renamed"", but it has no report of the new name", exception.Message);
            Assert.Contains("No query exists with this name", exception.Message);
            Assert.Equal("Existing", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - RenameAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport_AndDoesNotReadBack")]
        public async Task RenameAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport_AndDoesNotReadBack()
        {
            using var stub = Stub(refuse: line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""DUPLICATE.QUERY.EXISTS"",""errorCode"":200003}") : null);

            var report   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<Exception>(() => report.RenameAsync("EXISTING", TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to rename MDX report ""Existing"" of cube ""Basic"" to ""EXISTING""", exception.Message);
            Assert.Contains("DUPLICATE.QUERY.EXISTS", exception.Message);
            Assert.Single(stub.Requests.Skip(requests));
            Assert.Equal("Existing", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - DeleteAsync_DeletesTheReportByItsName")]
        public async Task DeleteAsync_DeletesTheReportByItsName()
        {
            using var stub = Stub();

            var report = await GetExistingAsync(stub);

            await report.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"DELETE {_reports}/Existing HTTP/1.1", RequestLine(stub.Requests.Last()));
        }

        [Fact(DisplayName = "MdxReportTests - DeleteAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport")]
        public async Task DeleteAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReport()
        {
            using var stub = Stub(refuse: line => line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""User does not have permission to perform this operation""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetExistingAsync(stub)).DeleteAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to delete MDX report ""Existing"" of cube ""Basic""", exception.Message);
            Assert.Contains("User does not have permission to perform this operation", exception.Message);
        }

        #endregion

        #region Run

        [Fact(DisplayName = "MdxReportTests - GetReportAsync_RunsTheReportByName_AcceptingTheMediaTypesTheServerAnswersWith_AndLaysTheAnswerOutAsAReport")]
        public async Task GetReportAsync_RunsTheReportByName_AcceptingTheMediaTypesTheServerAnswersWith_AndLaysTheAnswerOutAsAReport()
        {
            using var stub = Stub();

            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            var answer = await report.GetReportAsync(cancellationToken: TestContext.Current.CancellationToken);
            var get    = stub.Requests.Last();

            // The server answers a request that does not accept the octet stream with HTTP 406, and one that accepts only JSON as well.
            Assert.Equal($"GET {_run}/Existing HTTP/1.1", RawRequestLine(get));
            Assert.Contains("application/octet-stream", get);
            Assert.Contains("text/html", get);
            Assert.Contains("application/json;charset=UTF-8", get);

            Assert.Equal(new[] { "Product" }, answer.Metadata.RowDimensionMembers);
            Assert.Equal(new[] { "Measures" }, answer.Metadata.ColumnDimensionMembers);

            // The page row, with the point of view of the page dimension, comes first, then the column headings, then a row for each member of the rows.
            Assert.Equal(4, answer.Data.GetLength(0));
            Assert.Equal("Qtr1", answer.Data[0, 1]);
            Assert.Equal("Sales", answer.Data[1, 1]);
            Assert.Equal("Colas", answer.Data[2, 0]);
            Assert.Equal("100", answer.Data[2, 1]);
            Assert.Equal("Root Beer", answer.Data[3, 0]);
            Assert.Equal("50", answer.Data[3, 2]);
        }

        [Fact(DisplayName = "MdxReportTests - GetReportAsync_SendsTheAliasTableOnlyWhenItIsGivenOneThatIsNotBlank")]
        public async Task GetReportAsync_SendsTheAliasTableOnlyWhenItIsGivenOneThatIsNotBlank()
        {
            using var stub = Stub();

            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            await report.GetReportAsync(null, null, TestContext.Current.CancellationToken);
            await report.GetReportAsync(" ", null, TestContext.Current.CancellationToken);
            await report.GetReportAsync("Long Names", null, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"GET {_run}/Existing HTTP/1.1", $"GET {_run}/Existing HTTP/1.1", $"GET {_run}/Existing?aliasTable=Long%20Names HTTP/1.1" },
                         stub.Requests.TakeLast(3).Select(RawRequestLine));
        }

        [Fact(DisplayName = "MdxReportTests - GetReportAsync_GivenPreferences_LaysTheAnswerOutAsTheyAsk")]
        public async Task GetReportAsync_GivenPreferences_LaysTheAnswerOutAsTheyAsk()
        {
            using var stub = Stub();

            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            var all  = await report.GetReportAsync(cancellationToken: TestContext.Current.CancellationToken);
            var rows = await report.GetReportAsync(preferences: new EssQueryPreferences { Axes = EssQueryReport.ReportAxes.Rows }, cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(rows.Data.GetLength(0) < all.Data.GetLength(0) || rows.Data.GetLength(1) < all.Data.GetLength(1));
        }

        [Fact(DisplayName = "MdxReportTests - GetReportAsync_WhenTheServerAnswersWithAnErrorMessageAndNoReport_ThrowsItsMessage")]
        public async Task GetReportAsync_WhenTheServerAnswersWithAnErrorMessageAndNoReport_ThrowsItsMessage()
        {
            // The answer is streamed, so a failure can come after the status of the request.
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_run}/") ? (HttpStatusCode.OK, @"{ ""errorMessage"" : ""Unknown Member nonsense used in query"", ""errorCode"" : 1260046 }") : null);

            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            var exception = await Assert.ThrowsAsync<Exception>(() => report.GetReportAsync(cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to run MDX report ""Existing"" of cube ""Basic""", exception.Message);
            Assert.Contains("Unknown Member nonsense used in query", exception.Message);
        }

        [Fact(DisplayName = "MdxReportTests - GetReportAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReportAndHoldsTheServersMessage")]
        public async Task GetReportAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheReportAndHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_run}/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""The cube name Other does not match with current application/database"",""errorCode"":1260060}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(async () => await (await GetExistingAsync(stub)).GetReportAsync(cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to run MDX report ""Existing"" of cube ""Basic""", exception.Message);
            Assert.Contains("The cube name Other does not match with current application/database", exception.Message);
        }

        #endregion

        #region Cancellation And Synchronous Members

        [Fact(DisplayName = "MdxReportTests - EveryAsynchronousMember_GivenACancelledToken_ThrowsTheCancellation_NotAWrappedException_AndAsksTheServerNothing")]
        public async Task EveryAsynchronousMember_GivenACancelledToken_ThrowsTheCancellation_NotAWrappedException_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var report   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;
            var ct       = new CancellationToken(canceled: true);

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateMdxReportAsync("Made", "SELECT 1", cancellationToken: ct),
                () => cube.GetMdxReportAsync("Existing", ct),
                () => cube.GetMdxReportsAsync(cancellationToken: ct),
                () => report.GetDetailsAsync(ct),
                () => report.UpdateAsync("SELECT 2", cancellationToken: ct),
                () => report.RenameAsync("Renamed", ct),
                () => report.DeleteAsync(ct),
                () => report.GetReportAsync(cancellationToken: ct)
            } )
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(call);
            }

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "MdxReportTests - TheRename_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack")]
        public async Task TheRename_WhenCancelledWhileItsRequestIsBeingSent_ThrowsTheCancellation_AndDoesNotReadBack()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith("PUT ") )
                    cancelled.Cancel();

                return null;
            });

            var report   = await GetExistingAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => report.RenameAsync("Renamed", cancelled.Token));

            Assert.DoesNotContain(stub.Requests.Skip(requests), request => request.StartsWith("GET "));
        }

        [Fact(DisplayName = "MdxReportTests - TheRename_WhenCancelledWhileTheReportIsBeingReadBack_ThrowsTheCancellation_NotAWrappedException")]
        public async Task TheRename_WhenCancelledWhileTheReportIsBeingReadBack_ThrowsTheCancellation_NotAWrappedException()
        {
            using var cancelled = new CancellationTokenSource();

            using var stub = Stub(refuse: line =>
            {
                if ( line.StartsWith($"GET {_reports}/Renamed ") )
                    cancelled.Cancel();

                return null;
            });

            var report = await GetExistingAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => report.RenameAsync("Renamed", cancelled.Token));
        }

        [Fact(DisplayName = "MdxReportTests - TheSynchronousMembers_SendTheArgumentsTheAsynchronousOnesSend_WithoutNeedingTheContextOfTheCaller")]
        public async Task TheSynchronousMembers_SendTheArgumentsTheAsynchronousOnesSend_WithoutNeedingTheContextOfTheCaller()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal("Made", cube.CreateMdxReport("Made", "SELECT 1", new EssMdxReportOptions { Description = "d" }).Name);
                Assert.Equal("Existing", cube.GetMdxReport("Existing").Name);
                Assert.Equal(2, cube.GetMdxReports().Count);
                Assert.Equal(2, cube.GetMdxReports(getDetails: true).Count);
                report.GetDetails();
                report.Update("SELECT 2");
                report.Rename("Renamed");
                Assert.NotNull(report.GetReport("Long Names"));
                report.Delete();
            });

            Assert.Equal("Renamed", report.Name);
            Assert.Contains(stub.Requests, request => RawRequestLine(request) == $"GET {_run}/Renamed?aliasTable=Long%20Names HTTP/1.1");
            Assert.Contains(stub.Requests, request => RawRequestLine(request) == $"DELETE {_reports}/Renamed HTTP/1.1");
        }

        [Fact(DisplayName = "MdxReportTests - ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberTheServerRefuses_ThrowsTheException_NotAnAggregateOfIt()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && (line.Contains("/queries") || line.Contains("/mdx/")) ? (HttpStatusCode.BadRequest, _refusal) : null);

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            refusing = true;

            await BlockedContext.RunAsync(() =>
            {
                foreach ( var call in new Action[] { () => cube.CreateMdxReport("Made", "SELECT 1"), () => cube.GetMdxReport("Existing"), () => cube.GetMdxReports(), () => report.GetDetails(),
                                                     () => report.Update("SELECT 2"), () => report.Rename("Renamed"), () => report.Delete(), () => report.GetReport() } )
                    Assert.Equal(typeof(Exception), Assert.ThrowsAny<Exception>(call).GetType());
            });
        }

        [Fact(DisplayName = "MdxReportTests - ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt")]
        public async Task ASynchronousMemberGivenBadArguments_ThrowsTheArgumentException_NotAnAggregateOfIt()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            await BlockedContext.RunAsync(() =>
            {
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => cube.CreateMdxReport(" ", "SELECT 1")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => cube.CreateMdxReport("Made", "")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => cube.GetMdxReport("")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => report.Update(" ")).GetType());
                Assert.Equal(typeof(ArgumentException), Assert.ThrowsAny<Exception>(() => report.Rename("")).GetType());
            });
        }

        #endregion

        #region Preferences, And Answers That Are Not Whole

        private static readonly string[] _preferenceKeys = { "dataless", "hideRestrictedData", "cellAttributes", "formatString", "formatValues", "meaninglessCells", "textList", "urlDrillThrough" };

        /// <summary>
        /// What a new set of preferences has for each of the preferences that the server keeps, by the name that the server has for it.
        /// </summary>
        private static readonly Dictionary<string, bool> _preferenceDefaults = new Dictionary<string, bool>
        {
            ["dataless"] = false, ["hideRestrictedData"] = false, ["cellAttributes"] = false, ["formatString"] = true, ["formatValues"] = false, ["meaninglessCells"] = false,
            ["textList"] = false, ["urlDrillThrough"] = false
        };

        private static bool Preference( EssQueryPreferences preferences, string key ) => key switch
        {
            "dataless"           => preferences.Dataless,
            "hideRestrictedData" => preferences.HideRestrictedData,
            "cellAttributes"     => preferences.CellAttributes,
            "formatString"       => preferences.FormatString,
            "formatValues"       => preferences.FormatValues,
            "meaninglessCells"   => preferences.MeaninglessCells,
            "textList"           => preferences.TextList,
            "urlDrillThrough"    => preferences.UrlDrillThrough,
            _                    => throw new ArgumentOutOfRangeException(nameof(key))
        };

        private static void Flip( EssQueryPreferences preferences, string key )
        {
            switch ( key )
            {
                case "dataless":           preferences.Dataless           = !preferences.Dataless;           break;
                case "hideRestrictedData": preferences.HideRestrictedData = !preferences.HideRestrictedData; break;
                case "cellAttributes":     preferences.CellAttributes     = !preferences.CellAttributes;     break;
                case "formatString":       preferences.FormatString       = !preferences.FormatString;       break;
                case "formatValues":       preferences.FormatValues       = !preferences.FormatValues;       break;
                case "meaninglessCells":   preferences.MeaninglessCells   = !preferences.MeaninglessCells;   break;
                case "textList":           preferences.TextList           = !preferences.TextList;           break;
                case "urlDrillThrough":    preferences.UrlDrillThrough    = !preferences.UrlDrillThrough;    break;
                default:                   throw new ArgumentOutOfRangeException(nameof(key));
            }
        }

        [Fact(DisplayName = "MdxReportTests - EachPreferenceOfAReport_IsSentAsItself_AndReadAsTheServerHasIt")]
        public async Task EachPreferenceOfAReport_IsSentAsItself_AndReadAsTheServerHasIt()
        {
            foreach ( var key in _preferenceKeys )
            {
                // What the server answers a read with, which is each preference as a new set of preferences has it but the one that the test changes.
                var served = new JObject();

                foreach ( var pair in _preferenceDefaults )
                    served[pair.Key] = key == pair.Key ? !pair.Value : pair.Value;

                using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/Existing ") ? (HttpStatusCode.OK, Report("Existing", saved: served)) : null);

                var cube        = await GetCubeAsync(stub);
                var preferences = new EssQueryPreferences();

                Flip(preferences, key);

                await cube.CreateMdxReportAsync("Made", "SELECT 1", new EssMdxReportOptions { Preferences = preferences }, TestContext.Current.CancellationToken);

                var sent = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["query"]["preferences"];

                foreach ( var pair in _preferenceDefaults )
                    Assert.True(key == pair.Key ? !pair.Value == (bool)sent[pair.Key] : pair.Value == (bool)sent[pair.Key], $"{pair.Key} was sent as {sent[pair.Key]} when {key} was changed.");

                var read = (await cube.GetMdxReportAsync("Existing", TestContext.Current.CancellationToken)).Preferences;

                foreach ( var pair in _preferenceDefaults )
                    Assert.True(key == pair.Key ? !pair.Value == Preference(read, pair.Key) : pair.Value == Preference(read, pair.Key), $"{pair.Key} was read as {Preference(read, pair.Key)} when {key} was changed.");
            }
        }

        [Fact(DisplayName = "MdxReportTests - TheMemberIdentifierAndTheAliasTable_AreSentAndReadAsTheServerNamesThem")]
        public async Task TheMemberIdentifierAndTheAliasTable_AreSentAndReadAsTheServerNamesThem()
        {
            foreach ( var (identifier, name) in new[] { (EssQueryReport.ReportMemberIdentifier.Name, "NAME"), (EssQueryReport.ReportMemberIdentifier.Alias, "ALIAS"), (EssQueryReport.ReportMemberIdentifier.UniqueName, "UNIQUE_NAME") } )
            {
                var served = new JObject { ["memberIdentifierType"] = name, ["aliasTableName"] = "" };

                using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/Existing ") ? (HttpStatusCode.OK, Report("Existing", saved: served)) : null);

                var cube = await GetCubeAsync(stub);

                await cube.CreateMdxReportAsync("Made", "SELECT 1", new EssMdxReportOptions { Preferences = new EssQueryPreferences { MemberIdentifier = identifier, AliasTable = "Long Names" } }, TestContext.Current.CancellationToken);

                var sent = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["query"]["preferences"];

                Assert.Equal(name, (string)sent["memberIdentifierType"]);
                Assert.Equal("Long Names", (string)sent["aliasTableName"]);

                // The server answers an alias table that is empty for a report that was saved with none, which is the alias table of a new set of preferences.
                var read = (await cube.GetMdxReportAsync("Existing", TestContext.Current.CancellationToken)).Preferences;

                Assert.Equal(identifier, read.MemberIdentifier);
                Assert.Equal("Default", read.AliasTable);
            }
        }

        [Fact(DisplayName = "MdxReportTests - AReportTheServerAnswersWithoutAKind_HasTheKindUnknown")]
        public async Task AReportTheServerAnswersWithoutAKind_HasTheKindUnknown()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/Existing ") ? (HttpStatusCode.OK, Report("Existing", type: null)) : null);

            Assert.Equal(NamedQueryType.Unknown, (await (await GetCubeAsync(stub)).GetMdxReportAsync("Existing", TestContext.Current.CancellationToken)).QueryType);
        }

        [Fact(DisplayName = "MdxReportTests - WhenTheAnswerToASaveOrAChangeLeavesOutWhatWasSent_TheReportHasWhatWasSent")]
        public async Task WhenTheAnswerToASaveOrAChangeLeavesOutWhatWasSent_TheReportHasWhatWasSent()
        {
            var answer = @"{""name"":""Made""}";

            using var stub = Stub(refuse: line => line.StartsWith("POST ") || line.StartsWith("PUT ") ? (HttpStatusCode.OK, answer) : null);

            var cube = await GetCubeAsync(stub);
            var made = await cube.CreateMdxReportAsync("Made", "SELECT 1", new EssMdxReportOptions { Description = "Sent" }, TestContext.Current.CancellationToken);

            Assert.Equal(NamedQueryType.MDX, made.QueryType);
            Assert.Equal("SELECT 1", made.Mdx);
            Assert.Equal("Sent", made.Description);

            // A change takes the whole of the report, so a report that the server answers with a name and no query has the query that it was given, and keeps its kind.
            var report = await cube.GetMdxReportAsync("Existing", TestContext.Current.CancellationToken);

            answer = "{}";

            await report.UpdateAsync("SELECT 2", new EssMdxReportOptions { Description = "Changed" }, TestContext.Current.CancellationToken);

            Assert.Equal("Existing", report.Name);
            Assert.Equal(NamedQueryType.MDX, report.QueryType);
            Assert.Equal("SELECT 2", report.Mdx);
            Assert.Equal("Changed", report.Description);

            answer = @"{""name"":""Existing"",""query"":{""spec"":""SELECT 3""}}";

            await report.UpdateAsync("SELECT 3", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(NamedQueryType.MDX, report.QueryType);
            Assert.Equal("SELECT 3", report.Mdx);
            Assert.Null(report.Description);
        }

        [Fact(DisplayName = "MdxReportTests - TheServersFlagOfAListedReport_IsTheAnswerUntilTheReportIsReadChangedOrRenamed_AndThenTheQuestionIs")]
        public async Task TheServersFlagOfAListedReport_IsTheAnswerUntilTheReportIsReadChangedOrRenamed_AndThenTheQuestionIs()
        {
            // The server answers each with a report that has no question, which is not AI generated.
            using var stub = Stub(refuse: line =>
                line.StartsWith($"GET {_reports}/Second ") || line.StartsWith($"GET {_reports}/Renamed ") || line.StartsWith($"PUT {_reports}/Second ") ? (HttpStatusCode.OK, Report(line.Contains("Renamed") ? "Renamed" : "Second", nlq: null)) : null);

            var cube = await GetCubeAsync(stub);

            foreach ( var change in new Func<IEssMdxReport, Task>[]
            {
                report => report.GetDetailsAsync(TestContext.Current.CancellationToken),
                report => report.UpdateAsync("SELECT 2", cancellationToken: TestContext.Current.CancellationToken),
                report => report.RenameAsync("Renamed", TestContext.Current.CancellationToken)
            } )
            {
                var listed = (await cube.GetMdxReportsAsync(cancellationToken: TestContext.Current.CancellationToken)).Single(report => report.Name == "Second");

                Assert.True(listed.IsAiGenerated);

                await change(listed);

                Assert.False(listed.IsAiGenerated);
            }
        }

        [Fact(DisplayName = "MdxReportTests - TheRename_WhenTheServerFailsReadingTheReportByItsNewName_SaysItDoesNotKnowIfItWasRenamed_AndTheReportKeepsItsName")]
        public async Task TheRename_WhenTheServerFailsReadingTheReportByItsNewName_SaysItDoesNotKnowIfItWasRenamed_AndTheReportKeepsItsName()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/Renamed ") ? (HttpStatusCode.InternalServerError, @"{""errorMessage"":""boom""}") : null);

            var report    = await GetExistingAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => report.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.StartsWith("The server answered the rename", exception.Message);
            Assert.Contains("whether it was renamed is not known", exception.Message);
            Assert.DoesNotContain("has no report of the new name", exception.Message);
            Assert.Contains("500 (InternalServerError)", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Equal("Existing", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - GetReportAsync_WhenTheAnswerHasAnErrorMessage_ThrowsItWhateverElseItHolds_AndWhenItHasNoMetadata_ThrowsThat")]
        public async Task GetReportAsync_WhenTheAnswerHasAnErrorMessage_ThrowsItWhateverElseItHolds_AndWhenItHasNoMetadata_ThrowsThat()
        {
            var answer = string.Empty;

            using var stub = Stub(refuse: line => line.StartsWith($"GET {_run}/") ? (HttpStatusCode.OK, answer) : null);

            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            foreach ( var (body, message) in new[]
            {
                (@"{ ""metadata"" : {""column"" : [""Measures""],""row"" : [""Product""]}, ""errorMessage"" : ""boom"", ""data"" : [] }", "boom"),
                (@"{ ""metadata"" : null, ""errorMessage"" : ""boom"" }", "boom"),
                (@"{ ""errorMessage"" : ""boom"" }", "boom"),
                (@"{ ""metadata"" : null }", "Unable to capture result metadata."),
                (@"{ ""data"" : [] }", "Unable to capture result metadata."),
                ("null", "Received an empty or invalid response."),
                ("[]", "Received an empty or invalid response.")
            } )
            {
                answer = body;

                var exception = await Assert.ThrowsAsync<Exception>(() => report.GetReportAsync(cancellationToken: TestContext.Current.CancellationToken));

                Assert.Contains(@"Unable to run MDX report ""Existing"" of cube ""Basic""", exception.Message);
                Assert.Contains(message, exception.Message);
            }
        }

        [Fact(DisplayName = "MdxReportTests - WhenTheServerAnswersAMemberWithNothing_TheMemberThrows_AsItHasNoReport")]
        public async Task WhenTheServerAnswersAMemberWithNothing_TheMemberThrows_AsItHasNoReport()
        {
            var empty = false;

            using var stub = Stub(refuse: line => empty && (line.StartsWith("POST ") || line.StartsWith("PUT ") || line.StartsWith($"GET {_reports}/")) ? (HttpStatusCode.OK, "null") : null);

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            empty = true;

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateMdxReportAsync("Made", "SELECT 1", cancellationToken: TestContext.Current.CancellationToken),
                () => cube.GetMdxReportAsync("Existing", TestContext.Current.CancellationToken),
                () => report.GetDetailsAsync(TestContext.Current.CancellationToken),
                () => report.UpdateAsync("SELECT 2", cancellationToken: TestContext.Current.CancellationToken)
            } )
                Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(call)).Message);
        }

        [Fact(DisplayName = "MdxReportTests - TheNamesOfReports_AreSentAsTheyAre_WithTheSpacesAtTheirEnds")]
        public async Task TheNamesOfReports_AreSentAsTheyAre_WithTheSpacesAtTheirEnds()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            var requests = stub.Requests.Count;

            await cube.CreateMdxReportAsync(" padded ", "SELECT 1", cancellationToken: TestContext.Current.CancellationToken);
            await cube.GetMdxReportAsync(" padded ", TestContext.Current.CancellationToken);
            await report.RenameAsync(" padded ", TestContext.Current.CancellationToken);

            var sent = stub.Requests.Skip(requests).ToList();

            Assert.Equal(" padded ", (string)JObject.Parse(Body(sent[0]))["name"]);
            Assert.Equal($"GET {_reports}/%20padded%20 HTTP/1.1", RawRequestLine(sent[1]));
            Assert.Equal($"PUT {_reports}/rename?source=Existing&dest=%20padded%20 HTTP/1.1", RawRequestLine(sent[2]));
            Assert.Equal($"GET {_reports}/%20padded%20 HTTP/1.1", RawRequestLine(sent[3]));
            Assert.Equal(" padded ", report.Name);
        }

        [Fact(DisplayName = "MdxReportTests - GetMdxReportsAsync_WithDetails_WhenTheServerRefusesTheDetailsOfOne_ThrowsAnExceptionThatHoldsBothMessages")]
        public async Task GetMdxReportsAsync_WithDetails_WhenTheServerRefusesTheDetailsOfOne_ThrowsAnExceptionThatHoldsBothMessages()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_reports}/Second ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No query exists with this name""}") : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.GetMdxReportsAsync(getDetails: true, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the MDX reports of cube ""Basic"".", exception.Message);
            Assert.Contains(@"Unable to get the details of MDX report ""Second"" of cube ""Basic"".", exception.Message);
            Assert.Contains("No query exists with this name", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "MdxReportTests - EveryAsynchronousMemberTheServerRefuses_ThrowsAnExceptionThatNamesWhatItWasAskedAndHoldsTheServersException")]
        public async Task EveryAsynchronousMemberTheServerRefuses_ThrowsAnExceptionThatNamesWhatItWasAskedAndHoldsTheServersException()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && (line.Contains("/queries") || line.Contains("/mdx/")) ? (HttpStatusCode.BadRequest, _refusal) : null);

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            refusing = true;

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateMdxReportAsync("Made", "SELECT 1", cancellationToken: TestContext.Current.CancellationToken),
                () => cube.GetMdxReportAsync("Existing", TestContext.Current.CancellationToken),
                () => cube.GetMdxReportsAsync(cancellationToken: TestContext.Current.CancellationToken),
                () => report.GetDetailsAsync(TestContext.Current.CancellationToken),
                () => report.UpdateAsync("SELECT 2", cancellationToken: TestContext.Current.CancellationToken),
                () => report.RenameAsync("Renamed", TestContext.Current.CancellationToken),
                () => report.DeleteAsync(TestContext.Current.CancellationToken),
                () => report.GetReportAsync(cancellationToken: TestContext.Current.CancellationToken)
            } )
            {
                var exception = await Assert.ThrowsAsync<Exception>(call);

                Assert.StartsWith("Unable to ", exception.Message);
                Assert.Contains("nope", exception.Message);
                Assert.NotNull(exception.InnerException);
            }
        }

        [Fact(DisplayName = "MdxReportTests - TheSynchronousMembers_SendTheOptionsTheFlagsAndThePreferencesTheAsynchronousOnesSend")]
        public async Task TheSynchronousMembers_SendTheOptionsTheFlagsAndThePreferencesTheAsynchronousOnesSend()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var report = await GetExistingAsync(stub);

            stub.ContentType = "application/octet-stream";

            var requests = stub.Requests.Count;
            var layout   = new EssQueryPreferences { Axes = EssQueryReport.ReportAxes.Rows };
            var expected = await report.GetReportAsync(preferences: layout, cancellationToken: TestContext.Current.CancellationToken);
            var all      = await report.GetReportAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotEqual(all.Data.GetLength(0) * all.Data.GetLength(1), expected.Data.GetLength(0) * expected.Data.GetLength(1));

            EssQueryReport run = null;

            await BlockedContext.RunAsync(() =>
            {
                cube.CreateMdxReport("Made", "SELECT 1", new EssMdxReportOptions { Description = "Sent", NaturalLanguageQuery = "Asked", Preferences = new EssQueryPreferences { Dataless = true } });
                report.Update("SELECT 2", new EssMdxReportOptions { Description = "Changed", NaturalLanguageQuery = "Asked again" });
                cube.GetMdxReports(getDetails: true);
                run = report.GetReport(preferences: layout);
            });

            Assert.Equal(expected.Data.GetLength(0) * expected.Data.GetLength(1), run.Data.GetLength(0) * run.Data.GetLength(1));

            var sent = stub.Requests.Skip(requests + 2).ToList();

            var post = JObject.Parse(Body(sent.Single(request => request.StartsWith("POST "))))["query"];

            Assert.Equal("Sent", (string)post["description"]);
            Assert.Equal("Asked", (string)post["nlq"]);
            Assert.True((bool)post["preferences"]["dataless"]);

            var put = JObject.Parse(Body(sent.Single(request => request.StartsWith("PUT "))));

            Assert.Equal("SELECT 2", (string)put["spec"]);
            Assert.Equal("Changed", (string)put["description"]);
            Assert.Equal("Asked again", (string)put["nlq"]);

            // The list is followed by the details of each report of it.
            Assert.Contains(sent.Select(RawRequestLine), line => line == $"GET {_reports}/First HTTP/1.1");
            Assert.Contains(sent.Select(RawRequestLine), line => line == $"GET {_reports}/Second HTTP/1.1");
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gives a report as the server answers it for the report by its name, for a save and for a change.
        /// </summary>
        /// <param name="name">The name of the report.</param>
        /// <param name="spec">The MDX.</param>
        /// <param name="description">The description, or null for none.</param>
        /// <param name="nlq">The question in natural language, or null for none.</param>
        /// <param name="preferences">Whether the report has the preferences that the server keeps, all of them different from a new set of preferences.</param>
        /// <param name="type">The kind of the report, as the server writes it.</param>
        /// <param name="saved">The preferences that the report holds, instead of those that <paramref name="preferences"/> asks for.</param>
        private static string Report( string name, string spec = "SELECT 1", string description = "The description", string nlq = "a question", bool preferences = true, string type = "MDX", JObject saved = null )
        {
            var query = new JObject { ["spec"] = spec };

            if ( description is not null )
                query["description"] = description;

            if ( nlq is not null )
                query["nlq"] = nlq;

            if ( saved is not null )
                query["preferences"] = saved;
            else if ( preferences )
                query["preferences"] = new JObject
                {
                    ["dataless"] = true, ["hideRestrictedData"] = true, ["cellAttributes"] = true, ["formatString"] = false, ["formatValues"] = true, ["meaninglessCells"] = true,
                    ["textList"] = true, ["urlDrillThrough"] = true, ["memberIdentifierType"] = "UNIQUE_NAME", ["aliasTableName"] = "Long Names"
                };

            var report = new JObject { ["name"] = name, ["query"] = query };

            if ( type is not null )
                report["type"] = type;

            return report.ToString();
        }

        /// <summary>
        /// Gets a server for the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static IEssServer GetServer( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        /// <summary>
        /// Gets the cube Basic of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await (await GetServer(stub).GetApplicationAsync("Sample", TestContext.Current.CancellationToken)).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the report Existing of the cube from the stub, with its details.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssMdxReport> GetExistingAsync( LoopbackEssbaseStub stub ) =>
            await (await GetCubeAsync(stub)).GetMdxReportAsync("Existing", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the request line of a request with the path as the server reads it, which is not as it was written to the wire.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RequestLine( string request ) => Uri.UnescapeDataString(RawRequestLine(request));

        /// <summary>
        /// Returns the request line of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string RawRequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Returns the body of a request as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Starts a stub that answers as the server does for the application Sample and its cube Basic, for the reports of the cube, which are First and Second in the
        /// order that the server lists them, and for the report of any name that it is asked for, and answers what the function gives it a different answer for.
        /// </summary>
        /// <param name="refuse">Gives the status and the body to answer a request line with, or null to answer as the stub does.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke(requestLine) is { } answer )
                    return answer;

                var parts = requestLine.Split(' ');
                var path  = parts[1].Split('?')[0];

                switch ( parts[0] )
                {
                    case "GET":
                        if ( path == _root || path == _base + "/applications/SAMPLE" )
                            return (HttpStatusCode.OK, new JObject { ["name"] = path.Substring(path.LastIndexOf('/') + 1), ["status"] = "started" }.ToString());

                        if ( path == _root + "/databases/Basic" )
                            return (HttpStatusCode.OK, @"{""name"":""Basic"",""type"":""BSO"",""status"":""started""}");

                        // The reports as the server lists them, which is without their MDX, their preferences and their questions.
                        if ( path == _reports )
                            return (HttpStatusCode.OK, new JObject
                            {
                                ["items"] = new JArray(
                                    new JObject { ["name"] = "First",  ["type"] = "MDX",         ["description"] = "The first", ["aiGenerated"] = false },
                                    new JObject { ["name"] = "Second", ["type"] = "DATA_SOURCE", ["aiGenerated"] = true }),
                                ["count"] = 2, ["totalResults"] = 2
                            }.ToString());

                        // A report by the name it is asked for.
                        if ( path.StartsWith(_reports + "/") )
                            return (HttpStatusCode.OK, Report(Uri.UnescapeDataString(path.Substring(_reports.Length + 1))));

                        // The answer of a run: a page, a column and a row dimension, and the cells.
                        if ( path.StartsWith(_run + "/") )
                            return (HttpStatusCode.OK, @"{ ""metadata"" : {""page"" : [{""id"":0,""name"":""Year"",""pov"":""Qtr1"",""expand"":""0""}],""column"" : [""Measures""],""row"" : [""Product""]},""data"" : [["""",""Sales"",""COGS""],[""Colas"",""100"",""60""],[""Root Beer"",""80"",""50""]] }");

                        break;

                    // The server answers a save and a change with the report that it saved.
                    case "POST":
                        return (HttpStatusCode.OK, Report("Made"));

                    case "PUT":
                        return path.EndsWith("/rename") ? (HttpStatusCode.OK, string.Empty) : (HttpStatusCode.OK, Report(Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1))));

                    case "DELETE":
                        return (HttpStatusCode.NoContent, string.Empty);
                }

                return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
            }
        };

        #endregion
    }
}
