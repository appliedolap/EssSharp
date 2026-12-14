using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of what a script can ask of the server beyond getting, saving and deleting it: getting its details again
    /// (<see cref="IEssScript.Refresh()"/>), having its content checked (<see cref="IEssScript.Validate()"/> and
    /// <see cref="IEssScript.ValidateSaved()"/>), uploading its content (<see cref="IEssScript.UploadContent(string)"/>) and, for a calc
    /// script, its permissions (<see cref="IEssCalcScript.CreatePermission(string, bool)"/>, <see cref="IEssCalcScript.GetPermissions()"/>
    /// and <see cref="IEssScriptPermission.Remove()"/>), against a loopback stub that scripts the server's responses and keeps the requests
    /// it receives. The stub holds a script of each type on the cube Basic of the application Sample, and answers as the server does: it
    /// matches a name without regard to case except when it checks a saved script, it refuses an upload over a script that is not locked,
    /// and it stores no permission for a user or group of the Database Manager role. What it does with content is only what the live tests found,
    /// so they, not these, cover what the server accepts.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ScriptTests
    {
        private const string _basePath = "/essbase/rest/v1";
        private const string _scripts  = _basePath + "/applications/Sample/databases/Basic/scripts";

        #region Refresh

        [Fact(DisplayName = "ScriptTests - RefreshAsync_GetsTheDetailsOfTheScript_ByItsType")]
        public async Task RefreshAsync_GetsTheDetailsOfTheScript_ByItsType()
        {
            using var stub = Stub(out var server);

            var cube = await GetCubeAsync(stub);

            await AssertRefreshedAsync<IEssCalcScript>(stub,   server, cube, "CalcOne",  "calc");
            await AssertRefreshedAsync<IEssMdxScript>(stub,    server, cube, "Query",    "mdx");
            await AssertRefreshedAsync<IEssReportScript>(stub, server, cube, "Layout",   "report");
            await AssertRefreshedAsync<IEssMaxlScript>(stub,   server, cube, "Display",  "maxl");
        }

        [Fact(DisplayName = "ScriptTests - RefreshAsync_KeepsTheContentThatWasChanged_AndTakesTheNameTheServerHolds")]
        public async Task RefreshAsync_KeepsTheContentThatWasChanged_AndTakesTheNameTheServerHolds()
        {
            using var stub = Stub(out _);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            script.Content = "CALC DIM(Year);";
            script.Name    = "calcone";

            await script.RefreshAsync(TestContext.Current.CancellationToken);

            // The name is asked for as the script has it, the server matches it without regard to case and answers the one it holds, and
            // the server does not answer content, so the content that was changed is still there.
            Assert.StartsWith($"GET {_scripts}/calcone?file=calc ", stub.Requests.Last());

            Assert.Equal("CalcOne",          script.Name);
            Assert.Equal("CALC DIM(Year);",  script.Content);
        }

        [Fact(DisplayName = "ScriptTests - RefreshAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage_AndChangesNothing")]
        public async Task RefreshAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage_AndChangesNothing()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var size   = script.Size;

            server.Remove("calc", "CalcOne");

            var exception = await Assert.ThrowsAsync<Exception>(() => script.RefreshAsync(TestContext.Current.CancellationToken));

            // The server refuses a script it does not have with HTTP 400, not 404.
            Assert.StartsWith(@"Unable to refresh Calc script ""CalcOne"".", exception.Message);
            Assert.Contains("does not exist", exception.Message);

            Assert.Equal("CalcOne", script.Name);
            Assert.Equal(size,      script.Size);
        }

        [Fact(DisplayName = "ScriptTests - RefreshAsync_WhenTheServerAnswersNothing_Throws_AndChangesNothing")]
        public async Task RefreshAsync_WhenTheServerAnswersNothing_Throws_AndChangesNothing()
        {
            var answerNothing = false;

            using var stub = Stub(out var server, refuse: requestLine => answerNothing && requestLine.StartsWith($"GET {_scripts}/CalcOne?file=calc ") ? (HttpStatusCode.OK, string.Empty) : null);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var size   = script.Size;

            server.Write("calc", "CalcOne", "changed on the server");
            answerNothing = true;

            var exception = await Assert.ThrowsAsync<Exception>(() => script.RefreshAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to refresh Calc script ""CalcOne"".", exception.Message);
            Assert.Equal(size, script.Size);
        }

        #endregion

        #region Validate

        [Fact(DisplayName = "ScriptTests - ValidateAsync_SendsTheNameAndTheContentInMemory_AsTheTypeOfTheScript")]
        public async Task ValidateAsync_SendsTheNameAndTheContentInMemory_AsTheTypeOfTheScript()
        {
            using var stub = Stub(out var server);

            var cube = await GetCubeAsync(stub);

            // The content has been changed and not saved, which is what the server is asked about.
            var calc = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");

            calc.Content = "CALC DIM(Year);";

            await calc.ValidateAsync(TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            Assert.StartsWith($"POST {_scripts}/scriptops/validate?file=calc ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal("CalcOne",         (string)body["name"]);
            Assert.Equal("CALC DIM(Year);", (string)body["content"]);
            Assert.Null(body["links"]);

            // What the server holds of the script, its size and modified time for one, is not sent with it.
            Assert.Empty(body.Properties().Select(property => property.Name).Except(new[] { "name", "content", "locked" }));

            // Nothing is stored.
            Assert.Equal("CALC ALL;", server.Content("calc", "CalcOne"));

            // Each type is checked as its own.
            var mdx    = await GetScriptAsync<IEssMdxScript>(cube,    "Query");
            var report = await GetScriptAsync<IEssReportScript>(cube, "Layout");

            mdx.Content    = "SELECT {} ON 0 FROM [Sample.Basic]";
            report.Content = "{ SUPALL }";

            await mdx.ValidateAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"POST {_scripts}/scriptops/validate?file=mdx ", LastOperation(stub));

            await report.ValidateAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"POST {_scripts}/scriptops/validate?file=report ", LastOperation(stub));
        }

        [Fact(DisplayName = "ScriptTests - ValidateAsync_OfAScriptTheServerFinds_Invalid_ThrowsWithTheServersMessage")]
        public async Task ValidateAsync_OfAScriptTheServerFinds_Invalid_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out _);

            var cube = await GetCubeAsync(stub);
            var calc = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");
            var mdx  = await GetScriptAsync<IEssMdxScript>(cube,  "Query");

            calc.Content = "INVALID";
            mdx.Content  = "INVALID";

            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to validate Calc script ""CalcOne"".", refusal.Message);
            Assert.Contains("Invalid Calc Script syntax", refusal.Message);

            refusal = await Assert.ThrowsAsync<Exception>(() => mdx.ValidateAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to validate MDX script ""Query"".", refusal.Message);
            Assert.Contains("Syntax error in input MDX query", refusal.Message);
        }

        [Fact(DisplayName = "ScriptTests - ValidateAsync_WhenTheOutlineIsEmpty_ThrowsWithTheServersMessage")]
        public async Task ValidateAsync_WhenTheOutlineIsEmpty_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            server.OutlineIsEmpty = true;

            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateAsync(TestContext.Current.CancellationToken));

            Assert.Contains("Database Outline Is Empty", refusal.Message);

            // A saved script is refused for the same reason.
            refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.Contains("Database Outline Is Empty", refusal.Message);

            // So is a Report script, which has nothing to be checked against either, and a MaxL script is refused as it is whatever the outline.
            var report = await GetScriptAsync<IEssReportScript>(calc.Cube, "Layout", getContent: true);
            var maxl   = await GetScriptAsync<IEssMaxlScript>(calc.Cube,   "Display", getContent: true);

            Assert.Contains("Database Outline Is Empty", (await Assert.ThrowsAsync<Exception>(() => report.ValidateAsync(TestContext.Current.CancellationToken))).Message);
            Assert.Contains("Specified operation is not supported", (await Assert.ThrowsAsync<Exception>(() => maxl.ValidateAsync(TestContext.Current.CancellationToken))).Message);
        }

        [Theory(DisplayName = "ScriptTests - ValidateAsync_OfContentThatIsNullOrEmpty_IsRefusedByTheServer")]
        [InlineData(null)]
        [InlineData("")]
        public async Task ValidateAsync_OfContentThatIsNullOrEmpty_IsRefusedByTheServer( string content )
        {
            using var stub = Stub(out _);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            calc.Content = content;

            // The library does not decide what is content enough to check, and sends what it has.
            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateAsync(TestContext.Current.CancellationToken));

            Assert.Contains("Script content is null or empty", refusal.Message);
            Assert.StartsWith($"POST {_scripts}/scriptops/validate?file=calc ", LastOperation(stub));
        }

        [Fact(DisplayName = "ScriptTests - ValidateAsync_OfAMaxlScript_PassesOnTheServersRefusal")]
        public async Task ValidateAsync_OfAMaxlScript_PassesOnTheServersRefusal()
        {
            using var stub = Stub(out _);

            var maxl = await GetScriptAsync<IEssMaxlScript>(await GetCubeAsync(stub), "Display", getContent: true);

            var refusal = await Assert.ThrowsAsync<Exception>(() => maxl.ValidateAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith($"POST {_scripts}/scriptops/validate?file=maxl ", LastOperation(stub));
            Assert.Contains("Specified operation is not supported", refusal.Message);
        }

        [Fact(DisplayName = "ScriptTests - ValidateSavedAsync_ChecksTheSavedScript_SendingNothingOfTheOneInMemory")]
        public async Task ValidateSavedAsync_ChecksTheSavedScript_SendingNothingOfTheOneInMemory()
        {
            using var stub = Stub(out _);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            // What is in memory is not valid, and what is saved is.
            calc.Content = "INVALID";

            await calc.ValidateSavedAsync(TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            Assert.StartsWith($"POST {_scripts}/CalcOne/scriptops/validate?file=calc ", request);
            Assert.Equal(string.Empty, Body(request));
        }

        [Fact(DisplayName = "ScriptTests - ValidateSavedAsync_OfASavedScriptTheServerFindsInvalid_ThrowsWithTheServersMessage")]
        public async Task ValidateSavedAsync_OfASavedScriptTheServerFindsInvalid_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            server.Write("calc", "CalcOne", "INVALID");

            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to validate the saved Calc script ""CalcOne"".", refusal.Message);
            Assert.Contains("Invalid Calc Script syntax", refusal.Message);
        }

        [Fact(DisplayName = "ScriptTests - ValidateSavedAsync_SendsTheNameAsTheScriptHasIt_AndPassesOnWhatTheServerSays")]
        public async Task ValidateSavedAsync_SendsTheNameAsTheScriptHasIt_AndPassesOnWhatTheServerSays()
        {
            using var stub = Stub(out var server);

            var cube = await GetCubeAsync(stub);
            var calc   = await GetScriptAsync<IEssCalcScript>(cube,    "CalcOne");
            var mdx    = await GetScriptAsync<IEssMdxScript>(cube,     "Query");
            var report = await GetScriptAsync<IEssReportScript>(cube,  "Layout");
            var maxl   = await GetScriptAsync<IEssMaxlScript>(cube,    "Display");

            // The server matches the name of a saved script with regard to case, which the library does not hide.
            calc.Name = "calcone";

            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith($"POST {_scripts}/calcone/scriptops/validate?file=calc ", LastOperation(stub));
            Assert.Contains("not found", refusal.Message);

            // It checks a calc script only.
            refusal = await Assert.ThrowsAsync<Exception>(() => mdx.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith($"POST {_scripts}/Query/scriptops/validate?file=mdx ", LastOperation(stub));
            Assert.Contains("Specified operation is not supported", refusal.Message);

            refusal = await Assert.ThrowsAsync<Exception>(() => report.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith($"POST {_scripts}/Layout/scriptops/validate?file=report ", LastOperation(stub));
            Assert.Contains("Specified operation is not supported", refusal.Message);

            refusal = await Assert.ThrowsAsync<Exception>(() => maxl.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith($"POST {_scripts}/Display/scriptops/validate?file=maxl ", LastOperation(stub));
            Assert.Contains("Specified operation is not supported", refusal.Message);

            // A script that is not there is refused too.
            server.Remove("calc", "CalcOne");

            calc.Name = "CalcOne";

            refusal = await Assert.ThrowsAsync<Exception>(() => calc.ValidateSavedAsync(TestContext.Current.CancellationToken));

            Assert.Contains("does not exist", refusal.Message);
        }

        #endregion

        #region Upload Content

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_SendsTheTextAsItIs_NotAsJson")]
        public async Task UploadContentAsync_SendsTheTextAsItIs_NotAsJson()
        {
            using var stub = Stub(out var server);

            var script = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");
            var before = stub.Requests.Count;

            await script.UploadContentAsync("SET MSGLEVEL ERROR;\nCALC ALL;\n", TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            // The upload is followed by one request for the details of the script, and by nothing else.
            var sent = stub.Requests.Skip(before).ToList();

            Assert.Equal(2, sent.Count);
            Assert.StartsWith($"PUT {_scripts}/Fresh/content?file=calc ", sent[0]);
            Assert.StartsWith($"GET {_scripts}/Fresh?file=calc ",         sent[1]);

            Assert.StartsWith($"PUT {_scripts}/Fresh/content?file=calc ", request);
            Assert.Contains("Content-Type: text/plain", request);

            // The body is the text, where a string sent as JSON would arrive quoted and escaped.
            Assert.Equal("SET MSGLEVEL ERROR;\nCALC ALL;\n", Body(request));

            // This script takes the content, and the size and modified time that the server reports.
            Assert.Equal("SET MSGLEVEL ERROR;\nCALC ALL;\n", script.Content);
            Assert.Equal(Encoding.UTF8.GetByteCount("SET MSGLEVEL ERROR;\nCALC ALL;\n"), script.Size);
            Assert.Equal(server.Time("calc", "Fresh"), new DateTimeOffset(script.ModifiedTime, TimeSpan.Zero).ToUnixTimeMilliseconds());
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_SendsTheTextAsUtf8")]
        public async Task UploadContentAsync_SendsTheTextAsUtf8()
        {
            using var stub = Stub(out _);

            var script  = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");
            var content = "/* héllo ✓ */\r\nCALC ALL;\r\n";

            await script.UploadContentAsync(content, TestContext.Current.CancellationToken);

            // The stub reads a request as ASCII, so it is the length that shows the bytes are UTF-8, and that there is no byte order mark.
            Assert.Contains($"Content-Length: {Encoding.UTF8.GetByteCount(content)}\r\n", LastOperation(stub));
            Assert.Equal(Encoding.UTF8.GetByteCount(content), script.Size);
            Assert.NotEqual(content.Length, Encoding.UTF8.GetByteCount(content));
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_SendsEmptyContentAsAnEmptyBody")]
        public async Task UploadContentAsync_SendsEmptyContentAsAnEmptyBody()
        {
            using var stub = Stub(out _);

            var script = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            await script.UploadContentAsync(string.Empty, TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            Assert.Equal(string.Empty, Body(request));
            Assert.Equal(string.Empty, script.Content);
            Assert.Equal(0,            script.Size);
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_UploadsAsTheTypeOfTheScript")]
        public async Task UploadContentAsync_UploadsAsTheTypeOfTheScript()
        {
            using var stub = Stub(out _);

            await (await NewScriptAsync<IEssMdxScript>(stub,    "FreshMdx")).UploadContentAsync("SELECT {} ON 0 FROM [Sample.Basic]", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_scripts}/FreshMdx/content?file=mdx ", LastOperation(stub));

            await (await NewScriptAsync<IEssReportScript>(stub, "FreshReport")).UploadContentAsync("{ SUPALL }", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_scripts}/FreshReport/content?file=report ", LastOperation(stub));

            await (await NewScriptAsync<IEssMaxlScript>(stub,   "FreshMaxl")).UploadContentAsync("display application all;", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_scripts}/FreshMaxl/content?file=maxl ", LastOperation(stub));
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_OverAScriptThatIsNotLocked_ThrowsWithTheServersMessage_AndChangesNothing")]
        public async Task UploadContentAsync_OverAScriptThatIsNotLocked_ThrowsWithTheServersMessage_AndChangesNothing()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            script.Content = "what the script held";

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.UploadContentAsync("CALC DIM(Year);", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to upload content to Calc script ""CalcOne"".", refusal.Message);
            Assert.Contains("already exists and is not locked by user", refusal.Message);

            // Neither the server's script nor this one has the content that was refused.
            Assert.Equal("CALC ALL;",            server.Content("calc", "CalcOne"));
            Assert.Equal("what the script held", script.Content);
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_OverAScriptThatIsLocked_ReplacesItsContent_AndTheServerReleasesTheLock")]
        public async Task UploadContentAsync_OverAScriptThatIsLocked_ReplacesItsContent_AndTheServerReleasesTheLock()
        {
            using var stub = Stub(out var server);

            var cube   = await GetCubeAsync(stub);
            var script = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");

            await cube.CreateLockObjectAsync(new EssLockOptions("CalcOne", EssLockedFileType.CALCSCRIPT), TestContext.Current.CancellationToken);

            await script.UploadContentAsync("CALC DIM(Year);", TestContext.Current.CancellationToken);

            Assert.Equal("CALC DIM(Year);", server.Content("calc", "CalcOne"));
            Assert.Equal("CALC DIM(Year);", script.Content);
            Assert.Equal(15,                script.Size);
            Assert.Equal("CalcOne",         script.Name);

            // The lock is gone, so a second upload is refused as the first was.
            var refusal = await Assert.ThrowsAsync<Exception>(() => script.UploadContentAsync("CALC ALL;", TestContext.Current.CancellationToken));

            Assert.Contains("not locked", refusal.Message);
            Assert.Equal("CALC DIM(Year);", server.Content("calc", "CalcOne"));
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_WhenTheDetailsAreRefusedAfterTheUpload_ReportsThatRefusal_AndHoldsTheContent")]
        public async Task UploadContentAsync_WhenTheDetailsAreRefusedAfterTheUpload_ReportsThatRefusal_AndHoldsTheContent()
        {
            var uploaded = false;

            using var stub = Stub(out var server, refuse: requestLine =>
            {
                if ( requestLine.StartsWith("PUT ") )
                    uploaded = true;

                return uploaded && requestLine.StartsWith($"GET {_scripts}/Fresh?file=calc ") ? Refused("The server is busy") : null;
            });

            var script = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.UploadContentAsync("CALC ALL;", TestContext.Current.CancellationToken));

            // The upload was not refused, so the refusal is not reported as the upload's: the content is on the server, and in the script.
            Assert.StartsWith(@"Unable to refresh Calc script ""Fresh"".", refusal.Message);
            Assert.Contains("The server is busy", refusal.Message);
            Assert.Equal("CALC ALL;", server.Content("calc", "Fresh"));
            Assert.Equal("CALC ALL;", script.Content);
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_WhenCancelledAfterTheUpload_ThrowsTheCancellationUnwrapped")]
        public async Task UploadContentAsync_WhenCancelledAfterTheUpload_ThrowsTheCancellationUnwrapped()
        {
            var uploaded = false;

            using var cancelled = new CancellationTokenSource();
            using var stub      = Stub(out var server, refuse: requestLine =>
            {
                if ( requestLine.StartsWith("PUT ") )
                    uploaded = true;
                else if ( uploaded && requestLine.StartsWith("GET ") )
                    cancelled.Cancel();

                return null;
            });

            var script = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            // The caller cancels while the details of the script are asked for, which is told as a cancellation, and not as a failure.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => script.UploadContentAsync("CALC ALL;", cancelled.Token));

            Assert.Equal("CALC ALL;", server.Content("calc", "Fresh"));
        }

        [Fact(DisplayName = "ScriptTests - UploadContentAsync_OfNullContent_Throws_AndSendsNothing")]
        public async Task UploadContentAsync_OfNullContent_Throws_AndSendsNothing()
        {
            using var stub = Stub(out _);

            var script   = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => script.UploadContentAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal("content", exception.ParamName);
            Assert.Equal(requests,  stub.Requests.Count);
        }

        #endregion

        #region Permissions

        [Fact(DisplayName = "ScriptTests - GetPermissionsAsync_ListsWhatTheServerStores")]
        public async Task GetPermissionsAsync_ListsWhatTheServerStores()
        {
            using var stub = Stub(out var server);

            var cube  = await GetCubeAsync(stub);
            var calc  = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");
            var other = await GetScriptAsync<IEssCalcScript>(cube, "Other");

            server.Permit("CalcOne", "team",    true);
            server.Permit("CalcOne", "zed",     false);
            server.Permit("CalcOne", "analyst", false);

            var permissions = await calc.GetPermissionsAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_scripts}/CalcOne/permissions ", stub.Requests.Last());

            // They are in the order the server lists them, which is not sorted: users first, then groups.
            Assert.Equal(new[] { "zed", "analyst", "team" }, permissions.Select(permission => permission.Name));
            Assert.Equal(new[] { EssPermissionType.User, EssPermissionType.User, EssPermissionType.Group }, permissions.Select(permission => permission.PermissionType));
            Assert.All(permissions, permission => { Assert.Same(calc, permission.Script); Assert.Equal(EssType.ScriptPermission, permission.Type); });

            // A script that nobody has a permission on has an empty list.
            Assert.Empty(await other.GetPermissionsAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "ScriptTests - GetPermissionsAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage")]
        public async Task GetPermissionsAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            server.Remove("calc", "CalcOne");

            var exception = await Assert.ThrowsAsync<Exception>(() => calc.GetPermissionsAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the permissions on calc script ""CalcOne"".", exception.Message);
            Assert.Contains("does not exist", exception.Message);
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_PostsTheIdAndTheKind_AndSendsNoRole")]
        [InlineData("analyst", false, EssPermissionType.User)]
        [InlineData("team",    true,  EssPermissionType.Group)]
        public async Task CreatePermissionAsync_PostsTheIdAndTheKind_AndSendsNoRole( string id, bool isGroup, EssPermissionType expected )
        {
            using var stub = Stub(out var server);

            var calc       = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var permission = await calc.CreatePermissionAsync(id, isGroup, TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            Assert.StartsWith($"POST {_scripts}/CalcOne/permissions ", request);

            var body = JObject.Parse(Body(request));

            Assert.Equal(id,      (string)body["id"]);
            Assert.Equal(isGroup, (bool)body["group"]);
            Assert.Null(body["role"]);

            Assert.Equal(id,       permission.Name);
            Assert.Equal(expected, permission.PermissionType);
            Assert.Same(calc,      permission.Script);

            Assert.Equal(new[] { (id, isGroup) }, server.Permissions("CalcOne"));
        }

        [Fact(DisplayName = "ScriptTests - CreatePermissionAsync_SendsTheIdAsGiven_ForTheServerToRefuse")]
        public async Task CreatePermissionAsync_SendsTheIdAsGiven_ForTheServerToRefuse()
        {
            using var stub = Stub(out var server);

            var calc    = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.CreatePermissionAsync(" analyst ", cancellationToken: TestContext.Current.CancellationToken));

            // The library does not decide what an ID is, so the server, which does not have a user of this ID, refuses it as it was given.
            Assert.Equal(" analyst ", (string)JObject.Parse(Body(LastOperation(stub)))["id"]);
            Assert.Contains("does not exist", refusal.Message);
            Assert.Empty(server.Permissions("CalcOne"));
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_WhenTheAnswerLeavesOutOrEmptiesTheId_KeepsTheIdGiven")]
        [InlineData(@"{}")]
        [InlineData(@"{""id"":""""}")]
        public async Task CreatePermissionAsync_WhenTheAnswerLeavesOutOrEmptiesTheId_KeepsTheIdGiven( string answer )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/CalcOne/permissions ") ? (HttpStatusCode.OK, answer) : null);

            var permission = await (await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne")).CreatePermissionAsync("analyst", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("analyst", permission.Name);
            Assert.Equal(EssPermissionType.User, permission.PermissionType);
        }

        [Fact(DisplayName = "ScriptTests - CreatePermissionAsync_WhenTheAnswerSaysItIsAGroupsForAUser_KeepsWhatTheServerSaid")]
        public async Task CreatePermissionAsync_WhenTheAnswerSaysItIsAGroupsForAUser_KeepsWhatTheServerSaid()
        {
            // The kind that was asked for is kept when the answer leaves it out, and the kind the server answers is not taken away.
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/CalcOne/permissions ") ? (HttpStatusCode.OK, @"{""id"":""analyst"",""group"":true}") : null);

            var permission = await (await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne")).CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);

            Assert.Equal(EssPermissionType.Group, permission.PermissionType);
        }

        [Fact(DisplayName = "ScriptTests - GetPermissionsAsync_SkipsAnItemTheServerListsAsNull")]
        public async Task GetPermissionsAsync_SkipsAnItemTheServerListsAsNull()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"GET {_scripts}/CalcOne/permissions ") ? (HttpStatusCode.OK, @"{""items"":[null,{""id"":""analyst""}]}") : null);

            var permissions = await (await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne")).GetPermissionsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "analyst" }, permissions.Select(permission => permission.Name));
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_OfABlankId_Throws_AndSendsNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task CreatePermissionAsync_OfABlankId_Throws_AndSendsNothing( string id )
        {
            using var stub = Stub(out _);

            var calc     = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var requests = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => calc.CreatePermissionAsync(id, false, TestContext.Current.CancellationToken));

            Assert.Equal("id",     exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_ForAUserOrGroupWithTheDatabaseAccessRole_ThrowsWithTheServersMessage")]
        [InlineData("viewer", false, "user")]
        [InlineData("guests", true,  "group")]
        public async Task CreatePermissionAsync_ForAUserOrGroupWithTheDatabaseAccessRole_ThrowsWithTheServersMessage( string id, bool isGroup, string kind )
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.CreatePermissionAsync(id, isGroup, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to give {kind} {id} a permission on calc script ""CalcOne"".", refusal.Message);
            Assert.Contains("has insufficient privilege", refusal.Message);
            Assert.NotNull(refusal.InnerException);
            Assert.Empty(server.Permissions("CalcOne"));
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_ForAnIdTheServerDoesNotHaveAsTheKindGiven_ThrowsWithTheServersMessage")]
        [InlineData("nobody", false, "User", "user")]
        [InlineData("team",   false, "User", "user")]
        [InlineData("nobody", true,  "Group", "group")]
        [InlineData("analyst", true, "Group", "group")]
        public async Task CreatePermissionAsync_ForAnIdTheServerDoesNotHaveAsTheKindGiven_ThrowsWithTheServersMessage( string id, bool isGroup, string kind, string described )
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            // The server looks the ID up as the kind it was given, so an unknown ID and an ID of the other kind are refused alike.
            var refusal = await Assert.ThrowsAsync<Exception>(() => calc.CreatePermissionAsync(id, isGroup, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to give {described} {id} a permission on calc script ""CalcOne"".", refusal.Message);
            Assert.Contains($"{kind} '{id}' does not exist", refusal.Message);
            Assert.Empty(server.Permissions("CalcOne"));
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_ForADatabaseManager_IsAnsweredAndNotListed_AndTwiceStoresOnce")]
        [InlineData("boss",   false, EssPermissionType.User)]
        [InlineData("owners", true,  EssPermissionType.Group)]
        public async Task CreatePermissionAsync_ForADatabaseManager_IsAnsweredAndNotListed_AndTwiceStoresOnce( string manager, bool isGroup, EssPermissionType expected )
        {
            using var stub = Stub(out _);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            // A user or group that manages the cube is answered, and nothing is stored for them.
            var answered = await calc.CreatePermissionAsync(manager, isGroup, TestContext.Current.CancellationToken);

            Assert.Equal(manager,  answered.Name);
            Assert.Equal(expected, answered.PermissionType);
            Assert.Empty(await calc.GetPermissionsAsync(TestContext.Current.CancellationToken));

            await calc.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);
            await calc.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "analyst" }, (await calc.GetPermissionsAsync(TestContext.Current.CancellationToken)).Select(permission => permission.Name));
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_WhenTheAnswerHasNoId_TakesTheIdAndTheKindGiven")]
        [InlineData("analyst", false, EssPermissionType.User)]
        [InlineData("team",    true,  EssPermissionType.Group)]
        public async Task CreatePermissionAsync_WhenTheAnswerHasNoId_TakesTheIdAndTheKindGiven( string id, bool isGroup, EssPermissionType expected )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/CalcOne/permissions ") ? (HttpStatusCode.OK, "{}") : null);

            var calc       = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var permission = await calc.CreatePermissionAsync(id, isGroup, TestContext.Current.CancellationToken);

            Assert.Equal(id,       permission.Name);
            Assert.Equal(expected, permission.PermissionType);
        }

        [Theory(DisplayName = "ScriptTests - CreatePermissionAsync_WhenTheAnswerHasAnIdButNoGroup_TakesTheKindGiven_AndRemovesTheKindGiven")]
        [InlineData("analyst", false, EssPermissionType.User)]
        [InlineData("team",    true,  EssPermissionType.Group)]
        public async Task CreatePermissionAsync_WhenTheAnswerHasAnIdButNoGroup_TakesTheKindGiven_AndRemovesTheKindGiven( string id, bool isGroup, EssPermissionType expected )
        {
            // The server leaves the group out for a user, so an answer without it must not turn the group that was given into a user.
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/CalcOne/permissions ") ? (HttpStatusCode.OK, $@"{{""id"":""{id}""}}") : null);

            var calc       = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var permission = await calc.CreatePermissionAsync(id, isGroup, TestContext.Current.CancellationToken);

            Assert.Equal(id,       permission.Name);
            Assert.Equal(expected, permission.PermissionType);

            await permission.RemoveAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_scripts}/CalcOne/permissions/{id}?group={isGroup.ToString().ToLowerInvariant()} ", LastOperation(stub));
        }

        [Fact(DisplayName = "ScriptTests - CreatePermissionAsync_WhenTheServerAnswersNothing_Throws")]
        public async Task CreatePermissionAsync_WhenTheServerAnswersNothing_Throws()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/CalcOne/permissions ") ? (HttpStatusCode.OK, string.Empty) : null);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            var exception = await Assert.ThrowsAsync<Exception>(() => calc.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to give user analyst a permission on calc script ""CalcOne"".", exception.Message);
        }

        [Theory(DisplayName = "ScriptTests - RemoveAsync_DeletesThePermissionAsTheKindItIs")]
        [InlineData("analyst", false, "false")]
        [InlineData("team",    true,  "true")]
        public async Task RemoveAsync_DeletesThePermissionAsTheKindItIs( string id, bool isGroup, string flag )
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            var permission = await calc.CreatePermissionAsync(id, isGroup, TestContext.Current.CancellationToken);

            await permission.RemoveAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_scripts}/CalcOne/permissions/{id}?group={flag} ", LastOperation(stub));
            Assert.Empty(server.Permissions("CalcOne"));

            // The server answers the same for a permission that is not there.
            await permission.RemoveAsync(TestContext.Current.CancellationToken);
        }

        [Fact(DisplayName = "ScriptTests - RemoveAsync_WhenTheServerRefuses_ThrowsWithItsMessage")]
        public async Task RemoveAsync_WhenTheServerRefuses_ThrowsWithItsMessage()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith("DELETE ") ? Refused("Script 'CalcOne' does not exist in 'Sample'-'Basic'") : null);

            var calc       = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var permission = await calc.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);

            var refusal = await Assert.ThrowsAsync<Exception>(() => permission.RemoveAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to remove the permission of user analyst on calc script ""CalcOne"".", refusal.Message);
            Assert.Contains("does not exist", refusal.Message);
            Assert.NotNull(refusal.InnerException);
            Assert.Single(server.Permissions("CalcOne"));

            // A group's is reported as a group's.
            var team = await calc.CreatePermissionAsync("team", true, TestContext.Current.CancellationToken);

            refusal = await Assert.ThrowsAsync<Exception>(() => team.RemoveAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to remove the permission of group team on calc script ""CalcOne"".", refusal.Message);
        }

        #endregion

        #region Rename

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScript_AsksTheServerToRenameIt_AndTheServerKeepsItsContentPermissionsAndModifiedTime")]
        public async Task RenameAsync_OfACalcScript_AsksTheServerToRenameIt_AndTheServerKeepsItsContentPermissionsAndModifiedTime()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            await script.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);
            await script.CreatePermissionAsync("team",    true,  TestContext.Current.CancellationToken);

            var modified = script.ModifiedTime;
            var before   = stub.Requests.Count;

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            // A script with no content in memory has nothing to save first, so the rename is the one request.
            var request = Assert.Single(stub.Requests.Skip(before));

            Assert.StartsWith($"POST {_scripts}/scriptops/rename ", request);
            Assert.True(JToken.DeepEquals(new JObject { ["from"] = "CalcOne", ["to"] = "Renamed" }, JObject.Parse(Body(request))));

            // The script is the one of the new name, as the server holds it, and has what the server kept of the old one.
            Assert.Equal("Renamed", script.Name);
            Assert.Null(server.Find("calc", "CalcOne"));
            Assert.Equal("CALC ALL;", server.Content("calc", "Renamed"));
            Assert.Equal(new[] { ("analyst", false), ("team", true) }, server.Permissions("Renamed"));
            Assert.Empty(server.Permissions("CalcOne"));

            Assert.Equal(modified, script.ModifiedTime);
            Assert.Equal(9,        script.Size);
            Assert.Null(script.Content);

            // The permissions are asked for by the new name.
            Assert.Equal(new[] { "analyst", "team" }, (await script.GetPermissionsAsync(TestContext.Current.CancellationToken)).Select(permission => permission.Name));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_SendsTheNameTheScriptHas_AndTheServerMatchesItWithoutRegardToCase")]
        public async Task RenameAsync_SendsTheNameTheScriptHas_AndTheServerMatchesItWithoutRegardToCase()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            script.Name = "calcone";

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            Assert.True(JToken.DeepEquals(new JObject { ["from"] = "calcone", ["to"] = "Renamed" }, JObject.Parse(Body(LastOperation(stub)))));

            Assert.Null(server.Find("calc", "CalcOne"));
            Assert.Equal("CALC ALL;", server.Content("calc", "Renamed"));
            Assert.Equal("Renamed",   script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptWithContentInMemory_SavesTheContentBeforeTheServerRenamesIt")]
        public async Task RenameAsync_OfACalcScriptWithContentInMemory_SavesTheContentBeforeTheServerRenamesIt()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = "CALC DIM(Year);";

            var before = stub.Requests.Count;

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            // The changes are the save, which edits the script as it is named, and then the rename.
            var changes = stub.Requests.Skip(before).Where(request => !request.StartsWith("GET ")).ToList();

            Assert.Equal(2, changes.Count);
            Assert.StartsWith($"PUT {_scripts}/CalcOne?file=calc ",        changes[0]);
            Assert.StartsWith($"POST {_scripts}/scriptops/rename ",        changes[1]);

            Assert.Equal("CALC DIM(Year);", server.Content("calc", "Renamed"));
            Assert.Equal("CALC DIM(Year);", script.Content);
            Assert.Equal("Renamed",         script.Name);
            Assert.Equal(15,                script.Size);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptWhoseContentIsAsTheServerGaveIt_SavesNothing_AndLeavesAChangeMadeOnTheServerAlone")]
        public async Task RenameAsync_OfACalcScriptWhoseContentIsAsTheServerGaveIt_SavesNothing_AndLeavesAChangeMadeOnTheServerAlone()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            // Someone else changes the script after this one read it, which a save of what was read would replace.
            server.Write("calc", "CalcOne", "CALC DIM(Market);");

            var before = stub.Requests.Count;

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            var request = Assert.Single(stub.Requests.Skip(before));

            Assert.StartsWith($"POST {_scripts}/scriptops/rename ", request);

            Assert.Equal("CALC DIM(Market);", server.Content("calc", "Renamed"));
            Assert.Equal("CALC ALL;",         script.Content);
            Assert.Equal("Renamed",           script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptWhoseContentWasChangedBackToWhatItWas_SavesNothing")]
        public async Task RenameAsync_OfACalcScriptWhoseContentWasChangedBackToWhatItWas_SavesNothing()
        {
            using var stub = Stub(out _);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = "CALC DIM(Year);";
            script.Content = "CALC ALL;";

            var before = stub.Requests.Count;

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            Assert.DoesNotContain(stub.Requests.Skip(before), request => request.StartsWith("PUT "));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptWhoseContentChangedOnlyInCase_SavesIt")]
        public async Task RenameAsync_OfACalcScriptWhoseContentChangedOnlyInCase_SavesIt()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = "calc all;";

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            Assert.Equal("calc all;", server.Content("calc", "Renamed"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptThatWasSavedOrUploadedSince_SavesOnlyWhatChangedAfter")]
        public async Task RenameAsync_OfACalcScriptThatWasSavedOrUploadedSince_SavesOnlyWhatChangedAfter()
        {
            using var stub = Stub(out var server);

            var cube = await GetCubeAsync(stub);

            // A script that was saved, or whose content was uploaded, has the content the server holds, and a further change is not that.
            var saved    = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne", getContent: true);
            var uploaded = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            saved.Content = "CALC DIM(Year);";

            await saved.SaveAsync(TestContext.Current.CancellationToken);
            await uploaded.UploadContentAsync("CALC DIM(Scenario);", TestContext.Current.CancellationToken);

            var before = stub.Requests.Count;

            await saved.RenameAsync("SavedTwo",    TestContext.Current.CancellationToken);
            await uploaded.RenameAsync("FreshTwo",    TestContext.Current.CancellationToken);

            Assert.DoesNotContain(stub.Requests.Skip(before), request => request.StartsWith("PUT "));
            Assert.Equal("CALC DIM(Year);",     server.Content("calc", "SavedTwo"));
            Assert.Equal("CALC DIM(Scenario);", server.Content("calc", "FreshTwo"));

            // A change made after is saved.
            saved.Content = "CALC DIM(Market);";

            await saved.RenameAsync("SavedThree", TestContext.Current.CancellationToken);

            Assert.Equal("CALC DIM(Market);", server.Content("calc", "SavedThree"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptTheServerDoesNotHaveYet_SavesItFirst_SoTheServerHasItUnderTheNewNameOnly")]
        public async Task RenameAsync_OfACalcScriptTheServerDoesNotHaveYet_SavesItFirst_SoTheServerHasItUnderTheNewNameOnly()
        {
            using var stub = Stub(out var server);

            var script = await (await GetCubeAsync(stub)).CreateScriptAsync<IEssCalcScript>("Fresh", "CALC ALL;", false, TestContext.Current.CancellationToken);

            var before = stub.Requests.Count;

            await script.RenameAsync("Fresher", TestContext.Current.CancellationToken);

            var changes = stub.Requests.Skip(before).Where(request => !request.StartsWith("GET ")).ToList();

            Assert.Equal(2, changes.Count);
            Assert.StartsWith($"POST {_scripts}?file=calc ",        changes[0]);
            Assert.StartsWith($"POST {_scripts}/scriptops/rename ", changes[1]);

            Assert.Null(server.Find("calc", "Fresh"));
            Assert.Equal("CALC ALL;", server.Content("calc", "Fresher"));
            Assert.Equal("Fresher",   script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OntoAScriptThatExists_ThrowsWithTheServersMessage_AndTheServerHoldsBothScripts")]
        public async Task RenameAsync_OntoAScriptThatExists_ThrowsWithTheServersMessage_AndTheServerHoldsBothScripts()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = "CALC DIM(Year);";

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("Other", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename Calc script ""CalcOne"" to ""Other"".", refusal.Message);
            Assert.Contains("already exists", refusal.Message);
            Assert.NotNull(refusal.InnerException);

            // The other script is as it was. The content was saved before the server refused, as it is saved before the server renames.
            Assert.Equal("CALC DIM(Market);", server.Content("calc", "Other"));
            Assert.Equal("CALC DIM(Year);",   server.Content("calc", "CalcOne"));
            Assert.Equal("CalcOne",           script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage_AndKeepsTheName")]
        public async Task RenameAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage_AndKeepsTheName()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "Other");

            server.Remove("calc", "Other");

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename Calc script ""Other"" to ""Renamed"".", refusal.Message);
            Assert.Contains("does not exist", refusal.Message);
            Assert.Equal("Other", script.Name);
            Assert.Null(server.Find("calc", "Renamed"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAScriptThatIsLocked_ThrowsWithTheServersMessage_EvenWhenTheUserLockedIt")]
        public async Task RenameAsync_OfAScriptThatIsLocked_ThrowsWithTheServersMessage_EvenWhenTheUserLockedIt()
        {
            using var stub = Stub(out var server);

            var cube   = await GetCubeAsync(stub);
            var script = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");

            await cube.CreateLockObjectAsync(new EssLockOptions("CalcOne", EssLockedFileType.CALCSCRIPT), TestContext.Current.CancellationToken);

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename Calc script ""CalcOne"" to ""Renamed"".", refusal.Message);
            Assert.Contains("is locked by user", refusal.Message);

            Assert.Equal("CalcOne", script.Name);
            Assert.Null(server.Find("calc", "Renamed"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_ToANameTheServerDoesNotTake_ThrowsWithTheServersMessage_AndKeepsTheName")]
        public async Task RenameAsync_ToANameTheServerDoesNotTake_ThrowsWithTheServersMessage_AndKeepsTheName()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("Renamed.csc", TestContext.Current.CancellationToken));

            // The library does not take the extension off a new name, as it does off the name of a script it creates or gets.
            Assert.StartsWith(@"Unable to rename Calc script ""CalcOne"" to ""Renamed.csc"".", refusal.Message);
            Assert.Contains("invalid special character", refusal.Message);

            Assert.Equal("CalcOne", script.Name);
            Assert.NotNull(server.Find("calc", "CalcOne"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScript_SavesItUnderTheNewName_ThenDeletesTheOldOne")]
        public async Task RenameAsync_OfAnMdxScript_SavesItUnderTheNewName_ThenDeletesTheOldOne()
        {
            // The server does not rename the other types of script, so the library saves one under the new name, and deletes the old one.
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);
            var before = stub.Requests.Count;

            await script.RenameAsync("QueryTwo", TestContext.Current.CancellationToken);

            var changes = stub.Requests.Skip(before).Where(request => !request.StartsWith("GET ")).ToList();

            Assert.Equal(2, changes.Count);
            Assert.StartsWith($"POST {_scripts}?file=mdx ", changes[0]);
            Assert.StartsWith($"DELETE {_scripts}/Query?file=", changes[1]);

            Assert.Null(server.Find("mdx", "Query"));
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx", "QueryTwo"));
            Assert.Equal("QueryTwo", script.Name);
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", script.Content);
        }

        [Theory(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScriptOntoOneThatExists_IsRefused_AndLosesNothing")]
        [InlineData("QueryTwo")]
        [InlineData("querytwo")]
        public async Task RenameAsync_OfAnMdxScriptOntoOneThatExists_IsRefused_AndLosesNothing( string newName )
        {
            // The server saves over a script of the same name and answers success, so the library does not save over one.
            using var stub = Stub(out var server);

            server.Write("mdx", "QueryTwo", "SELECT 2");

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);
            var before = stub.Requests.Count;

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync(newName, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to rename MDX script ""Query"" to ""{newName}"".", refusal.Message);
            Assert.Contains($@"The cube already has a script of the same type named ""{newName}"".", refusal.Message);

            Assert.All(stub.Requests.Skip(before), request => Assert.StartsWith("GET ", request));
            Assert.Equal("SELECT 2",                            server.Content("mdx", "QueryTwo"));
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx", "Query"));
            Assert.Equal("Query", script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScript_WhenTheServerRefusesTheSave_Throws_AndKeepsTheName")]
        public async Task RenameAsync_OfAnMdxScript_WhenTheServerRefusesTheSave_Throws_AndKeepsTheName()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}?file=mdx ") ? Refused("The server is busy") : null);

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("QueryTwo", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename MDX script ""Query"" to ""QueryTwo"".", refusal.Message);
            Assert.Contains("The server is busy", refusal.Message);

            // The script is the one it was, and the server has the one it had.
            Assert.Equal("Query", script.Name);
            Assert.NotNull(server.Find("mdx", "Query"));
            Assert.Null(server.Find("mdx", "QueryTwo"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScript_WhenTheOldOneCannotBeDeleted_SaysSo_AndIsTheScriptOfTheNewName")]
        public async Task RenameAsync_OfAnMdxScript_WhenTheOldOneCannotBeDeleted_SaysSo_AndIsTheScriptOfTheNewName()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"DELETE {_scripts}/Query?") ? Refused("The server cannot delete it") : null);

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);

            var failure = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("QueryTwo", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename MDX script ""Query"" to ""QueryTwo"". The script was saved as ""QueryTwo"", but ""Query"" could not be deleted.", failure.Message);
            Assert.Contains("The server cannot delete it", failure.Message);
            Assert.NotNull(failure.InnerException);

            // The server has both, and this is the script that has the new name.
            Assert.NotNull(server.Find("mdx", "Query"));
            Assert.NotNull(server.Find("mdx", "QueryTwo"));
            Assert.Equal("QueryTwo", script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScriptGotWithoutItsContent_ReadsTheContentFirst")]
        public async Task RenameAsync_OfAnMdxScriptGotWithoutItsContent_ReadsTheContentFirst()
        {
            using var stub = Stub(out var server);

            // A script is got without its content unless it is asked for, and has none to save under the new name.
            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query");

            Assert.Null(script.Content);

            await script.RenameAsync("QueryTwo", TestContext.Current.CancellationToken);

            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx", "QueryTwo"));
            Assert.Null(server.Find("mdx", "Query"));
            Assert.Equal("QueryTwo", script.Name);
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", script.Content);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScriptGotWithoutItsContent_WhenTheContentCannotBeRead_Throws_AndKeepsTheName")]
        public async Task RenameAsync_OfAnMdxScriptGotWithoutItsContent_WhenTheContentCannotBeRead_Throws_AndKeepsTheName()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"GET {_scripts}/Query/content") ? Refused("The server is busy") : null);

            var script  = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query");
            var failure = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("QueryTwo", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename MDX script ""Query"" to ""QueryTwo"".", failure.Message);
            Assert.Contains("The server is busy", failure.Message);

            Assert.Equal("Query", script.Name);
            Assert.NotNull(server.Find("mdx", "Query"));
            Assert.Null(server.Find("mdx", "QueryTwo"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScriptTheCubeDoesNotHaveYet_SavesItUnderTheNewName_AndDeletesNothing")]
        public async Task RenameAsync_OfAnMdxScriptTheCubeDoesNotHaveYet_SavesItUnderTheNewName_AndDeletesNothing()
        {
            using var stub = Stub(out var server);

            var script = await NewScriptAsync<IEssMdxScript>(stub, "Fresh");

            Assert.Null(server.Find("mdx", "Fresh"));

            await script.RenameAsync("FreshTwo", TestContext.Current.CancellationToken);

            Assert.NotNull(server.Find("mdx", "FreshTwo"));
            Assert.Null(server.Find("mdx", "Fresh"));
            Assert.Equal("FreshTwo", script.Name);

            // There was no script of the old name to delete.
            Assert.DoesNotContain(stub.Requests, request => request.StartsWith("DELETE "));
        }

        [Theory(DisplayName = "ScriptTests - RenameAsync_OfAnMdxScript_WhenCancelledWhileTheServerSavesOrDeletes_ThrowsTheCancellation")]
        [InlineData("POST",   false, "Query")]
        [InlineData("DELETE", true,  "QueryTwo")]
        public async Task RenameAsync_OfAnMdxScript_WhenCancelledWhileTheServerSavesOrDeletes_ThrowsTheCancellation( string method, bool savedFirst, string expectedName )
        {
            // The token is cancelled as the server receives the request that is in flight, the save of the new script or the delete of the old one.
            using var cancellation = new CancellationTokenSource();

            using var stub = Stub(out var server, refuse: requestLine =>
            {
                if ( requestLine.StartsWith($"{method} {_scripts}") )
                {
                    cancellation.Cancel();
                    Thread.Sleep(500);
                }

                return null;
            });

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => script.RenameAsync("QueryTwo", cancellation.Token));

            // A rename that is cancelled after the save has the script of the new name, and the cube has both.
            Assert.Equal(expectedName, script.Name);
            Assert.Equal(savedFirst, server.Find("mdx", "QueryTwo") is not null);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfACalcScriptWhoseContentWasSetToNull_SavesNothing")]
        public async Task RenameAsync_OfACalcScriptWhoseContentWasSetToNull_SavesNothing()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = null;

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            // A content that is not there is not saved, which the server would refuse, so the rename is all that is asked of it.
            Assert.StartsWith($"POST {_scripts}/scriptops/rename ", LastOperation(stub));
            Assert.Equal("CALC ALL;", server.Content("calc", "Renamed"));
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_WhenTheContentCannotBeSaved_Throws_AndAsksTheServerToRenameNothing")]
        public async Task RenameAsync_WhenTheContentCannotBeSaved_Throws_AndAsksTheServerToRenameNothing()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"PUT {_scripts}/CalcOne?file=calc ") ? Refused("The server is busy") : null);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = "CALC DIM(Year);";

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.RenameAsync("Renamed", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to rename Calc script ""CalcOne"" to ""Renamed"".", refusal.Message);
            Assert.Contains(@"Unable to save script ""CalcOne"".", refusal.Message);
            Assert.Contains("The server is busy", refusal.Message);
            Assert.NotNull(refusal.InnerException);

            Assert.DoesNotContain(stub.Requests, request => request.Contains("/scriptops/rename"));
            Assert.Equal("CALC ALL;", server.Content("calc", "CalcOne"));
            Assert.Equal("CalcOne",   script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_TakesTheNameSizeAndModifiedTimeTheServerAnswers")]
        public async Task RenameAsync_TakesTheNameSizeAndModifiedTimeTheServerAnswers()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/scriptops/rename ") ? (HttpStatusCode.OK, @"{""name"":""Held"",""modifiedTime"":7000,""sizeInBytes"":3}") : null);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            Assert.Equal("Held", script.Name);
            Assert.Equal(3,      script.Size);
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(7000).DateTime, script.ModifiedTime);
        }

        [Theory(DisplayName = "ScriptTests - RenameAsync_WhenTheServerAnswersNoName_TakesTheNameItWasGiven")]
        [InlineData(@"{}")]
        [InlineData(@"{""modifiedTime"":7000,""sizeInBytes"":3}")]
        public async Task RenameAsync_WhenTheServerAnswersNoName_TakesTheNameItWasGiven( string answer )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/scriptops/rename ") ? (HttpStatusCode.OK, answer) : null);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            Assert.Equal("Renamed", script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_WhenTheServerAnswersNothing_KeepsWhatTheScriptHeld_AndTakesTheNameItWasGiven")]
        public async Task RenameAsync_WhenTheServerAnswersNothing_KeepsWhatTheScriptHeld_AndTakesTheNameItWasGiven()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/scriptops/rename ") ? (HttpStatusCode.OK, string.Empty) : null);

            var script   = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var modified = script.ModifiedTime;

            await script.RenameAsync("Renamed", TestContext.Current.CancellationToken);

            // The server did not rename the script, as the stub does nothing for an answer it was told to give, but the answer was not a refusal.
            Assert.Equal("Renamed", script.Name);
            Assert.Equal(9,         script.Size);
            Assert.Equal(modified,  script.ModifiedTime);
            Assert.NotNull(server.Find("calc", "CalcOne"));
        }

        [Theory(DisplayName = "ScriptTests - RenameAsync_WithoutADifferentName_Throws_AndSendsNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("CalcOne")]
        [InlineData("CALCONE")]
        public async Task RenameAsync_WithoutADifferentName_Throws_AndSendsNothing( string newName )
        {
            using var stub = Stub(out _);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);
            var before = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => script.RenameAsync(newName, TestContext.Current.CancellationToken));

            Assert.Equal("newName", exception.ParamName);
            Assert.Equal(before,    stub.Requests.Count);
            Assert.Equal("CalcOne", script.Name);
        }

        [Fact(DisplayName = "ScriptTests - RenameAsync_OfAScriptOfAnotherType_SavesItUnderTheNewNameAndDeletesTheOldOne_AsTheServerRenamesCalcScriptsOnly")]
        public async Task RenameAsync_OfAScriptOfAnotherType_SavesItUnderTheNewNameAndDeletesTheOldOne_AsTheServerRenamesCalcScriptsOnly()
        {
            using var stub = Stub(out var server);

            var cube    = await GetCubeAsync(stub);
            var mdx     = await GetScriptAsync<IEssMdxScript>(cube,    "Query",   getContent: true);
            var report  = await GetScriptAsync<IEssReportScript>(cube, "Layout",  getContent: true);
            var maxl    = await GetScriptAsync<IEssMaxlScript>(cube,   "Display", getContent: true);

            await mdx.RenameAsync("QueryTwo",     TestContext.Current.CancellationToken);
            await report.RenameAsync("LayoutTwo", TestContext.Current.CancellationToken);
            await maxl.RenameAsync("DisplayTwo",  TestContext.Current.CancellationToken);

            Assert.DoesNotContain(stub.Requests, request => request.Contains("/scriptops/rename"));

            Assert.Null(server.Find("mdx",    "Query"));
            Assert.Null(server.Find("report", "Layout"));
            Assert.Null(server.Find("maxl",   "Display"));

            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx",    "QueryTwo"));
            Assert.Equal("{ SUPALL }",                         server.Content("report", "LayoutTwo"));
            Assert.Equal("display application all;",           server.Content("maxl",   "DisplayTwo"));

            Assert.Equal("QueryTwo",   mdx.Name);
            Assert.Equal("LayoutTwo",  report.Name);
            Assert.Equal("DisplayTwo", maxl.Name);
        }

        #endregion

        #region Cancellation And Synchronous Forms

        [Fact(DisplayName = "ScriptTests - EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing()
        {
            using var stub      = Stub(out var server);
            using var cancelled = new CancellationTokenSource();

            var cube       = await GetCubeAsync(stub);
            var calc       = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");
            var pending    = await GetScriptAsync<IEssCalcScript>(cube, "Other", getContent: true);
            var permission = await calc.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);

            pending.Content = "CALC DIM(Year);";

            cancelled.Cancel();

            // A caller that cancels is told so, as it is by every other member, and not given an exception that says the call failed.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.RefreshAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.ValidateAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.ValidateSavedAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.UploadContentAsync("CALC DIM(Year);", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.CreatePermissionAsync("team", true, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.GetPermissionsAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => permission.RemoveAsync(cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => calc.RenameAsync("Renamed", cancelled.Token));

            // A script with content in memory is saved before it is renamed, so the cancellation is of that too, and nothing is saved.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.RenameAsync("Renamed", cancelled.Token));

            Assert.Equal("CALC DIM(Market);", server.Content("calc", "Other"));
            Assert.Null(server.Find("calc", "Renamed"));
            Assert.Equal("CALC ALL;", server.Content("calc", "CalcOne"));
            Assert.Equal(new[] { ("analyst", false) }, server.Permissions("CalcOne"));
        }

        [Fact(DisplayName = "ScriptTests - TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes")]
        public async Task TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes()
        {
            using var stub = Stub(out var server);

            var calc = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            Assert.Same(calc, calc.Refresh());
            Assert.StartsWith($"GET {_scripts}/CalcOne?file=calc ", stub.Requests.Last());

            calc.Validate();
            Assert.StartsWith($"POST {_scripts}/scriptops/validate?file=calc ", LastOperation(stub));

            calc.ValidateSaved();
            Assert.StartsWith($"POST {_scripts}/CalcOne/scriptops/validate?file=calc ", LastOperation(stub));

            var created = calc.CreatePermission("analyst");
            Assert.StartsWith($"POST {_scripts}/CalcOne/permissions ", LastOperation(stub));
            Assert.Equal("analyst", created.Name);

            Assert.Equal("analyst", Assert.Single(calc.GetPermissions()).Name);

            created.Remove();
            Assert.StartsWith($"DELETE {_scripts}/CalcOne/permissions/analyst?group=false ", LastOperation(stub));
            Assert.Empty(server.Permissions("CalcOne"));

            var fresh = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            fresh.UploadContent("CALC ALL;");
            Assert.StartsWith($"PUT {_scripts}/Fresh/content?file=calc ", LastOperation(stub));
            Assert.Equal("CALC ALL;", server.Content("calc", "Fresh"));

            var copied = calc.Copy<IEssCalcScript>("Copied");
            Assert.StartsWith($"POST {_scripts}/scriptops/copy ", LastOperation(stub));
            Assert.Equal("Copied",    copied.Name);
            Assert.Equal("CALC ALL;", server.Content("calc", "Copied"));

            calc.Rename("Renamed");
            Assert.StartsWith($"POST {_scripts}/scriptops/rename ", LastOperation(stub));
            Assert.Equal("Renamed", calc.Name);
            Assert.Equal("CALC ALL;", server.Content("calc", "Renamed"));
        }

        [Fact(DisplayName = "ScriptTests - TheSynchronousMembers_ThrowWhatTheAsynchronousOnesDo_WhenTheServerRefuses")]
        public async Task TheSynchronousMembers_ThrowWhatTheAsynchronousOnesDo_WhenTheServerRefuses()
        {
            using var stub = Stub(out var server);

            var cube = await GetCubeAsync(stub);
            var calc = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne", getContent: true);
            var gone = await GetScriptAsync<IEssCalcScript>(cube, "Other");

            var permission = await calc.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);

            server.Remove("calc", "Other");
            server.Roles.Remove("analyst");

            calc.Content = "INVALID";

            // The synchronous form throws the exception the asynchronous form does, and not that exception inside an aggregate one.
            static void AssertRefused( Action action, string start, string reason )
            {
                var exception = Assert.Throws<Exception>(action);

                Assert.StartsWith(start, exception.Message);
                Assert.Contains(reason, exception.Message);
                Assert.NotNull(exception.InnerException);
            }

            AssertRefused(() => gone.Refresh(),                     @"Unable to refresh Calc script ""Other"".",                          "does not exist");
            AssertRefused(() => calc.Validate(),                    @"Unable to validate Calc script ""CalcOne"".",                       "Invalid Calc Script syntax");
            AssertRefused(() => gone.ValidateSaved(),               @"Unable to validate the saved Calc script ""Other"".",               "does not exist");
            AssertRefused(() => calc.UploadContent("CALC ALL;"),    @"Unable to upload content to Calc script ""CalcOne"".",              "is not locked");
            AssertRefused(() => calc.CreatePermission("viewer"),    @"Unable to give user viewer a permission on calc script ""CalcOne"".", "has insufficient privilege");
            AssertRefused(() => calc.CreatePermission("guests", true), @"Unable to give group guests a permission on calc script ""CalcOne"".", "has insufficient privilege");
            AssertRefused(() => gone.GetPermissions(),              @"Unable to get the permissions on calc script ""Other"".",           "does not exist");
            AssertRefused(() => permission.Remove(),                @"Unable to remove the permission of user analyst on calc script ""CalcOne"".", "does not exist");
            AssertRefused(() => gone.Rename("Renamed"),             @"Unable to rename Calc script ""Other"" to ""Renamed"".",              "does not exist");
            AssertRefused(() => gone.Copy<IEssCalcScript>("Copied"), @"Unable to copy Calc script ""Other"" to ""Copied"".",                "does not exist");
        }

        [Fact(DisplayName = "ScriptTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            using var stub = Stub(out _);

            var calc   = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);
            var listed = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "Other");
            var fresh  = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");
            var mdx    = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query");

            // A caller on a window's thread would never be given the thread back for anything awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                calc.Refresh();
                calc.Validate();
                calc.ValidateSaved();
                fresh.UploadContent("CALC ALL;");

                var permission = calc.CreatePermission("analyst");

                calc.GetPermissions();
                permission.Remove();

                // One with content in memory saves it before the server renames it, and one without has the server rename it as the first thing.
                // A calc script is copied by the server, and a script of another type is read, checked for the name and saved.
                calc.Copy<IEssCalcScript>("CalcCopy");
                listed.Copy<IEssCalcScript>("OtherCopy");
                mdx.Copy<IEssMdxScript>("QueryCopy");

                calc.Rename("Renamed");
                listed.Rename("OtherRenamed");
            });
        }

        [Theory(DisplayName = "ScriptTests - SaveAsync_WhenCancelledWhileTheServerSavesIt_ThrowsTheCancellation_AsDoesACalcRenameThatSavesFirst")]
        [InlineData(true)]
        [InlineData(false)]
        public async Task SaveAsync_WhenCancelledWhileTheServerSavesIt_ThrowsTheCancellation_AsDoesACalcRenameThatSavesFirst( bool exists )
        {
            // The token is cancelled as the server receives the request that saves the script, which is the one that is in flight.
            using var cancellation = new CancellationTokenSource();

            var name   = exists ? "CalcOne" : "Fresh";
            var saving = exists ? $"PUT {_scripts}/CalcOne?file=calc " : $"POST {_scripts}?file=calc ";

            using var stub = Stub(out var server, refuse: requestLine =>
            {
                if ( requestLine.StartsWith(saving) )
                {
                    cancellation.Cancel();
                    Thread.Sleep(500);
                }

                return null;
            });

            var cube   = await GetCubeAsync(stub);
            var script = exists ? await GetScriptAsync<IEssCalcScript>(cube, name, getContent: true) : await NewScriptAsync<IEssCalcScript>(stub, name);

            script.Content = "CALC DIM(Year);";

            if ( exists )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => script.RenameAsync("Renamed", cancellation.Token));
            else
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => script.SaveAsync(cancellation.Token));

            Assert.Equal(name, script.Name);
        }

        #endregion

        #region Copy

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfACalcScript_AsksTheServerToCopyIt_AndTheCopyHasTheContentButNotThePermissions")]
        public async Task CopyAsync_OfACalcScript_AsksTheServerToCopyIt_AndTheCopyHasTheContentButNotThePermissions()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            await script.CreatePermissionAsync("analyst", false, TestContext.Current.CancellationToken);

            var modified = script.ModifiedTime;
            var before   = stub.Requests.Count;

            var copy = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            // A script with no content in memory has nothing to save, so the copy is the one request.
            var request = Assert.Single(stub.Requests.Skip(before));

            Assert.StartsWith($"POST {_scripts}/scriptops/copy ", request);
            Assert.True(JToken.DeepEquals(new JObject { ["from"] = "CalcOne", ["to"] = "Copied" }, JObject.Parse(Body(request))));

            // The copy is a script of its own that has what the server copied, which is the content and not the permissions.
            Assert.NotSame(script, copy);
            Assert.Equal("Copied", copy.Name);
            Assert.Equal(9,        copy.Size);
            Assert.Null(copy.Content);
            Assert.NotEqual(modified, copy.ModifiedTime);
            Assert.Equal("CALC ALL;", server.Content("calc", "Copied"));
            Assert.Empty(server.Permissions("Copied"));

            // The script that was copied is as it was.
            Assert.Equal("CalcOne", script.Name);
            Assert.Equal(modified,  script.ModifiedTime);
            Assert.Equal("CALC ALL;", server.Content("calc", "CalcOne"));
            Assert.Equal(new[] { ("analyst", false) }, server.Permissions("CalcOne"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_SendsTheNameTheScriptHas_AndTheServerMatchesItWithoutRegardToCase")]
        public async Task CopyAsync_SendsTheNameTheScriptHas_AndTheServerMatchesItWithoutRegardToCase()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            script.Name = "calcone";

            var copy = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            Assert.True(JToken.DeepEquals(new JObject { ["from"] = "calcone", ["to"] = "Copied" }, JObject.Parse(Body(LastOperation(stub)))));

            Assert.Equal("CALC ALL;", server.Content("calc", "Copied"));
            Assert.Equal("Copied",    copy.Name);
            Assert.Equal("calcone",   script.Name);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptWhoseContentIsAsTheServerHoldsIt_OrHasNone_AsksTheServerAndSavesNothing")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CopyAsync_OfACalcScriptWhoseContentIsAsTheServerHoldsIt_OrHasNone_AsksTheServerAndSavesNothing( bool getContent )
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent);
            var before = stub.Requests.Count;

            var copy = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            Assert.StartsWith($"POST {_scripts}/scriptops/copy ", Assert.Single(stub.Requests.Skip(before)));

            // The copy holds the content this script holds, which is the content the server copied, or none.
            Assert.Equal(getContent ? "CALC ALL;" : null, copy.Content);
            Assert.Equal(getContent ? "CALC ALL;" : null, script.Content);
            Assert.Equal("CALC ALL;", server.Content("calc", "Copied"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptThatWasUploadedSince_AsksTheServerAndSavesNothing")]
        public async Task CopyAsync_OfACalcScriptThatWasUploadedSince_AsksTheServerAndSavesNothing()
        {
            using var stub = Stub(out var server);

            var script = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            await script.UploadContentAsync("CALC ALL;", TestContext.Current.CancellationToken);

            var before = stub.Requests.Count;

            var copy = await script.CopyAsync<IEssCalcScript>("FreshTwo", TestContext.Current.CancellationToken);

            Assert.StartsWith($"POST {_scripts}/scriptops/copy ", Assert.Single(stub.Requests.Skip(before)));
            Assert.Equal("CALC ALL;", server.Content("calc", "FreshTwo"));
            Assert.Equal("CALC ALL;", copy.Content);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptWithContentChangedInMemory_SavesThatContentUnderTheNewName_AndLeavesTheOriginalAlone")]
        [InlineData("CALC DIM(Year);")]
        [InlineData("calc all;")]
        public async Task CopyAsync_OfACalcScriptWithContentChangedInMemory_SavesThatContentUnderTheNewName_AndLeavesTheOriginalAlone( string content )
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = content;

            var before = stub.Requests.Count;
            var copy   = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            // The copy has the content as this script holds it, which the server has not got, so the server is not asked to copy.
            Assert.DoesNotContain(stub.Requests.Skip(before), request => request.Contains("/scriptops/copy"));
            Assert.Contains(stub.Requests.Skip(before), request => request.StartsWith($"POST {_scripts}?file=calc "));

            Assert.Equal(content, server.Content("calc", "Copied"));
            Assert.Equal(content, copy.Content);
            Assert.Equal("Copied", copy.Name);

            // The script that was copied is as it was, on the server and in memory.
            Assert.Equal("CALC ALL;", server.Content("calc", "CalcOne"));
            Assert.Equal(content,     script.Content);
            Assert.Equal("CalcOne",   script.Name);
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptTheCubeDoesNotHaveYet_SavesTheCopyOnly")]
        public async Task CopyAsync_OfACalcScriptTheCubeDoesNotHaveYet_SavesTheCopyOnly()
        {
            using var stub = Stub(out var server);

            var script = await NewScriptAsync<IEssCalcScript>(stub, "Fresh");

            script.Content = "CALC ALL;";

            var copy = await script.CopyAsync<IEssCalcScript>("FreshTwo", TestContext.Current.CancellationToken);

            Assert.DoesNotContain(stub.Requests, request => request.Contains("/scriptops/copy"));

            Assert.Equal("CALC ALL;", server.Content("calc", "FreshTwo"));
            Assert.Null(server.Find("calc", "Fresh"));
            Assert.Equal("FreshTwo", copy.Name);
            Assert.Equal("Fresh",    script.Name);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptOntoOneThatExists_ThrowsWithTheServersMessage_AndLosesNothing")]
        [InlineData("Other")]
        [InlineData("other")]
        public async Task CopyAsync_OfACalcScriptOntoOneThatExists_ThrowsWithTheServersMessage_AndLosesNothing( string newName )
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssCalcScript>(newName, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to copy Calc script ""CalcOne"" to ""{newName}"".", refusal.Message);
            Assert.Contains("already exists", refusal.Message);
            Assert.NotNull(refusal.InnerException);

            Assert.Equal("CALC DIM(Market);", server.Content("calc", "Other"));
            Assert.Equal("CALC ALL;",         server.Content("calc", "CalcOne"));
            Assert.Equal("CalcOne",           script.Name);
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptWithContentChangedInMemory_OntoOneThatExists_IsRefused_AndLosesNothing")]
        public async Task CopyAsync_OfACalcScriptWithContentChangedInMemory_OntoOneThatExists_IsRefused_AndLosesNothing()
        {
            // The server saves over a script of the same name and answers success, so the library does not save over one.
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = "CALC DIM(Year);";

            var before  = stub.Requests.Count;
            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssCalcScript>("other", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to copy Calc script ""CalcOne"" to ""other"".", refusal.Message);
            Assert.Contains(@"The cube already has a script of the same type named ""other"".", refusal.Message);

            Assert.All(stub.Requests.Skip(before), request => Assert.StartsWith("GET ", request));
            Assert.Equal("CALC DIM(Market);", server.Content("calc", "Other"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage_AndCreatesNothing")]
        public async Task CopyAsync_OfAScriptThatIsNotThere_ThrowsWithTheServersMessage_AndCreatesNothing()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "Other");

            server.Remove("calc", "Other");

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to copy Calc script ""Other"" to ""Copied"".", refusal.Message);
            Assert.Contains("does not exist", refusal.Message);

            Assert.Null(server.Find("calc", "Copied"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_ToANameTheServerDoesNotTake_ThrowsWithTheServersMessage_AndCreatesNothing")]
        public async Task CopyAsync_ToANameTheServerDoesNotTake_ThrowsWithTheServersMessage_AndCreatesNothing()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssCalcScript>("Copied.csc", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to copy Calc script ""CalcOne"" to ""Copied.csc"".", refusal.Message);
            Assert.Contains("File name contains an invalid special character.", refusal.Message);

            Assert.Null(server.Find("calc", "Copied.csc"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_TakesTheNameSizeAndModifiedTimeTheServerAnswers")]
        public async Task CopyAsync_TakesTheNameSizeAndModifiedTimeTheServerAnswers()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/scriptops/copy ") ? (HttpStatusCode.OK, @"{""name"":""Held"",""modifiedTime"":7000,""sizeInBytes"":3}") : null);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var copy   = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            Assert.Equal("Held", copy.Name);
            Assert.Equal(3,      copy.Size);
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(7000).DateTime, copy.ModifiedTime);

            // The script that was copied has the name it had.
            Assert.Equal("CalcOne", script.Name);
            Assert.Equal(9,         script.Size);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_WhenTheServerAnswersNoName_TakesTheNameItWasGiven")]
        [InlineData(@"{}")]
        [InlineData(@"{""name"":""""}")]
        [InlineData(@"{""modifiedTime"":7000,""sizeInBytes"":3}")]
        [InlineData(@"")]
        public async Task CopyAsync_WhenTheServerAnswersNoName_TakesTheNameItWasGiven( string answer )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}/scriptops/copy ") ? (HttpStatusCode.OK, answer) : null);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne");
            var copy   = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            Assert.Equal("Copied",  copy.Name);
            Assert.Equal("CalcOne", script.Name);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_WithoutADifferentName_Throws_AndSendsNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("CalcOne")]
        [InlineData("CALCONE")]
        public async Task CopyAsync_WithoutADifferentName_Throws_AndSendsNothing( string newName )
        {
            using var stub = Stub(out _);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);
            var before = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => script.CopyAsync<IEssCalcScript>(newName, TestContext.Current.CancellationToken));

            Assert.Equal("newName", exception.ParamName);
            Assert.Equal(before,    stub.Requests.Count);
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfAScriptOfAnotherType_SavesItUnderTheNewName_AndKeepsTheOriginal_AsTheServerCopiesCalcScriptsOnly")]
        public async Task CopyAsync_OfAScriptOfAnotherType_SavesItUnderTheNewName_AndKeepsTheOriginal_AsTheServerCopiesCalcScriptsOnly()
        {
            using var stub = Stub(out var server);

            var cube   = await GetCubeAsync(stub);
            var mdx    = await GetScriptAsync<IEssMdxScript>(cube,    "Query",   getContent: true);
            var report = await GetScriptAsync<IEssReportScript>(cube, "Layout",  getContent: true);
            var maxl   = await GetScriptAsync<IEssMaxlScript>(cube,   "Display", getContent: true);

            var mdxCopy    = await mdx.CopyAsync<IEssMdxScript>("QueryTwo",       TestContext.Current.CancellationToken);
            var reportCopy = await report.CopyAsync<IEssReportScript>("LayoutTwo", TestContext.Current.CancellationToken);
            var maxlCopy   = await maxl.CopyAsync<IEssMaxlScript>("DisplayTwo",   TestContext.Current.CancellationToken);

            Assert.DoesNotContain(stub.Requests, request => request.Contains("/scriptops/copy"));

            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx",    "QueryTwo"));
            Assert.Equal("{ SUPALL }",                         server.Content("report", "LayoutTwo"));
            Assert.Equal("display application all;",           server.Content("maxl",   "DisplayTwo"));

            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx",    "Query"));
            Assert.Equal("{ SUPALL }",                         server.Content("report", "Layout"));
            Assert.Equal("display application all;",           server.Content("maxl",   "Display"));

            Assert.Equal(new[] { "QueryTwo", "LayoutTwo", "DisplayTwo" }, new[] { mdxCopy.Name, reportCopy.Name, maxlCopy.Name });
            Assert.Equal(new[] { "Query",    "Layout",    "Display" },    new[] { mdx.Name,     report.Name,     maxl.Name });
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", mdxCopy.Content);
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfAScriptGotWithoutItsContent_ReadsTheContentFirst")]
        public async Task CopyAsync_OfAScriptGotWithoutItsContent_ReadsTheContentFirst()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query");

            Assert.Null(script.Content);

            var before = stub.Requests.Count;
            var copy   = await script.CopyAsync<IEssMdxScript>("QueryTwo", TestContext.Current.CancellationToken);

            var requests = stub.Requests.Skip(before).ToList();

            Assert.StartsWith($"GET {_scripts}/Query/content", requests[0]);
            Assert.Contains(requests, request => request.StartsWith($"POST {_scripts}?file=mdx "));

            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", server.Content("mdx", "QueryTwo"));
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", copy.Content);
            Assert.Equal("SELECT {} ON 0 FROM [Sample.Basic]", script.Content);
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfAScriptGotWithoutItsContent_WhenTheContentCannotBeRead_Throws_AndCreatesNothing")]
        public async Task CopyAsync_OfAScriptGotWithoutItsContent_WhenTheContentCannotBeRead_Throws_AndCreatesNothing()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"GET {_scripts}/Query/content") ? Refused("The server is busy") : null);

            var script  = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query");
            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssMdxScript>("QueryTwo", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to copy MDX script ""Query"" to ""QueryTwo"".", refusal.Message);
            Assert.Contains("The server is busy", refusal.Message);

            Assert.Null(server.Find("mdx", "QueryTwo"));
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_OfAnMdxScriptOntoOneThatExists_IsRefused_AndLosesNothing")]
        [InlineData("QueryTwo")]
        [InlineData("querytwo")]
        public async Task CopyAsync_OfAnMdxScriptOntoOneThatExists_IsRefused_AndLosesNothing( string newName )
        {
            // The server saves over a script of the same name and answers success, so the library does not save over one.
            using var stub = Stub(out var server);

            server.Write("mdx", "QueryTwo", "SELECT 2");

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);
            var before = stub.Requests.Count;

            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssMdxScript>(newName, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to copy MDX script ""Query"" to ""{newName}"".", refusal.Message);
            Assert.Contains($@"The cube already has a script of the same type named ""{newName}"".", refusal.Message);

            Assert.All(stub.Requests.Skip(before), request => Assert.StartsWith("GET ", request));
            Assert.Equal("SELECT 2", server.Content("mdx", "QueryTwo"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfAnMdxScript_WhenTheServerRefusesTheSave_Throws_AndTheOriginalIsAsItWas")]
        public async Task CopyAsync_OfAnMdxScript_WhenTheServerRefusesTheSave_Throws_AndTheOriginalIsAsItWas()
        {
            using var stub = Stub(out var server, refuse: requestLine => requestLine.StartsWith($"POST {_scripts}?file=mdx ") ? Refused("The server is busy") : null);

            var script  = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: true);
            var refusal = await Assert.ThrowsAsync<Exception>(() => script.CopyAsync<IEssMdxScript>("QueryTwo", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to copy MDX script ""Query"" to ""QueryTwo"".", refusal.Message);
            Assert.Contains("The server is busy", refusal.Message);
            Assert.NotNull(refusal.InnerException);

            Assert.Null(server.Find("mdx", "QueryTwo"));
            Assert.Equal("Query", script.Name);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_WhenCancelledWhileTheServerCopiesOrSaves_ThrowsTheCancellation")]
        [InlineData(true)]
        [InlineData(false)]
        public async Task CopyAsync_WhenCancelledWhileTheServerCopiesOrSaves_ThrowsTheCancellation( bool calc )
        {
            // The token is cancelled as the server receives the request that is in flight, the copy of a calc script or the save of another type.
            using var cancellation = new CancellationTokenSource();

            var inFlight = calc ? $"POST {_scripts}/scriptops/copy " : $"POST {_scripts}?file=mdx ";

            using var stub = Stub(out var server, refuse: requestLine =>
            {
                if ( requestLine.StartsWith(inFlight) )
                {
                    cancellation.Cancel();
                    Thread.Sleep(500);
                }

                return null;
            });

            var cube = await GetCubeAsync(stub);

            if ( calc )
            {
                var script = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne");

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => script.CopyAsync<IEssCalcScript>("Copied", cancellation.Token));

                Assert.Equal("CalcOne", script.Name);
            }
            else
            {
                var script = await GetScriptAsync<IEssMdxScript>(cube, "Query", getContent: true);

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => script.CopyAsync<IEssMdxScript>("QueryTwo", cancellation.Token));

                Assert.Equal("Query", script.Name);
            }
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_OfACalcScriptWhoseContentWasSetToNull_AsksTheServerAndSavesNothing")]
        public async Task CopyAsync_OfACalcScriptWhoseContentWasSetToNull_AsksTheServerAndSavesNothing()
        {
            using var stub = Stub(out var server);

            var script = await GetScriptAsync<IEssCalcScript>(await GetCubeAsync(stub), "CalcOne", getContent: true);

            script.Content = null;

            var before = stub.Requests.Count;
            var copy   = await script.CopyAsync<IEssCalcScript>("Copied", TestContext.Current.CancellationToken);

            // A content that is not there is not saved, which the server would refuse, and is not read, so the copy is all that is asked of the server.
            Assert.StartsWith($"POST {_scripts}/scriptops/copy ", Assert.Single(stub.Requests.Skip(before)));

            Assert.Equal("CALC ALL;", server.Content("calc", "Copied"));
            Assert.Null(copy.Content);
            Assert.Null(script.Content);
        }

        [Theory(DisplayName = "ScriptTests - CopyAsync_WhenCancelledWhileTheServerListsTheScriptsOrGivesTheContent_GivesUpAtOnce_AndSavesNothing")]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CopyAsync_WhenCancelledWhileTheServerListsTheScriptsOrGivesTheContent_GivesUpAtOnce_AndSavesNothing( bool readingContent )
        {
            // The token is cancelled as the server receives the request that is in flight, which is the one that reads the content of a script that
            // was got without it, or the one that lists the scripts to see whether the cube has the name. The server holds that request until the
            // test lets it go, so a call that does not pass the token on is still waiting for it.
            using var cancellation = new CancellationTokenSource();
            using var gate         = new ManualResetEventSlim(false);

            var armed    = false;
            var inFlight = readingContent ? $"GET {_scripts}/Query/content" : $"GET {_scripts}?file=mdx ";

            using var stub = Stub(out var server, refuse: requestLine =>
            {
                if ( armed && requestLine.StartsWith(inFlight) )
                {
                    cancellation.Cancel();
                    gate.Wait(TimeSpan.FromSeconds(10));
                }

                return null;
            });

            var script = await GetScriptAsync<IEssMdxScript>(await GetCubeAsync(stub), "Query", getContent: !readingContent);
            var before = stub.Requests.Count;

            armed = true;

            var copying  = script.CopyAsync<IEssMdxScript>("QueryTwo", cancellation.Token);
            var finished = await Task.WhenAny(copying, Task.Delay(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));

            gate.Set();

            Assert.Same(copying, finished);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => copying);

            Assert.DoesNotContain(stub.Requests.Skip(before), request => request.StartsWith("POST ") || request.StartsWith("PUT "));
            Assert.Null(server.Find("mdx", "QueryTwo"));
        }

        [Fact(DisplayName = "ScriptTests - CopyAsync_AsAScriptOfAnotherType_Throws_AndSendsNothing")]
        public async Task CopyAsync_AsAScriptOfAnotherType_Throws_AndSendsNothing()
        {
            using var stub = Stub(out var server);

            var cube = await GetCubeAsync(stub);
            var calc = await GetScriptAsync<IEssCalcScript>(cube, "CalcOne", getContent: true);
            var mdx  = await GetScriptAsync<IEssMdxScript>(cube,  "Query",   getContent: true);
            var more = stub.Requests.Count;

            // The server would make the copy all the same, which the caller would have no script of.
            var asMdx  = await Assert.ThrowsAsync<InvalidCastException>(() => calc.CopyAsync<IEssMdxScript>("Copied",    TestContext.Current.CancellationToken));
            var asCalc = await Assert.ThrowsAsync<InvalidCastException>(() => mdx.CopyAsync<IEssCalcScript>("QueryTwo", TestContext.Current.CancellationToken));

            Assert.Equal("A Calc script cannot be copied as a IEssMdxScript.",  asMdx.Message);
            Assert.Equal("A MDX script cannot be copied as a IEssCalcScript.", asCalc.Message);

            Assert.Equal(more, stub.Requests.Count);
            Assert.Null(server.Find("calc", "Copied"));
            Assert.Null(server.Find("mdx",  "QueryTwo"));
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gets the cube Basic of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the script of the name and type from the cube.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="name">The name of the script.</param>
        /// <param name="getContent">Whether to get the content too, which a listed script does not have.</param>
        private static Task<T> GetScriptAsync<T>( IEssCube cube, string name, bool getContent = false ) where T : class, IEssScript =>
            cube.GetScriptAsync<T>(name, getContent, TestContext.Current.CancellationToken);

        /// <summary>
        /// Makes a script that the cube does not have yet, which is only in memory until something saves or uploads it.
        /// </summary>
        /// <param name="stub">The stub.</param>
        /// <param name="name">The name of the script.</param>
        private static async Task<T> NewScriptAsync<T>( LoopbackEssbaseStub stub, string name ) where T : class, IEssScript =>
            await (await GetCubeAsync(stub)).CreateScriptAsync<T>(name, string.Empty, false, TestContext.Current.CancellationToken);

        /// <summary>
        /// Shows that the details of a script of the type are got again by its type, from the server's change to it.
        /// </summary>
        private static async Task AssertRefreshedAsync<T>( LoopbackEssbaseStub stub, Server server, IEssCube cube, string name, string file ) where T : class, IEssScript
        {
            var script = await GetScriptAsync<T>(cube, name);
            var before = script.ModifiedTime;

            server.Write(file, name, "changed on the server");

            var refreshed = await script.RefreshAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_scripts}/{name}?file={file} ", stub.Requests.Last());

            Assert.Same(script, refreshed);
            Assert.Equal("changed on the server".Length, script.Size);
            Assert.NotEqual(before, script.ModifiedTime);
            Assert.Equal(name, script.Name);
        }

        /// <summary>
        /// Returns the body of a request, as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns the last request that was not a get, which is the change a test asked for.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static string LastOperation( LoopbackEssbaseStub stub ) => stub.Requests.Last(request => !request.StartsWith("GET "));

        /// <summary>
        /// Returns a refusal as the server words one, which is HTTP 400 and a message.
        /// </summary>
        /// <param name="message">The message.</param>
        private static (HttpStatusCode StatusCode, string Body) Refused( string message ) =>
            (HttpStatusCode.BadRequest, new JObject { ["errorMessage"] = message }.ToString(Formatting.None));

        /// <summary>
        /// What the stub's server holds, which changes as the server's would.
        /// </summary>
        private sealed class Server
        {
            private readonly Dictionary<string, List<Script>>                _scripts     = new Dictionary<string, List<Script>>(StringComparer.Ordinal);
            private readonly Dictionary<string, List<(string, bool)>>        _permissions = new Dictionary<string, List<(string, bool)>>(StringComparer.OrdinalIgnoreCase);
            private          long                                            _clock       = 1_000;

            /// <summary>
            /// The users and groups the stub knows, by the role the application gives each.
            /// </summary>
            public Dictionary<string, string> Roles { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["analyst"] = "db_update",
                ["zed"]     = "db_update",
                ["viewer"]  = "db_access",
                ["boss"]    = "db_manager",
                ["team"]    = "db_update",
                ["guests"]  = "db_access",
                ["owners"]  = "db_manager",
            };

            /// <summary>
            /// The names of the groups among them.
            /// </summary>
            public HashSet<string> Groups { get; } = new HashSet<string>(StringComparer.Ordinal) { "team", "guests", "owners" };

            /// <summary>
            /// The names of the scripts that are locked by the signed-on user.
            /// </summary>
            public HashSet<string> Locked { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            /// <summary>
            /// Whether the outline of the cube is empty.
            /// </summary>
            public bool OutlineIsEmpty { get; set; }

            public Server()
            {
                Write("calc",   "CalcOne", "CALC ALL;");
                Write("calc",   "Other",   "CALC DIM(Market);");
                Write("mdx",    "Query",   "SELECT {} ON 0 FROM [Sample.Basic]");
                Write("report", "Layout",  "{ SUPALL }");
                Write("maxl",   "Display", "display application all;");
            }

            /// <summary>
            /// Returns the scripts of a type, which is a calc, mdx, report or maxl script.
            /// </summary>
            public List<Script> Of( string type ) => _scripts.TryGetValue(type, out var scripts) ? scripts : _scripts[type] = new List<Script>();

            /// <summary>
            /// Returns the script of the name, matched without regard to case, or null.
            /// </summary>
            public Script Find( string type, string name ) => Of(type).FirstOrDefault(script => string.Equals(script.Name, name, StringComparison.OrdinalIgnoreCase));

            /// <summary>
            /// Saves the content as the script of the name, which is a new script if there is none, and sets its size and modified time.
            /// </summary>
            public Script Write( string type, string name, string content, long? size = null )
            {
                var script = Find(type, name);

                if ( script is null )
                    Of(type).Add(script = new Script { Name = name });

                script.Content = content;
                script.Size    = size ?? Encoding.UTF8.GetByteCount(content);
                script.Time    = ++_clock;

                return script;
            }

            /// <summary>
            /// Returns the content the server holds for the script.
            /// </summary>
            public string Content( string type, string name ) => Find(type, name)?.Content;

            /// <summary>
            /// Returns the modified time the server holds for the script.
            /// </summary>
            public long Time( string type, string name ) => Find(type, name).Time;

            /// <summary>
            /// Removes the script, and the permissions on it.
            /// </summary>
            public void Remove( string type, string name )
            {
                Of(type).RemoveAll(script => string.Equals(script.Name, name, StringComparison.OrdinalIgnoreCase));

                if ( type == "calc" )
                    _permissions.Remove(name);
            }

            /// <summary>
            /// Renames the calc script, which keeps its content, its permissions and its modified time.
            /// </summary>
            public Script Rename( string from, string to )
            {
                var script = Find("calc", from);

                if ( _permissions.Remove(script.Name, out var permissions) )
                    _permissions[to] = permissions;

                script.Name = to;

                return script;
            }

            /// <summary>
            /// Stores a permission, once.
            /// </summary>
            public void Permit( string script, string id, bool group )
            {
                if ( !_permissions.TryGetValue(script, out var permissions) )
                    _permissions[script] = permissions = new List<(string, bool)>();

                if ( !permissions.Contains((id, group)) )
                    permissions.Add((id, group));
            }

            /// <summary>
            /// Removes a permission, if there is one.
            /// </summary>
            public void Revoke( string script, string id, bool group )
            {
                if ( _permissions.TryGetValue(script, out var permissions) )
                    permissions.Remove((id, group));
            }

            /// <summary>
            /// Returns the permissions stored on the script, by the ID of the user or group and whether it is a group's, users first and
            /// then groups, as the server lists them, whichever it was given first.
            /// </summary>
            public (string Id, bool Group)[] Permissions( string script ) => _permissions.TryGetValue(script, out var permissions) ? permissions.OrderBy(permission => permission.Item2).ToArray() : Array.Empty<(string, bool)>();

            /// <summary>
            /// A script the server holds.
            /// </summary>
            public sealed class Script
            {
                public string Name    { get; set; }
                public string Content { get; set; }
                public long   Size    { get; set; }
                public long   Time    { get; set; }
            }
        }

        /// <summary>
        /// Returns a stub of a server that has the application Sample with the cube Basic, which has a script of each type, the users analyst
        /// (who may update the cube, as may zed), viewer (who may only read it), boss (who manages it) and the groups team (who may update
        /// it), guests (who may only read it) and owners (who manage it), and answers for them as the server does. It matches the name of a
        /// script without regard to case, except when it checks a saved script. It refuses an upload over a script that is not locked by the
        /// user with HTTP 400, and releases the lock when it takes one. It refuses a permission for a user or group that may only read the
        /// cube, answers one for a user or group that manages it without storing it, and refuses a user or group it does not have, or has as
        /// the other kind, with HTTP 400. It copies a calc script with its content and none of its permissions. It lists the permissions users first and then groups. It removes a permission without complaint
        /// when there is none. It checks content only for a marker of invalid content, an empty outline and the types it does not check,
        /// which is as much as the live tests found it does for these.
        /// </summary>
        /// <param name="server">What the stub holds, which changes as the stub's server does.</param>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        private static LoopbackEssbaseStub Stub( out Server server, Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null )
        {
            var held = server = new Server();

            LoopbackEssbaseStub stub = null;

            string Received()
            {
                // The request being answered is the last the stub has kept, and the tests send one at a time.
                lock ( stub.Requests )
                {
                    var request = stub.Requests.Last();

                    return request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);
                }
            }

            long ReceivedLength()
            {
                lock ( stub.Requests )
                    return Regex.Match(stub.Requests.Last(), @"Content-Length: (\d+)", RegexOptions.IgnoreCase) is { Success: true } length ? long.Parse(length.Groups[1].Value) : 0;
            }

            string Details( Server.Script script ) => new JObject { ["name"] = script.Name, ["modifiedTime"] = script.Time, ["sizeInBytes"] = script.Size }.ToString(Formatting.None);

            (HttpStatusCode, string) Missing( string name ) => Refused($"Script '{name}' does not exist in 'Sample'-'Basic'");

            // What the server says of content it is asked to check, or null when it accepts it.
            string Check( string type, string content )
            {
                if ( string.IsNullOrEmpty(content) )
                    return "Script content is null or empty";

                if ( type == "maxl" )
                    return "Specified operation is not supported";

                if ( held.OutlineIsEmpty )
                    return "Database Outline Is Empty";

                if ( type == "report" )
                    return null;

                if ( content.Contains("INVALID") )
                    return type == "calc" ? "Invalid Calc Script syntax [CALC ALLL]" : "Syntax error in input MDX query on line 1 at token 'WHERE'";

                return null;
            }

            stub = new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine =>
                {
                    if ( refuse?.Invoke(requestLine) is { } refusal )
                        return refusal;

                    var parts  = requestLine.Split(' ');
                    var method = parts[0];
                    var path   = parts[1].Split('?')[0].Substring(_basePath.Length);
                    var query  = parts[1].IndexOf('?') < 0
                        ? new Dictionary<string, string>()
                        : parts[1].Substring(parts[1].IndexOf('?') + 1).Split('&').Select(pair => pair.Split('=')).ToDictionary(pair => pair[0], pair => pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : string.Empty);

                    // The server takes the type of a script in either case, as the library asks for it in both.
                    var type = query.TryGetValue("file", out var file) ? file.ToLowerInvariant() : "calc";

                    if ( method == "GET" && path == "/applications/Sample" )
                        return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                    if ( method == "GET" && path == "/applications/Sample/databases/Basic" )
                        return (HttpStatusCode.OK, @"{""name"":""Basic"",""application"":""Sample"",""status"":""started""}");

                    if ( method == "POST" && path == "/applications/Sample/databases/Basic/locks/objects/lock" )
                    {
                        var body = JObject.Parse(Received());

                        held.Locked.Add((string)body["name"]);

                        return (HttpStatusCode.OK, new JObject { ["name"] = body["name"], ["type"] = body["type"], ["user"] = "admin", ["time"] = 1 }.ToString(Formatting.None));
                    }

                    if ( Regex.Match(path, @"^/applications/Sample/databases/Basic/scripts(?:/(?<name>[^/]+)(?:/(?<rest>.+))?)?$") is not { Success: true } match )
                        return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");

                    var name = match.Groups["name"].Success ? Uri.UnescapeDataString(match.Groups["name"].Value) : null;
                    var rest = match.Groups["rest"].Success ? match.Groups["rest"].Value : null;

                    if ( name is null )
                    {
                        if ( method == "GET" )
                            return (HttpStatusCode.OK, new JObject { ["items"] = new JArray(held.Of(type).Select(entry => JObject.Parse(Details(entry)))) }.ToString(Formatting.None));

                        // Saving a script that is new, which is as much as the live tests found of it.
                        if ( method == "POST" )
                        {
                            var created = JObject.Parse(Received());

                            return (HttpStatusCode.OK, Details(held.Write(type, (string)created["name"], (string)created["content"] ?? string.Empty)));
                        }

                        return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
                    }

                    // Renaming a calc script, which the server finds without a type. It keeps the content, the permissions and the modified
                    // time, and refuses a script it does not have and a name it has already.
                    if ( method == "POST" && name == "scriptops" && rest == "rename" )
                    {
                        var body = JObject.Parse(Received());
                        var from = (string)body["from"];
                        var to   = (string)body["to"];

                        if ( held.Find("calc", from) is null )
                            return Missing(from);

                        // The server refuses a script that is locked, by the user too.
                        if ( held.Locked.Contains(from) )
                            return (HttpStatusCode.BadRequest, new JObject { ["errorMessage"] = $"Object [{from}] is locked by user [admin]", ["errorCode"] = 1053012 }.ToString(Formatting.None));

                        if ( to.EndsWith(".csc", StringComparison.OrdinalIgnoreCase) )
                            return Refused("File name contains an invalid special character.");

                        if ( held.Find("calc", to) is not null )
                            return Refused($"Script '{to}' already exists in 'Sample'-'Basic'");

                        return (HttpStatusCode.OK, Details(held.Rename(from, to)));
                    }

                    // Copying a calc script, which the server finds without a type. The copy has the content of the script and none of its
                    // permissions, and the server refuses a script it does not have and a name it has already.
                    if ( method == "POST" && name == "scriptops" && rest == "copy" )
                    {
                        var body = JObject.Parse(Received());
                        var from = (string)body["from"];
                        var to   = (string)body["to"];

                        if ( held.Find("calc", from) is not { } source )
                            return Missing(from);

                        if ( to.EndsWith(".csc", StringComparison.OrdinalIgnoreCase) )
                            return Refused("File name contains an invalid special character.");

                        if ( held.Find("calc", to) is not null )
                            return Refused($"Script '{to}' already exists in 'Sample'-'Basic'");

                        return (HttpStatusCode.OK, Details(held.Write("calc", to, source.Content)));
                    }

                    // Checking the content that comes with the request.
                    if ( method == "POST" && name == "scriptops" && rest == "validate" )
                        return Check(type, (string)JObject.Parse(Received())["content"]) is { } invalid ? Refused(invalid) : (HttpStatusCode.OK, string.Empty);

                    // Checking a saved script, which the server does for calc scripts and matches by case.
                    if ( method == "POST" && rest == "scriptops/validate" )
                    {
                        if ( type != "calc" )
                            return Refused("Specified operation is not supported");

                        if ( held.Of("calc").FirstOrDefault(entry => entry.Name == name) is not { } saved )
                            return held.Find("calc", name) is not null
                                ? Refused($"The requested calc script [{name}] not found")
                                : Refused($"Object Sample.Basic.{name} does not exist");

                        return Check("calc", saved.Content) is { } invalid ? Refused(invalid) : (HttpStatusCode.OK, string.Empty);
                    }

                    if ( method == "PUT" && rest == "content" )
                    {
                        // The server saves a new script, and takes content for one that exists only when the user has it locked.
                        if ( held.Find(type, name) is { } existing )
                        {
                            if ( !held.Locked.Remove(name) )
                                return Refused($"Object [{name}] already exists and is not locked by user [admin]");

                            name = existing.Name;
                        }

                        return (HttpStatusCode.OK, Details(held.Write(type, name, Received(), ReceivedLength())));
                    }

                    if ( held.Find(type, name) is not { } script )
                        return Missing(name);

                    if ( method == "GET" && rest is null )
                        return (HttpStatusCode.OK, Details(script));

                    // Saving over a script that exists, and deleting one, which is as much as the live tests found of them.
                    if ( method == "PUT" && rest is null )
                        return (HttpStatusCode.OK, Details(held.Write(type, script.Name, (string)JObject.Parse(Received())["content"] ?? string.Empty)));

                    if ( method == "DELETE" && rest is null )
                    {
                        held.Remove(type, script.Name);

                        return (HttpStatusCode.NoContent, string.Empty);
                    }

                    if ( method == "GET" && rest == "content" )
                        return (HttpStatusCode.OK, new JObject { ["content"] = script.Content }.ToString(Formatting.None));

                    if ( rest == "permissions" || rest?.StartsWith("permissions/") is true )
                    {
                        // The permissions are of calc scripts only, which the server finds without a type.
                        if ( held.Find("calc", name) is not { } calc )
                            return Missing(name);

                        if ( method == "GET" )
                            return (HttpStatusCode.OK, new JObject { ["items"] = new JArray(held.Permissions(calc.Name).Select(permission => permission.Group ? new JObject { ["id"] = permission.Id, ["group"] = true } : new JObject { ["id"] = permission.Id })) }.ToString(Formatting.None));

                        if ( method == "POST" )
                        {
                            var body  = JObject.Parse(Received());
                            var id    = (string)body["id"];
                            var group = (bool?)body["group"] ?? false;

                            if ( !held.Roles.ContainsKey(id) || held.Groups.Contains(id) != group )
                                return Refused($"{(group ? "Group" : "User")} '{id}' does not exist");

                            if ( held.Roles[id] == "db_access" )
                                return (HttpStatusCode.BadRequest, new JObject { ["errorMessage"] = $"User {id} has insufficient privilege", ["errorCode"] = 1051042 }.ToString(Formatting.None));

                            // The server answers a user or group that manages the cube, and stores nothing.
                            if ( held.Roles[id] != "db_manager" )
                                held.Permit(calc.Name, id, group);

                            return (HttpStatusCode.OK, group ? new JObject { ["id"] = id, ["group"] = true }.ToString(Formatting.None) : new JObject { ["id"] = id }.ToString(Formatting.None));
                        }

                        if ( method == "DELETE" )
                        {
                            var id    = Uri.UnescapeDataString(rest.Substring("permissions/".Length));
                            var group = query.TryGetValue("group", out var flag) && flag == "true";

                            if ( !held.Roles.ContainsKey(id) || held.Groups.Contains(id) != group )
                                return Refused($"{(group ? "Group" : "User")} '{id}' does not exist");

                            held.Revoke(calc.Name, id, group);

                            return (HttpStatusCode.NoContent, string.Empty);
                        }
                    }

                    return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");
                }
            };

            return stub;
        }

        #endregion
    }
}
