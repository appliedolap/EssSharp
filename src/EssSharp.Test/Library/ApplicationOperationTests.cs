using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of the shadow copies, encryption, provisioning report, names and tree of the applications, and of the functions,
    /// currency settings and report scripts of a cube, against a loopback stub that answers as the server does and keeps the requests it
    /// receives.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ApplicationOperationTests
    {
        private const string _basePath = "/essbase/rest/v1";
        private const string _cubePath = _basePath + "/applications/Sample/databases/Basic";

        // The server answers HTTP 200 to an encryption it refuses, with a text that says so.
        private const string _refusedEncryption = @"""{  ErrorMessage : Encryption at Rest feature not supported for the current deployment mode., ErrorCode: 1242101  }""";

        #region Server

        [Theory(DisplayName = "ApplicationOperationTests - GetApplicationNamesAsync_GetsTheNamesOfTheVisibility")]
        [InlineData(EssApplicationVisibility.All,     "ALL")]
        [InlineData(EssApplicationVisibility.Hidden,  "HIDDEN")]
        [InlineData(EssApplicationVisibility.Regular, "REGULAR")]
        public async Task GetApplicationNamesAsync_GetsTheNamesOfTheVisibility( EssApplicationVisibility visibility, string sent )
        {
            using var stub = Stub(@"[ ""Sample"", ""Shadow"" ]");

            var names = await Server(stub).GetApplicationNamesAsync(visibility, TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_basePath}/applications/actions/name/{sent} ", stub.Requests.Last());
            Assert.Equal(new[] { "Sample", "Shadow" }, names);
        }

        [Fact(DisplayName = "ApplicationOperationTests - GetApplicationNamesAsync_OfAnUnknownVisibility_Throws_AndAsksNothing")]
        public async Task GetApplicationNamesAsync_OfAnUnknownVisibility_Throws_AndAsksNothing()
        {
            using var stub = Stub("[]");

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Server(stub).GetApplicationNamesAsync((EssApplicationVisibility)9, TestContext.Current.CancellationToken));

            Assert.Empty(stub.Requests);
        }

        [Fact(DisplayName = "ApplicationOperationTests - GetApplicationTreeAsync_GetsTheApplicationsAndTheirCubes")]
        public async Task GetApplicationTreeAsync_GetsTheApplicationsAndTheirCubes()
        {
            using var stub = Stub(@"{""items"":[{""name"":""Sample"",""databases"":[{""name"":""Basic""},{""name"":""Interntl""}]},{""name"":""Empty""}],""count"":2,""totalResults"":2}");

            var tree = await Server(stub).GetApplicationTreeAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_basePath}/applications/actions/tree ", stub.Requests.Last());
            Assert.Equal(new[] { "Sample", "Empty" }, tree.Select(application => application.Name));
            Assert.Equal(new[] { "Basic", "Interntl" }, tree[0].Cubes);
            Assert.Empty(tree[1].Cubes);
        }

        [Theory(DisplayName = "ApplicationOperationTests - GetSupportedFederatedPartitionTypesAsync_GetsTheTypes")]
        [InlineData("[ ]",                   "")]
        [InlineData("",                      "")]
        [InlineData(@"[ ""ANALYTIC_VIEW"" ]", "ANALYTIC_VIEW")]
        public async Task GetSupportedFederatedPartitionTypesAsync_GetsTheTypes( string answer, string expected )
        {
            using var stub = Stub(answer);

            var types = await Server(stub).GetSupportedFederatedPartitionTypesAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_basePath}/applications/partitions/supportedfederatedtypes ", stub.Requests.Last());
            Assert.Equal(expected, string.Join(",", types));
        }

        #endregion

        #region Shadow Copies

        [Fact(DisplayName = "ApplicationOperationTests - CreateShadowCopyAsync_PostsTheCopy_AndGetsIt")]
        public async Task CreateShadowCopyAsync_PostsTheCopy_AndGetsIt()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);
            var shadow      = await application.CreateShadowCopyAsync("  Shadow ", hidden: true, waitForUpdatesInSeconds: 30, TestContext.Current.CancellationToken);
            var request     = stub.Requests[^2];
            var body        = JObject.Parse(Body(request));

            Assert.StartsWith($"POST {_basePath}/applications/actions/shadowCopy ", request);
            Assert.Equal("Sample", (string)body["primaryAppName"]);
            Assert.Equal("Shadow", (string)body["shadowAppName"]);
            Assert.True((bool)body["hideShadow"]);
            Assert.Equal(30,       (int)body["waitForOngoingUpdatesInSecs"]);
            Assert.False((bool)body["runInBackground"]);

            Assert.StartsWith($"GET {_basePath}/applications/Shadow ", stub.Requests[^1]);
            Assert.Equal("Shadow", shadow.Name);
        }

        [Fact(DisplayName = "ApplicationOperationTests - CreateShadowCopyAsync_WhenTheCopyCannotBeRead_SaysItWasMade")]
        public async Task CreateShadowCopyAsync_WhenTheCopyCannotBeRead_SaysItWasMade()
        {
            using var stub = Stub();

            var answer = stub.ResponseProvider;

            stub.ResponseProvider = requestLine => requestLine.StartsWith($"GET {_basePath}/applications/Shadow")
                ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""The server says no.""}")
                : answer(requestLine);

            var application = await ApplicationAsync(stub);
            var thrown      = await Assert.ThrowsAsync<Exception>(() => application.CreateShadowCopyAsync("Shadow", cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"The shadow copy ""Shadow"" of application ""Sample"" was made, but it could not be read.", thrown.Message);
        }

        [Fact(DisplayName = "ApplicationOperationTests - PromoteShadowCopyAsync_PostsThePromotionOverThisApplication")]
        public async Task PromoteShadowCopyAsync_PostsThePromotionOverThisApplication()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);

            await application.PromoteShadowCopyAsync("Shadow", cancellationToken: TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.StartsWith($"POST {_basePath}/applications/actions/shadowPromote ", stub.Requests.Last());
            Assert.Equal("Sample", (string)body["primaryAppName"]);
            Assert.Equal("Shadow", (string)body["shadowAppName"]);
            Assert.Equal(60,       (int)body["timeoutToForceUnloadApp"]);
            Assert.False((bool)body["runInBackground"]);
        }

        [Fact(DisplayName = "ApplicationOperationTests - ForceDeleteAsync_DeletesThisApplicationAsAShadowCopyIsDeleted")]
        public async Task ForceDeleteAsync_DeletesThisApplicationAsAShadowCopyIsDeleted()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);

            await application.ForceDeleteAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_basePath}/applications/actions/shadowDelete/Sample ", stub.Requests.Last());
        }

        [Fact(DisplayName = "ApplicationOperationTests - ShadowCopyMembers_WithABadArgument_Throw_AndAskNothing")]
        public async Task ShadowCopyMembers_WithABadArgument_Throw_AndAskNothing()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            foreach ( var name in new[] { null, "", "  " } )
            {
                await Assert.ThrowsAsync<ArgumentException>(() => application.CreateShadowCopyAsync(name, cancellationToken: TestContext.Current.CancellationToken));
                await Assert.ThrowsAsync<ArgumentException>(() => application.PromoteShadowCopyAsync(name, cancellationToken: TestContext.Current.CancellationToken));
            }

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => application.CreateShadowCopyAsync("Shadow", waitForUpdatesInSeconds: -1, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => application.PromoteShadowCopyAsync("Shadow", -1, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Encryption And Provisioning Report

        [Fact(DisplayName = "ApplicationOperationTests - EncryptAndDecryptAsync_PostToTheApplication")]
        public async Task EncryptAndDecryptAsync_PostToTheApplication()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);

            await application.EncryptAsync("vault-1", "key-1", TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.StartsWith($"POST {_basePath}/applications/Sample/encrypt ", stub.Requests.Last());
            Assert.Equal("OCID",    (string)body["type"]);
            Assert.Equal("vault-1", (string)body["vaultId"]);
            Assert.Equal("key-1",   (string)body["masterKeyId"]);

            await application.DecryptAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"POST {_basePath}/applications/Sample/decrypt ", stub.Requests.Last());
        }

        [Fact(DisplayName = "ApplicationOperationTests - EncryptAndDecryptAsync_WhenTheServerSaysItRefused_WithHttp200_Throw")]
        public async Task EncryptAndDecryptAsync_WhenTheServerSaysItRefused_WithHttp200_Throw()
        {
            using var stub = Stub(_refusedEncryption);

            var application = await ApplicationAsync(stub);

            var encrypt = await Assert.ThrowsAsync<Exception>(() => application.EncryptAsync("vault-1", "key-1", TestContext.Current.CancellationToken));
            var decrypt = await Assert.ThrowsAsync<Exception>(() => application.DecryptAsync(TestContext.Current.CancellationToken));

            Assert.Equal(@"Unable to encrypt application ""Sample"". Encryption at Rest feature not supported for the current deployment mode.", encrypt.Message);
            Assert.Equal(@"Unable to decrypt application ""Sample"". Encryption at Rest feature not supported for the current deployment mode.", decrypt.Message);
        }

        [Fact(DisplayName = "ApplicationOperationTests - EncryptAsync_WithoutAnIdentifier_Throws_AndAsksNothing")]
        public async Task EncryptAsync_WithoutAnIdentifier_Throws_AndAsksNothing()
        {
            using var stub = Stub();

            var application = await ApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentException>(() => application.EncryptAsync(" ", "key-1", TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => application.EncryptAsync("vault-1", null, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ApplicationOperationTests - GetEncryptionAsync_ReadsTheModeAndTheTypes")]
        public async Task GetEncryptionAsync_ReadsTheModeAndTheTypes()
        {
            using var stub = Stub(@"{ ""EncryptionMode"" : 2, ""AvailableTypes"" : [ ""OCID"" ] }");

            var encryption = await (await ApplicationAsync(stub)).GetEncryptionAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_basePath}/applications/Sample/encryptionconfig ", stub.Requests.Last());
            Assert.Equal(2,                encryption.Mode);
            Assert.Equal(new[] { "OCID" }, encryption.AvailableTypes);
        }

        [Fact(DisplayName = "ApplicationOperationTests - ExportProvisioningReportAsync_AsksForBytes_AndReturnsThem")]
        public async Task ExportProvisioningReportAsync_AsksForBytes_AndReturnsThem()
        {
            using var stub = Stub("PK workbook");

            var application = await ApplicationAsync(stub);

            stub.ContentType = "application/octet-stream";

            using var report = await application.ExportProvisioningReportAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_basePath}/applications/Sample/provisionReport ", stub.Requests.Last());

            // The server refuses a JSON Accept header for this.
            Assert.Contains("Accept: application/octet-stream\r\n", stub.Requests.Last());
            Assert.Equal("PK workbook", new StreamReader(report).ReadToEnd());
        }

        #endregion

        #region Functions

        [Theory(DisplayName = "ApplicationOperationTests - GetCalculationAndFormulaFunctionsAsync_AskForXml_AndReadEveryGroup")]
        [InlineData("calculationFunctions")]
        [InlineData("formulaFunctions")]
        public async Task GetCalculationAndFormulaFunctionsAsync_AskForXml_AndReadEveryGroup( string operation )
        {
            using var stub = Stub("<lists><list>\n<group name=\"Boolean\">\n  <function>\n    <name><![CDATA[@ISMBR]]></name>\n    <syntax>\n       <![CDATA[@ISMBR(mbrList)]]>\n    </syntax>\n    <comment>\n       <![CDATA[returns TRUE if <in> the list]]>\n    </comment>\n  </function>\n</group>\n<group name=\"Math\"><function><name><![CDATA[@ABS]]></name></function></group></list></lists>");

            var cube = await CubeAsync(stub);

            stub.ContentType = "application/xml";

            var functions = operation == "calculationFunctions"
                ? await cube.GetCalculationFunctionsAsync(TestContext.Current.CancellationToken)
                : await cube.GetFormulaFunctionsAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_cubePath}/{operation} ", stub.Requests.Last());

            // The server answers the JSON of these two with "null" for a block storage cube.
            Assert.Contains("Accept: application/xml\r\n", stub.Requests.Last());

            Assert.Equal(new[] { "@ISMBR", "@ABS" },     functions.Select(function => function.Name));
            Assert.Equal(new[] { "Boolean", "Math" },    functions.Select(function => function.Group));
            Assert.Equal("@ISMBR(mbrList)",              functions[0].Syntax);
            Assert.Equal("returns TRUE if <in> the list", functions[0].Comment);
            Assert.Null(functions[1].Syntax);
        }

        [Fact(DisplayName = "ApplicationOperationTests - GetMdxFunctionsAsync_ReadsEveryGroup")]
        public async Task GetMdxFunctionsAsync_ReadsEveryGroup()
        {
            using var stub = Stub(@"{""groups"":[{""name"":""Member"",""functions"":[{""name"":""Cousin"",""syntax"":""\n    Cousin ( member1, member2 )\n  "",""comment"":""\n    Returns a child.\n  ""}]},{""name"":""Set"",""functions"":[{""name"":""Head""}]}]}");

            var functions = await (await CubeAsync(stub)).GetMdxFunctionsAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_cubePath}/mdxFunctions ", stub.Requests.Last());
            Assert.Equal(new[] { "Cousin", "Head" }, functions.Select(function => function.Name));
            Assert.Equal(new[] { "Member", "Set" },  functions.Select(function => function.Group));
            Assert.Equal("Cousin ( member1, member2 )", functions[0].Syntax);
            Assert.Equal("Returns a child.",            functions[0].Comment);
        }

        #endregion

        #region Currency Settings

        [Fact(DisplayName = "ApplicationOperationTests - GetCurrencySettingsAsync_ReadsTheSettings")]
        public async Task GetCurrencySettingsAsync_ReadsTheSettings()
        {
            using var stub = Stub(@"{""currencyDatabase"":""Xchgrate"",""conversionType"":""multiplication"",""conversionTypeMemberName"":""CurType"",""countryMemberName"":""Market"",""timeMemberName"":""Year"",""categoryMemberName"":""Measures"",""partitionMemberName"":""Scenario""}");

            var settings = await (await CubeAsync(stub)).GetCurrencySettingsAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_cubePath}/currencySettings ", stub.Requests.Last());
            Assert.Equal("Xchgrate",                               settings.CurrencyDatabase);
            Assert.Equal(EssCurrencyConversionType.Multiplication, settings.ConversionType);
            Assert.Equal("CurType",                                settings.ConversionTypeMemberName);
            Assert.Equal("Market",                                 settings.CountryMemberName);
            Assert.Equal("Year",                                   settings.TimeMemberName);
            Assert.Equal("Measures",                               settings.CategoryMemberName);
            Assert.Equal("Scenario",                               settings.PartitionMemberName);
        }

        [Fact(DisplayName = "ApplicationOperationTests - SetCurrencySettingsAsync_PostsOnlyWhatIsGiven")]
        public async Task SetCurrencySettingsAsync_PostsOnlyWhatIsGiven()
        {
            using var stub = Stub(string.Empty);

            var cube = await CubeAsync(stub);

            await cube.SetCurrencySettingsAsync(new EssCurrencySettings { CurrencyDatabase = "Xchgrate", ConversionType = EssCurrencyConversionType.Division }, TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.StartsWith($"POST {_cubePath}/currencySettings ", stub.Requests.Last());
            Assert.Contains("Content-Type: application/json", stub.Requests.Last());
            Assert.Equal(new[] { "conversionType", "currencyDatabase" }, body.Properties().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal("Xchgrate", (string)body["currencyDatabase"]);
            Assert.Equal("division", (string)body["conversionType"]);
        }

        [Fact(DisplayName = "ApplicationOperationTests - SetCurrencySettingsAsync_WithABadArgument_Throws_AndAsksNothing")]
        public async Task SetCurrencySettingsAsync_WithABadArgument_Throws_AndAsksNothing()
        {
            using var stub = Stub();

            var cube     = await CubeAsync(stub);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.SetCurrencySettingsAsync(null, TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => cube.SetCurrencySettingsAsync(new EssCurrencySettings { ConversionType = (EssCurrencyConversionType)9 }, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        #endregion

        #region Report Scripts

        [Theory(DisplayName = "ApplicationOperationTests - GetReportTextAsync_RunsTheSavedScript_AndReturnsItsText")]
        [InlineData(false, "false")]
        [InlineData(true,  "true")]
        public async Task GetReportTextAsync_RunsTheSavedScript_AndReturnsItsText( bool lockForUpdate, string sent )
        {
            const string report = "\n    Measures Market Scenario \n\n  Qtr1  Qtr2 \n  ====  ==== \n100  7,048  7,872 \nCafé 1 2\n";

            using var stub = Stub(report);

            var script = await ScriptAsync(stub);

            stub.ContentType = "text/plain";

            var text = await script.GetReportTextAsync(lockForUpdate, TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_cubePath}/executeReport?filename=My%20Report&lockForUpdate={sent} ", stub.Requests.Last());
            Assert.Contains("Accept: application/octet-stream\r\n", stub.Requests.Last());
            Assert.Equal(report, text);
        }

        #endregion

        #region Refusal, Cancellation And Synchronous Forms

        [Fact(DisplayName = "ApplicationOperationTests - EveryMember_WhenTheServerRefuses_ThrowsWithItsMessage")]
        public async Task EveryMember_WhenTheServerRefuses_ThrowsWithItsMessage()
        {
            var refusing = false;

            using var stub = Stub(refuse: () => refusing);

            var members = await MembersAsync(stub);

            refusing = true;

            foreach ( var (name, member) in members )
            {
                var exception = await Assert.ThrowsAsync<Exception>(() => member(TestContext.Current.CancellationToken));

                Assert.True(exception.Message.StartsWith("Unable to ") && exception.Message.Contains("The server says no."), $"{name}: {exception.Message}");
                Assert.IsType<WebException>(exception.InnerException);
            }
        }

        [Fact(DisplayName = "ApplicationOperationTests - EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped()
        {
            using var stub      = Stub();
            using var cancelled = new CancellationTokenSource();

            var members = await MembersAsync(stub);

            cancelled.Cancel();

            foreach ( var (_, member) in members )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => member(cancelled.Token));
        }

        [Fact(DisplayName = "ApplicationOperationTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            var answer = "{}";

            using var stub = Stub(answer: () => answer);

            var server      = Server(stub);
            var application = await ApplicationAsync(stub);
            var cube        = await CubeAsync(stub);
            var script      = await ScriptAsync(stub);

            // A caller on a window's thread would never be given the thread back for the first thing awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                answer = @"[""Sample""]";
                Assert.Single(server.GetApplicationNames());
                Assert.Single(server.GetSupportedFederatedPartitionTypes());

                answer = @"{""items"":[]}";
                Assert.Empty(server.GetApplicationTree());

                answer = @"{""name"":""Shadow""}";
                application.CreateShadowCopy("Shadow");
                application.PromoteShadowCopy("Shadow");
                application.ForceDelete();
                application.Encrypt("vault-1", "key-1");
                application.Decrypt();
                application.GetEncryption();
                application.ExportProvisioningReport().Dispose();

                answer = "<list/>";
                Assert.Empty(cube.GetCalculationFunctions());
                Assert.Empty(cube.GetFormulaFunctions());

                answer = @"{""groups"":[]}";
                Assert.Empty(cube.GetMdxFunctions());

                answer = "{}";
                cube.GetCurrencySettings();
                cube.SetCurrencySettings(new EssCurrencySettings());
                script.GetReportText();
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Returns every member under test, by name, as a call that can be cancelled.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<List<(string Name, Func<CancellationToken, Task> Call)>> MembersAsync( LoopbackEssbaseStub stub )
        {
            var server      = Server(stub);
            var application = await ApplicationAsync(stub);
            var cube        = await CubeAsync(stub);
            var script      = await ScriptAsync(stub);

            return new List<(string, Func<CancellationToken, Task>)>
            {
                ("GetApplicationNames",        token => server.GetApplicationNamesAsync(cancellationToken: token)),
                ("GetApplicationTree",         token => server.GetApplicationTreeAsync(token)),
                ("GetSupportedFederatedPartitionTypes", token => server.GetSupportedFederatedPartitionTypesAsync(token)),
                ("CreateShadowCopy",           token => application.CreateShadowCopyAsync("Shadow", cancellationToken: token)),
                ("PromoteShadowCopy",          token => application.PromoteShadowCopyAsync("Shadow", cancellationToken: token)),
                ("ForceDelete",                token => application.ForceDeleteAsync(token)),
                ("Encrypt",                    token => application.EncryptAsync("vault-1", "key-1", token)),
                ("Decrypt",                    token => application.DecryptAsync(token)),
                ("GetEncryption",              token => application.GetEncryptionAsync(token)),
                ("ExportProvisioningReport",   token => application.ExportProvisioningReportAsync(token)),
                ("GetCalculationFunctions",    token => cube.GetCalculationFunctionsAsync(token)),
                ("GetFormulaFunctions",        token => cube.GetFormulaFunctionsAsync(token)),
                ("GetMdxFunctions",            token => cube.GetMdxFunctionsAsync(token)),
                ("GetCurrencySettings",        token => cube.GetCurrencySettingsAsync(token)),
                ("SetCurrencySettings",        token => cube.SetCurrencySettingsAsync(new EssCurrencySettings(), token)),
                ("GetReportText",              token => script.GetReportTextAsync(cancellationToken: token))
            };
        }

        /// <summary />
        /// <param name="stub">The stub.</param>
        private static EssServer Server( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        /// <summary />
        /// <param name="stub">The stub.</param>
        private static Task<IEssApplication> ApplicationAsync( LoopbackEssbaseStub stub ) => Server(stub).GetApplicationAsync("Sample", TestContext.Current.CancellationToken);

        /// <summary />
        /// <param name="stub">The stub.</param>
        private static Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) => ApplicationAsync(stub).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns a report script of the cube, which is not saved, so that nothing is sent for it.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssReportScript> ScriptAsync( LoopbackEssbaseStub stub ) =>
            await (await CubeAsync(stub)).CreateScriptAsync<IEssReportScript>("My Report", "!", saveToCube: false, TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the body of a request, as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns a stub of a server that has the applications Sample and Shadow, and the cube Basic in Sample.
        /// </summary>
        /// <param name="response">The body to answer every other request with.</param>
        /// <param name="answer">Returns that body, for a test that changes it.</param>
        /// <param name="refuse">Returns whether to refuse every request.</param>
        private static LoopbackEssbaseStub Stub( string response = "{}", Func<string> answer = null, Func<bool> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke() is true )
                    return (HttpStatusCode.BadRequest, @"{""errorMessage"":""The server says no.""}");

                var path = requestLine.Split(' ')[1].Split('?')[0];

                if ( requestLine.StartsWith("GET ") && path == $"{_basePath}/applications/Sample" )
                    return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                if ( requestLine.StartsWith("GET ") && path == $"{_basePath}/applications/Shadow" )
                    return (HttpStatusCode.OK, @"{""name"":""Shadow"",""status"":""stopped""}");

                if ( requestLine.StartsWith("GET ") && path == _cubePath )
                    return (HttpStatusCode.OK, @"{""name"":""Basic"",""type"":""BSO"",""status"":""started""}");

                return (HttpStatusCode.OK, answer?.Invoke() ?? response);
            }
        };

        #endregion
    }
}
