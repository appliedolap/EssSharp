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
    /// Client-side tests of an application's configurations (<see cref="IEssApplication.CreateConfiguration(string, string)"/>,
    /// <see cref="IEssApplication.GetConfiguration(string)"/>, <see cref="IEssApplication.GetConfigurationKeys(string, bool?)"/>,
    /// <see cref="IEssApplication.EditConfigurations(IEnumerable{KeyValuePair{string, string}})"/>, <see cref="IEssApplicationConfiguration.Edit(string)"/>
    /// and <see cref="IEssApplicationConfiguration.Delete()"/>) against a loopback stub that scripts the server's responses and keeps the
    /// requests it receives. The stub holds the configurations of the application Sample, and changes them as the server does: it refuses
    /// a key that is not one of the settings, a configuration that exists already, a configuration that does not exist and an empty value,
    /// it drops the whitespace around a value, and it takes the first word of a value of several for part of the key. Its answers are
    /// HTTP 400 where the server's are, which is for a configuration the application does not have too.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class ConfigurationTests
    {
        private const string _basePath       = "/essbase/rest/v1";
        private const string _configurations = _basePath + "/applications/Sample/configurations";

        /// <summary>
        /// The settings the stub's application can be configured with.
        /// </summary>
        private static readonly (string Key, string Syntax, string Example)[] _catalog =
        {
            ("CALCTRACE",        "CALCTRACE OFF | ON",             "CALCTRACE ON"),
            ("SUPNA",            "SUPNA ON | OFF",                 "SUPNA ON"),
            ("IGNORECONSTANTS",  "IGNORECONSTANTS TRUE | FALSE",   "IGNORECONSTANTS TRUE"),
            ("CALCCACHE",        "CALCCACHE [dbname] TRUE | FALSE","CALCCACHE Basic TRUE"),
            ("QUERYRESULTLIMIT", "QUERYRESULTLIMIT [dbname] n",    "QUERYRESULTLIMIT Basic 100000"),
            ("QUERYTRACE",       "QUERYTRACE n",                   "QUERYTRACE -1"),
        };

        #region Create

        [Fact(DisplayName = "ConfigurationTests - CreateAsync_PostsTheKeyAndValue_AndReturnsTheConfiguration")]
        public async Task CreateAsync_PostsTheKeyAndValue_AndReturnsTheConfiguration()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var created     = await application.CreateConfigurationAsync("SUPNA", "ON", TestContext.Current.CancellationToken);

            var request = LastOperation(stub);
            var body    = JObject.Parse(Body(request));

            Assert.StartsWith($"POST {_configurations} ", request);
            Assert.Equal("SUPNA", (string)body["key"]);
            Assert.Equal("ON",    (string)body["value"]);

            Assert.Equal("SUPNA", created.Key);
            Assert.Equal("SUPNA", created.Name);
            Assert.Equal("ON",    created.Value);
            Assert.Equal(EssType.ApplicationConfiguration, created.Type);
            Assert.Same(application, created.Application);

            Assert.Equal("ON", configurations["SUPNA"]);
        }

        [Theory(DisplayName = "ConfigurationTests - CreateAsync_SendsTheKeyWithoutItsWhitespace_AndTakesTheValueTheServerStored")]
        [InlineData(" SUPNA ",   "  ON  ")]
        [InlineData("\tSUPNA\r\n", "ON\t")]
        [InlineData("\u0000\u0001SUPNA\u001f ", "ON")]
        public async Task CreateAsync_SendsTheKeyWithoutItsWhitespace_AndTakesTheValueTheServerStored( string key, string value )
        {
            using var stub = Stub(out var configurations);

            var created = await (await GetApplicationAsync(stub)).CreateConfigurationAsync(key, value, TestContext.Current.CancellationToken);
            var body    = JObject.Parse(Body(LastOperation(stub)));

            // The key is as the server will have it, and the value is sent as it was given, for the server to decide on.
            Assert.Equal("SUPNA", (string)body["key"]);
            Assert.Equal(value,   (string)body["value"]);

            Assert.Equal("SUPNA", created.Key);
            Assert.Equal("ON",    created.Value);
            Assert.Equal("ON",    configurations["SUPNA"]);
        }

        [Fact(DisplayName = "ConfigurationTests - CreateAsync_OfAKeyWithACubeName_SendsItWhole")]
        public async Task CreateAsync_OfAKeyWithACubeName_SendsItWhole()
        {
            using var stub = Stub(out var configurations);

            var created = await (await GetApplicationAsync(stub)).CreateConfigurationAsync("QUERYRESULTLIMIT Basic", "100000", TestContext.Current.CancellationToken);

            Assert.Equal("QUERYRESULTLIMIT Basic", (string)JObject.Parse(Body(LastOperation(stub)))["key"]);
            Assert.Equal("QUERYRESULTLIMIT Basic", created.Key);
            Assert.Equal("100000",                 created.Value);
            Assert.Equal("100000",                 configurations["QUERYRESULTLIMIT Basic"]);
        }

        [Theory(DisplayName = "ConfigurationTests - CreateAsync_WithNoKey_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t")]
        [InlineData("\u0001")]
        [InlineData(" \u0001\n")]
        public async Task CreateAsync_WithNoKey_Throws_AndAsksTheServerNothing( string key )
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAnyAsync<ArgumentException>(() => application.CreateConfigurationAsync(key, "ON", TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal(2,        configurations.Count);
        }

        [Fact(DisplayName = "ConfigurationTests - CreateAsync_WithNoValue_Throws_AndAsksTheServerNothing")]
        public async Task CreateAsync_WithNoValue_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => application.CreateConfigurationAsync("SUPNA", null, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal(2,        configurations.Count);
        }

        [Theory(DisplayName = "ConfigurationTests - CreateAsync_Refused_ThrowsWithTheServersMessage_AndChangesNothing")]
        [InlineData("CALCTRACE", "OFF", "already exists")]
        [InlineData("NOSUCHKEY", "1",   "Invalid configuration property")]
        public async Task CreateAsync_Refused_ThrowsWithTheServersMessage_AndChangesNothing( string key, string value, string reason )
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync(key, value, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to create the configuration ""{key}"" of application ""Sample"".", exception.Message);
            Assert.Contains(reason, exception.Message);
            Assert.NotNull(exception.InnerException);

            Assert.Equal(new[] { "CALCCACHE Basic", "CALCTRACE" }, configurations.Keys.OrderBy(name => name, StringComparer.Ordinal));
            Assert.Equal("ON", configurations["CALCTRACE"]);
        }

        [Fact(DisplayName = "ConfigurationTests - CreateAsync_WithAValueOfSeveralWords_IsLeftToTheServer")]
        public async Task CreateAsync_WithAValueOfSeveralWords_IsLeftToTheServer()
        {
            // The server stores such a value as a key and a value of its own, and answers HTTP 400. The value is not changed or refused here.
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync("IGNORECONSTANTS", "a b", TestContext.Current.CancellationToken));

            Assert.Equal("a b", (string)JObject.Parse(Body(LastOperation(stub)))["value"]);
            Assert.StartsWith(@"Unable to create the configuration ""IGNORECONSTANTS"" of application ""Sample"".", exception.Message);
            Assert.Equal("b", configurations["IGNORECONSTANTS a"]);
        }

        [Theory(DisplayName = "ConfigurationTests - CreateAsync_WhenTheAnswerLeavesOutTheKey_KeepsTheKeyGiven")]
        [InlineData(@"{""value"":""ON""}")]
        [InlineData(@"{""key"":"""",""value"":""ON""}")]
        public async Task CreateAsync_WhenTheAnswerLeavesOutTheKey_KeepsTheKeyGiven( string answer )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith("POST ") ? (HttpStatusCode.OK, answer) : null);

            var created = await (await GetApplicationAsync(stub)).CreateConfigurationAsync("SUPNA", "ON", TestContext.Current.CancellationToken);

            Assert.Equal("SUPNA", created.Key);
            Assert.Equal("ON",    created.Value);
        }

        [Fact(DisplayName = "ConfigurationTests - CreateAsync_WhenTheAnswerIsEmpty_Throws")]
        public async Task CreateAsync_WhenTheAnswerIsEmpty_Throws()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith("POST ") ? (HttpStatusCode.OK, "null") : null);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync("SUPNA", "ON", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to create the configuration ""SUPNA"" of application ""Sample"".", exception.Message);
            Assert.Contains("empty or invalid response", exception.Message);
        }

        #endregion

        #region Get

        [Fact(DisplayName = "ConfigurationTests - CreateAsync_WithAControlCharacterInsideTheKey_SendsItAsGiven_ForTheServerToRefuse")]
        public async Task CreateAsync_WithAControlCharacterInsideTheKey_SendsItAsGiven_ForTheServerToRefuse()
        {
            // The server refuses a control character inside a key itself, and drops one around it, so only what it drops is dropped.
            using var stub = Stub(out _);

            var refusal = await Assert.ThrowsAsync<Exception>(async () => await (await GetApplicationAsync(stub)).CreateConfigurationAsync("SUP\u0001NA", "ON", TestContext.Current.CancellationToken));

            Assert.Contains("Invalid configuration property", refusal.Message);
            Assert.Equal("SUP\u0001NA", (string)JObject.Parse(Body(LastOperation(stub)))["key"]);
        }

        [Fact(DisplayName = "ConfigurationTests - GetAsync_WithAControlCharacterInsideTheKey_AsksTheServerForItAsGiven")]
        public async Task GetAsync_WithAControlCharacterInsideTheKey_AsksTheServerForItAsGiven()
        {
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync("CALC\tTRACE", TestContext.Current.CancellationToken));

            Assert.StartsWith($"GET {_configurations}/CALC%09TRACE ", stub.Requests.Last());
            Assert.Contains("does not exist", exception.Message);
        }

        [Theory(DisplayName = "ConfigurationTests - AMemberGivenANameThatIsAPartOfAPath_Throws_AndAsksTheServerNothing")]
        [InlineData(".")]
        [InlineData("..")]
        public async Task AMemberGivenANameThatIsAPartOfAPath_Throws_AndAsksTheServerNothing( string name )
        {
            // The HTTP stack drops a segment of . or .. with the one before it, so a key of .. in the path of a configuration is the path
            // of the application: the request would read the application, or, to delete the configuration, delete the application.
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            var configuration = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync(name, TestContext.Current.CancellationToken));
            var variable      = await Assert.ThrowsAsync<Exception>(() => application.GetVariableAsync(name, TestContext.Current.CancellationToken));

            Assert.Contains($@"The name ""{name}"" is a part of a path", configuration.Message);
            Assert.Contains($@"The name ""{name}"" is a part of a path", variable.Message);

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "ConfigurationTests - AMemberGivenANameOfDots_ThatIsNotAPartOfAPath_AsksTheServerForIt")]
        [InlineData("...")]
        [InlineData(".hidden")]
        [InlineData("a..")]
        public async Task AMemberGivenANameOfDots_ThatIsNotAPartOfAPath_AsksTheServerForIt( string name )
        {
            // Only a name that is . or .. is a part of a path. Another is a name, which the server may refuse, and is not for the library to.
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync(name, TestContext.Current.CancellationToken));

            Assert.StartsWith($"GET {_configurations}/{name} ", stub.Requests.Last());
            Assert.DoesNotContain("a part of a path", exception.Message);
        }

        [Fact(DisplayName = "ConfigurationTests - GetConfigurationsAsync_WhenCancelledWhileTheServerAnswers_ThrowsTheCancellation")]
        public async Task GetConfigurationsAsync_WhenCancelledWhileTheServerAnswers_ThrowsTheCancellation()
        {
            using var cancellation = new CancellationTokenSource();

            using var stub = Stub(out _, refuse: requestLine =>
            {
                if ( requestLine.StartsWith($"GET {_configurations} ") )
                {
                    cancellation.Cancel();
                    Thread.Sleep(500);
                }

                return null;
            });

            var application = await GetApplicationAsync(stub);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetConfigurationsAsync(cancellation.Token));
        }

        [Theory(DisplayName = "ConfigurationTests - GetAsync_GetsTheConfigurationOfTheKey")]
        [InlineData("CALCTRACE",       "CALCTRACE",       "CALCTRACE",       "ON")]
        [InlineData("calctrace",       "calctrace",       "calctrace",       "ON")]
        [InlineData(" CALCTRACE\t",    "CALCTRACE",       "CALCTRACE",       "ON")]
        [InlineData("\u0001CALCTRACE\u001f", "CALCTRACE",    "CALCTRACE",       "ON")]
        [InlineData("CALCCACHE Basic", "CALCCACHE%20Basic", "CALCCACHE Basic", "FALSE")]
        public async Task GetAsync_GetsTheConfigurationOfTheKey( string key, string pathKey, string expectedKey, string expectedValue )
        {
            using var stub = Stub(out _);

            var application   = await GetApplicationAsync(stub);
            var configuration = await application.GetConfigurationAsync(key, TestContext.Current.CancellationToken);

            Assert.StartsWith($"GET {_configurations}/{pathKey} ", stub.Requests.Last());

            Assert.Equal(expectedKey,   configuration.Key);
            Assert.Equal(expectedKey,   configuration.Name);
            Assert.Equal(expectedValue, configuration.Value);
            Assert.Equal(EssType.ApplicationConfiguration, configuration.Type);
            Assert.Same(application, configuration.Application);
        }

        [Theory(DisplayName = "ConfigurationTests - GetAsync_OfAKeyTheApplicationDoesNotHave_ThrowsWithTheServersMessage")]
        [InlineData("IGNORECONSTANTS")]
        [InlineData("NOSUCHKEY")]
        public async Task GetAsync_OfAKeyTheApplicationDoesNotHave_ThrowsWithTheServersMessage( string key )
        {
            // The server refuses a configuration the application does not have with HTTP 400, not 404.
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync(key, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to get the configuration ""{key}"" of application ""Sample"".", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Contains("does not exist", exception.Message);
        }

        [Theory(DisplayName = "ConfigurationTests - GetAsync_WithNoKey_Throws_AndAsksTheServerNothing")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\n")]
        [InlineData("\u0001")]
        public async Task GetAsync_WithNoKey_Throws_AndAsksTheServerNothing( string key )
        {
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            await Assert.ThrowsAnyAsync<ArgumentException>(() => application.GetConfigurationAsync(key, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "ConfigurationTests - GetAsync_WhenTheAnswerLeavesOutTheKey_KeepsTheKeyGiven")]
        [InlineData(@"{""value"":""ON""}")]
        [InlineData(@"{""key"":"""",""value"":""ON""}")]
        public async Task GetAsync_WhenTheAnswerLeavesOutTheKey_KeepsTheKeyGiven( string answer )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.Contains("/configurations/CALCTRACE ") ? (HttpStatusCode.OK, answer) : null);

            var configuration = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);

            Assert.Equal("CALCTRACE", configuration.Key);
            Assert.Equal("ON",        configuration.Value);
        }

        [Fact(DisplayName = "ConfigurationTests - GetAsync_WhenTheAnswerIsEmpty_Throws")]
        public async Task GetAsync_WhenTheAnswerIsEmpty_Throws()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.Contains("/configurations/CALCTRACE ") ? (HttpStatusCode.OK, "null") : null);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the configuration ""CALCTRACE"" of application ""Sample"".", exception.Message);
            Assert.Contains("empty or invalid response", exception.Message);
        }

        [Fact(DisplayName = "ConfigurationTests - GetConfigurationsAsync_Refused_ThrowsWithTheServersMessage")]
        public async Task GetConfigurationsAsync_Refused_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith($"GET {_configurations} ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""User is not permitted to access application Sample""}") : null);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the configurations of application ""Sample"".", exception.Message);
            Assert.Contains("not permitted to access", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "ConfigurationTests - TheListedConfigurations_KnowTheirApplication_AndAreEditableAndDeletable")]
        public async Task TheListedConfigurations_KnowTheirApplication_AndAreEditableAndDeletable()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var listed      = await application.GetConfigurationsAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { "CALCCACHE Basic", "CALCTRACE" }, listed.Select(configuration => configuration.Key).OrderBy(key => key, StringComparer.Ordinal));
            Assert.All(listed, configuration => Assert.Same(application, configuration.Application));

            // An object from a list is edited and deleted through the endpoint of its key.
            await listed.Single(configuration => configuration.Key == "CALCCACHE Basic").EditAsync("TRUE", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_configurations}/CALCCACHE%20Basic ", LastOperation(stub));

            await listed.Single(configuration => configuration.Key == "CALCTRACE").DeleteAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_configurations}/CALCTRACE ", LastOperation(stub));
            Assert.Equal(new[] { "CALCCACHE Basic" }, configurations.Keys);
            Assert.Equal("TRUE", configurations["CALCCACHE Basic"]);
        }

        #endregion

        #region Keys

        [Theory(DisplayName = "ConfigurationTests - GetConfigurationKeysAsync_AsksForTheFilters_AndReturnsTheSettings")]
        [InlineData(null,         null,  "",                                          "CALCTRACE|SUPNA|IGNORECONSTANTS|CALCCACHE|QUERYRESULTLIMIT|QUERYTRACE")]
        [InlineData("calctrace",  null,  "key=calctrace",                             "CALCTRACE")]
        [InlineData("CALC",       null,  "key=CALC",                                  "")]
        [InlineData(null,         true,  "configured=true",                           "CALCCACHE Basic|CALCTRACE")]
        [InlineData(null,         false, "configured=false",                          "SUPNA|IGNORECONSTANTS|QUERYRESULTLIMIT|QUERYTRACE")]
        [InlineData("CALCTRACE",  true,  "key=CALCTRACE",                             "CALCTRACE")]
        public async Task GetConfigurationKeysAsync_AsksForTheFilters_AndReturnsTheSettings( string key, bool? configured, string expectedQuery, string expectedKeys )
        {
            using var stub = Stub(out _);

            var keys = await (await GetApplicationAsync(stub)).GetConfigurationKeysAsync(key, configured, TestContext.Current.CancellationToken);

            var request = stub.Requests.Last();
            var line    = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

            Assert.StartsWith($"GET {_basePath}/applications/Sample/configurationkeys", line);

            if ( expectedQuery.Length == 0 )
                Assert.DoesNotContain("?", line);
            else
                Assert.Contains(expectedQuery, line);

            if ( configured is { } flag )
                Assert.Contains($"configured={flag.ToString().ToLowerInvariant()}", line);
            else
                Assert.DoesNotContain("configured=", line);

            Assert.Equal(expectedKeys.Length == 0 ? Array.Empty<string>() : expectedKeys.Split('|'), keys.Select(entry => entry.Key));
        }

        [Fact(DisplayName = "ConfigurationTests - GetConfigurationKeysAsync_ReturnsWhatTheServerDescribes")]
        public async Task GetConfigurationKeysAsync_ReturnsWhatTheServerDescribes()
        {
            using var stub = Stub(out _);

            var keys = await (await GetApplicationAsync(stub)).GetConfigurationKeysAsync(cancellationToken: TestContext.Current.CancellationToken);

            var setting = keys.Single(entry => entry.Key == "CALCCACHE");

            Assert.Equal("Description of CALCCACHE.",       setting.Description);
            Assert.Equal("CALCCACHE [dbname] TRUE | FALSE", setting.Syntax);
            Assert.Equal("CALCCACHE Basic TRUE",            setting.Example);
            Assert.Equal("EssApplicationConfigurationKey { Key = CALCCACHE, Syntax = CALCCACHE [dbname] TRUE | FALSE }", setting.ToString());
        }

        [Theory(DisplayName = "ConfigurationTests - GetConfigurationKeysAsync_WhenTheAnswerHasNoSettings_ReturnsAnEmptyList")]
        [InlineData(@"{""items"":[]}")]
        [InlineData("{}")]
        [InlineData(@"{""items"":[null]}")]
        public async Task GetConfigurationKeysAsync_WhenTheAnswerHasNoSettings_ReturnsAnEmptyList( string answer )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.Contains("/configurationkeys") ? (HttpStatusCode.OK, answer) : null);

            var keys = await (await GetApplicationAsync(stub)).GetConfigurationKeysAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotNull(keys);
            Assert.Empty(keys);
        }

        [Fact(DisplayName = "ConfigurationTests - GetConfigurationKeysAsync_Refused_ThrowsWithTheServersMessage")]
        public async Task GetConfigurationKeysAsync_Refused_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.Contains("/configurationkeys") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Application Sample does not exist""}") : null);

            var application = await GetApplicationAsync(stub);
            var exception   = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationKeysAsync(cancellationToken: TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the configuration keys of application ""Sample"".", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Contains("does not exist", exception.Message);
        }

        #endregion

        #region Edit

        [Fact(DisplayName = "ConfigurationTests - EditAsync_PutsTheValueAsGiven_AndTakesTheValueTheServerStored")]
        public async Task EditAsync_PutsTheValueAsGiven_AndTakesTheValueTheServerStored()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var target      = await application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);
            var edited      = await target.EditAsync("  OFF ", TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            Assert.StartsWith($"PUT {_configurations}/CALCTRACE ", request);

            // The value is sent as it was given, for the server to decide on, and the object takes the value the server stored.
            Assert.Equal("  OFF ", (string)JObject.Parse(Body(request))["value"]);

            // The key is in the path, and the value is the only field of the body that the server takes.
            Assert.Null(JObject.Parse(Body(request))["key"]);

            Assert.Same(target, edited);
            Assert.Equal("CALCTRACE", target.Key);
            Assert.Equal("OFF",       target.Value);
            Assert.Equal("OFF",       configurations["CALCTRACE"]);

            // What the server holds is what the object reports.
            Assert.Equal("OFF", (await application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken)).Value);
        }

        [Fact(DisplayName = "ConfigurationTests - EditAsync_OfAKeyWithACubeName_PutsToTheKeysPath")]
        public async Task EditAsync_OfAKeyWithACubeName_PutsToTheKeysPath()
        {
            using var stub = Stub(out var configurations);

            var target = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCCACHE Basic", TestContext.Current.CancellationToken);

            await target.EditAsync("TRUE", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_configurations}/CALCCACHE%20Basic ", LastOperation(stub));
            Assert.Equal("TRUE", target.Value);
            Assert.Equal("TRUE", configurations["CALCCACHE Basic"]);
        }

        [Fact(DisplayName = "ConfigurationTests - EditAsync_WhenTheAnswerIsEmpty_Throws_AndKeepsTheValue")]
        public async Task EditAsync_WhenTheAnswerIsEmpty_Throws_AndKeepsTheValue()
        {
            var edited = false;

            using var stub = Stub(out _, refuse: requestLine => edited && requestLine.StartsWith("PUT ") ? (HttpStatusCode.OK, "null") : null);

            var target = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);

            edited = true;

            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync("OFF", TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to edit the configuration ""CALCTRACE"" of application ""Sample"".", exception.Message);
            Assert.Contains("did not return the edited configuration", exception.Message);
            Assert.Equal("ON", target.Value);
        }

        [Fact(DisplayName = "ConfigurationTests - EditAsync_WithNoValue_Throws_AndAsksTheServerNothing")]
        public async Task EditAsync_WithNoValue_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub(out var configurations);

            var target   = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => target.EditAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("ON",     target.Value);
            Assert.Equal("ON",     configurations["CALCTRACE"]);
        }

        [Fact(DisplayName = "ConfigurationTests - EditAsync_WithAnEmptyValue_IsRefusedByTheServer_AndKeepsTheValue")]
        public async Task EditAsync_WithAnEmptyValue_IsRefusedByTheServer_AndKeepsTheValue()
        {
            using var stub = Stub(out var configurations);

            var target    = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);
            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync(string.Empty, TestContext.Current.CancellationToken));

            Assert.Equal(string.Empty, (string)JObject.Parse(Body(LastOperation(stub)))["value"]);

            Assert.StartsWith(@"Unable to edit the configuration ""CALCTRACE"" of application ""Sample"".", exception.Message);
            Assert.Contains("null or empty", exception.Message);
            Assert.Equal("ON", target.Value);
            Assert.Equal("ON", configurations["CALCTRACE"]);
        }

        [Fact(DisplayName = "ConfigurationTests - EditAsync_WithAValueOfSeveralWords_ThrowsWithTheServersMessage_AndKeepsTheValue")]
        public async Task EditAsync_WithAValueOfSeveralWords_ThrowsWithTheServersMessage_AndKeepsTheValue()
        {
            // The server removes the configuration, stores the other words under a longer key, and answers HTTP 400.
            using var stub = Stub(out var configurations);

            var target    = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);
            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync("c d", TestContext.Current.CancellationToken));

            Assert.Equal("c d", (string)JObject.Parse(Body(LastOperation(stub)))["value"]);

            Assert.StartsWith(@"Unable to edit the configuration ""CALCTRACE"" of application ""Sample"".", exception.Message);
            Assert.Equal("ON", target.Value);
            Assert.Equal("d",  configurations["CALCTRACE c"]);
            Assert.False(configurations.ContainsKey("CALCTRACE"));
        }

        [Fact(DisplayName = "ConfigurationTests - EditAsync_OfAConfigurationTheServerNoLongerHas_ThrowsWithTheServersMessage_AndKeepsTheValue")]
        public async Task EditAsync_OfAConfigurationTheServerNoLongerHas_ThrowsWithTheServersMessage_AndKeepsTheValue()
        {
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var target      = await application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);

            await (await application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken)).DeleteAsync(TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync("OFF", TestContext.Current.CancellationToken));

            // An edit never adds a configuration.
            Assert.StartsWith(@"Unable to edit the configuration ""CALCTRACE"" of application ""Sample"".", exception.Message);
            Assert.Contains("does not exist", exception.Message);
            Assert.Equal("ON", target.Value);
        }

        [Theory(DisplayName = "ConfigurationTests - EditAsync_WhenTheAnswerLeavesOutWhatItShouldNot_KeepsTheKeyAndValue")]
        [InlineData("{}")]
        [InlineData(@"{""key"":""OTHER"",""value"":""""}")]
        public async Task EditAsync_WhenTheAnswerLeavesOutWhatItShouldNot_KeepsTheKeyAndValue( string answer )
        {
            // The answer has no value, or an empty one, and the wrong key or none.
            var edited = false;

            using var stub = Stub(out _, refuse: requestLine => edited && requestLine.StartsWith("PUT ") ? (HttpStatusCode.OK, answer) : null);

            var target = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);

            edited = true;

            await target.EditAsync("OFF", TestContext.Current.CancellationToken);

            Assert.Equal("CALCTRACE", target.Key);
            Assert.Equal("ON",        target.Value);

            // Its key is still the one it is edited by.
            await target.EditAsync("OFF", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_configurations}/CALCTRACE ", LastOperation(stub));
        }

        #endregion

        #region Delete

        [Fact(DisplayName = "ConfigurationTests - DeleteAsync_DeletesTheConfiguration")]
        public async Task DeleteAsync_DeletesTheConfiguration()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);

            await (await application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken)).DeleteAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_configurations}/CALCTRACE ", LastOperation(stub));
            Assert.Equal(new[] { "CALCCACHE Basic" }, configurations.Keys);

            await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "ConfigurationTests - DeleteAsync_OfAKeyWithACubeName_DeletesToTheKeysPath")]
        public async Task DeleteAsync_OfAKeyWithACubeName_DeletesToTheKeysPath()
        {
            using var stub = Stub(out var configurations);

            await (await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCCACHE Basic", TestContext.Current.CancellationToken)).DeleteAsync(TestContext.Current.CancellationToken);

            Assert.StartsWith($"DELETE {_configurations}/CALCCACHE%20Basic ", LastOperation(stub));
            Assert.Equal(new[] { "CALCTRACE" }, configurations.Keys);
        }

        [Fact(DisplayName = "ConfigurationTests - DeleteAsync_OfAConfigurationTheApplicationDoesNotHave_ThrowsWithTheServersMessage")]
        public async Task DeleteAsync_OfAConfigurationTheApplicationDoesNotHave_ThrowsWithTheServersMessage()
        {
            using var stub = Stub(out var configurations);

            var target = await (await GetApplicationAsync(stub)).GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);

            await target.DeleteAsync(TestContext.Current.CancellationToken);

            // Deleting it again is refused with the server's reason, as is a configuration that was never there.
            var exception = await Assert.ThrowsAsync<Exception>(() => target.DeleteAsync(TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to delete the configuration ""CALCTRACE"" of application ""Sample"".", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Contains("does not exist", exception.Message);
            Assert.Equal(new[] { "CALCCACHE Basic" }, configurations.Keys);
        }

        #endregion

        #region Edit Several

        [Fact(DisplayName = "ConfigurationTests - EditConfigurationsAsync_PutsTheListInOrder_AndReturnsTheConfigurationsAsEdited")]
        public async Task EditConfigurationsAsync_PutsTheListInOrder_AndReturnsTheConfigurationsAsEdited()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);

            var edited = await application.EditConfigurationsAsync(new[]
            {
                new KeyValuePair<string, string>(" CALCTRACE ",     " OFF "),
                new KeyValuePair<string, string>("CALCCACHE Basic", "TRUE"),
            }, TestContext.Current.CancellationToken);

            var request = LastOperation(stub);
            var body    = JArray.Parse(Body(request));

            Assert.StartsWith($"PUT {_configurations} ", request);

            // The keys are as the server will have them, in the order given, and the values are sent as given.
            Assert.Equal(new[] { "CALCTRACE", "CALCCACHE Basic" }, body.Select(entry => (string)entry["key"]));
            Assert.Equal(new[] { " OFF ",     "TRUE" },            body.Select(entry => (string)entry["value"]));

            Assert.Equal(new[] { "CALCTRACE", "CALCCACHE Basic" }, edited.Select(configuration => configuration.Key));
            Assert.Equal(new[] { "OFF",       "TRUE" },            edited.Select(configuration => configuration.Value));
            Assert.All(edited, configuration => Assert.Same(application, configuration.Application));

            Assert.Equal("OFF",  configurations["CALCTRACE"]);
            Assert.Equal("TRUE", configurations["CALCCACHE Basic"]);

            // An object from the answer is edited through the endpoint of its key.
            await edited[0].EditAsync("ON", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_configurations}/CALCTRACE ", LastOperation(stub));
        }

        [Fact(DisplayName = "ConfigurationTests - EditConfigurationsAsync_AsksForJson_AndSendsTheCredentials")]
        public async Task EditConfigurationsAsync_AsksForJson_AndSendsTheCredentials()
        {
            using var stub = Stub(out _);

            await (await GetApplicationAsync(stub)).EditConfigurationsAsync(new[] { new KeyValuePair<string, string>("CALCTRACE", "OFF") }, TestContext.Current.CancellationToken);

            // The edit is hand-written, so what a generated method sets for the request is set by it.
            var request = LastOperation(stub);

            Assert.Contains("Content-Type: application/json", request, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Accept: application/json",       request, StringComparison.OrdinalIgnoreCase);
            Assert.Contains($"Authorization: Basic {Convert.ToBase64String(Encoding.ASCII.GetBytes("admin:password"))}", request, StringComparison.OrdinalIgnoreCase);
        }

        [Fact(DisplayName = "ConfigurationTests - EditConfigurationsAsync_WithNoValues_AsksTheServerNothing")]
        public async Task EditConfigurationsAsync_WithNoValues_AsksTheServerNothing()
        {
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            var edited = await application.EditConfigurationsAsync(Array.Empty<KeyValuePair<string, string>>(), TestContext.Current.CancellationToken);

            Assert.NotNull(edited);
            Assert.Empty(edited);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "ConfigurationTests - EditConfigurationsAsync_WithNullValues_Throws_AndAsksTheServerNothing")]
        public async Task EditConfigurationsAsync_WithNullValues_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => application.EditConfigurationsAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal("values", exception.ParamName);
            Assert.Equal(requests, stub.Requests.Count);
        }

        [Theory(DisplayName = "ConfigurationTests - EditConfigurationsAsync_WithABlankKeyOrANullValue_Throws_AndEditsNothing")]
        [InlineData(null,        "OFF")]
        [InlineData("",          "OFF")]
        [InlineData("   ",       "OFF")]
        [InlineData("\u0001",    "OFF")]
        [InlineData("SUPNA",     null)]
        public async Task EditConfigurationsAsync_WithABlankKeyOrANullValue_Throws_AndEditsNothing( string key, string value )
        {
            // What the server would refuse for want of a key or a value is refused before any of the list is sent, because the server
            // leaves what it edited before it refused one edited.
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);
            var requests    = stub.Requests.Count;

            var exception = await Assert.ThrowsAnyAsync<ArgumentException>(() => application.EditConfigurationsAsync(new[]
            {
                new KeyValuePair<string, string>("CALCTRACE", "OFF"),
                new KeyValuePair<string, string>(key,         value),
            }, TestContext.Current.CancellationToken));

            Assert.Equal("values", exception.ParamName);

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal("ON",     configurations["CALCTRACE"]);
        }

        [Fact(DisplayName = "ConfigurationTests - EditConfigurationsAsync_Refused_ThrowsWithTheServersMessage_AndLeavesThoseBeforeItEdited")]
        public async Task EditConfigurationsAsync_Refused_ThrowsWithTheServersMessage_AndLeavesThoseBeforeItEdited()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);

            var exception = await Assert.ThrowsAsync<Exception>(() => application.EditConfigurationsAsync(new[]
            {
                new KeyValuePair<string, string>("CALCTRACE", "OFF"),
                new KeyValuePair<string, string>("QUERYTRACE", "-1"),
            }, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to edit the configurations of application ""Sample"".", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.Contains("QUERYTRACE", exception.Message);
            Assert.Contains("does not exist", exception.Message);

            // It is not all or nothing.
            Assert.Equal("OFF", configurations["CALCTRACE"]);
            Assert.False(configurations.ContainsKey("QUERYTRACE"));
        }

        [Theory(DisplayName = "ConfigurationTests - EditConfigurationsAsync_WhenTheAnswerHasFewerConfigurations_ReturnsThoseItHas")]
        [InlineData("[]",                                                  0)]
        [InlineData("null",                                                0)]
        [InlineData("",                                                    0)]
        [InlineData(@"[null,{""key"":""CALCTRACE"",""value"":""OFF""}]", 1)]
        public async Task EditConfigurationsAsync_WhenTheAnswerHasFewerConfigurations_ReturnsThoseItHas( string answer, int count )
        {
            using var stub = Stub(out _, refuse: requestLine => requestLine.StartsWith("PUT ") && requestLine.Contains("/configurations ") ? (HttpStatusCode.OK, answer) : null);

            var edited = await (await GetApplicationAsync(stub)).EditConfigurationsAsync(new[] { new KeyValuePair<string, string>("CALCTRACE", "OFF") }, TestContext.Current.CancellationToken);

            Assert.Equal(count, edited.Count);
        }

        #endregion

        #region Cancellation And Synchronous Forms

        [Fact(DisplayName = "ConfigurationTests - EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing()
        {
            using var stub      = Stub(out var configurations);
            using var cancelled = new CancellationTokenSource();

            var application   = await GetApplicationAsync(stub);
            var configuration = await application.GetConfigurationAsync("CALCTRACE", TestContext.Current.CancellationToken);

            cancelled.Cancel();

            // A caller that cancels is told so, as it is by every other member, and not given an exception that says the call failed.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.CreateConfigurationAsync("SUPNA", "ON", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetConfigurationAsync("CALCTRACE", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.GetConfigurationKeysAsync(cancellationToken: cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => application.EditConfigurationsAsync(new[] { new KeyValuePair<string, string>("CALCTRACE", "OFF") }, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => configuration.EditAsync("OFF", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => configuration.DeleteAsync(cancelled.Token));

            Assert.Equal("ON", configuration.Value);
            Assert.Equal(new[] { "CALCCACHE Basic", "CALCTRACE" }, configurations.Keys.OrderBy(key => key, StringComparer.Ordinal));
            Assert.Equal("ON", configurations["CALCTRACE"]);
        }

        [Fact(DisplayName = "ConfigurationTests - TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes")]
        public async Task TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes()
        {
            using var stub = Stub(out var configurations);

            var application = await GetApplicationAsync(stub);

            var created = application.CreateConfiguration("SUPNA", "ON");

            Assert.StartsWith($"POST {_configurations} ", LastOperation(stub));
            Assert.Equal("ON", created.Value);

            var got = application.GetConfiguration("SUPNA");

            Assert.StartsWith($"GET {_configurations}/SUPNA ", stub.Requests.Last());
            Assert.Equal("ON", got.Value);

            // The key is sent as given, and both filters are passed on.
            Assert.Equal("supna", application.GetConfiguration("supna").Key);
            Assert.StartsWith($"GET {_configurations}/supna ", stub.Requests.Last());
            Assert.Empty(application.GetConfigurationKeys("CALCTRACE", false));

            Assert.Equal(6, application.GetConfigurationKeys().Count);
            Assert.Equal(new[] { "CALCTRACE" }, application.GetConfigurationKeys("CALCTRACE", true).Select(key => key.Key));

            Assert.Same(got, got.Edit("OFF"));
            Assert.Equal("OFF", configurations["SUPNA"]);

            var edited = application.EditConfigurations(new[] { new KeyValuePair<string, string>("SUPNA", "ON"), new KeyValuePair<string, string>("CALCTRACE", "OFF") });

            Assert.Equal(new[] { "SUPNA", "CALCTRACE" }, edited.Select(configuration => configuration.Key));
            Assert.Equal("ON",  configurations["SUPNA"]);
            Assert.Equal("OFF", configurations["CALCTRACE"]);

            got.Delete();

            Assert.StartsWith($"DELETE {_configurations}/SUPNA ", LastOperation(stub));
            Assert.False(configurations.ContainsKey("SUPNA"));
        }

        [Fact(DisplayName = "ConfigurationTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            using var stub = Stub(out _);

            var application = await GetApplicationAsync(stub);

            // A caller on a window's thread would never be given the thread back for the first thing awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                var created = application.CreateConfiguration("SUPNA", "ON");

                application.GetConfiguration("SUPNA");
                application.GetConfigurationKeys();
                application.EditConfigurations(new[] { new KeyValuePair<string, string>("SUPNA", "OFF") });

                created.Edit("ON");
                created.Delete();
            });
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
        /// Returns a stub of a server that has the application Sample, which has the configurations CALCTRACE and CALCCACHE Basic, and
        /// answers for them as the server does: its key is matched without regard to case and answered as it was asked, it drops the whitespace
        /// around a value, it refuses a key that is not one of the settings, a configuration that exists already, a configuration that does
        /// not exist and an empty value with HTTP 400, and it takes the first word of a value of several for part of the key, which it
        /// answers HTTP 400 to as well. It edits a list in order, and stops at the first it refuses. That is part of what the server does:
        /// what it does with a value that a setting cannot have is not checked by it, and the live tests cover that.
        /// </summary>
        /// <param name="configurations">The configurations the stub holds, by key, which change as the stub's server does.</param>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        private static LoopbackEssbaseStub Stub( out Dictionary<string, string> configurations, Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null )
        {
            var held = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["CALCTRACE"] = "ON", ["CALCCACHE Basic"] = "FALSE" };

            configurations = held;

            LoopbackEssbaseStub stub = null;

            string Entry( string key, string value ) => new JObject { ["key"] = key, ["value"] = value, ["configured"] = false }.ToString(Formatting.None);

            (HttpStatusCode, string) Refused( string message ) => (HttpStatusCode.BadRequest, new JObject { ["errorMessage"] = message }.ToString(Formatting.None));
            (HttpStatusCode, string) Missing( string key )     => Refused($"Application configuration '{key}' does not exist in the application - 'Sample'");

            string Dropped( string text ) => text.Trim(' ', '\t', '\r', '\n');

            string Received()
            {
                // The request being answered is the last the stub has kept, and the tests send one at a time.
                lock ( stub.Requests )
                {
                    var request = stub.Requests.Last();

                    return request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);
                }
            }

            // Stores a value of several words as the server does, which is as a key of the first word after the key, and a value of the rest.
            bool Split( string key, string value )
            {
                var at = value.IndexOfAny(new[] { ' ', '\t' });

                if ( at < 0 )
                    return false;

                held[$"{key} {value.Substring(0, at)}"] = Dropped(value.Substring(at + 1));

                return true;
            }

            stub = new LoopbackEssbaseStub()
            {
                ResponseProvider = requestLine =>
                {
                    if ( refuse?.Invoke(requestLine) is { } refusal )
                        return refusal;

                    var parts  = requestLine.Split(' ');
                    var method = parts[0];
                    var path   = parts[1].Split('?')[0];
                    var query  = parts[1].IndexOf('?') < 0
                        ? new Dictionary<string, string>()
                        : parts[1].Substring(parts[1].IndexOf('?') + 1).Split('&').Select(pair => pair.Split('=')).ToDictionary(pair => pair[0], pair => pair.Length > 1 ? Uri.UnescapeDataString(pair[1]) : string.Empty);

                    if ( method == "GET" && path.EndsWith("/applications/Sample") )
                        return (HttpStatusCode.OK, @"{""name"":""Sample"",""status"":""started""}");

                    if ( method == "GET" && path.EndsWith("/applications/Sample/configurationkeys") )
                    {
                        query.TryGetValue("configured", out var configured);

                        IEnumerable<string> keys;

                        if ( configured == "true" )
                            keys = held.Keys.OrderBy(key => key, StringComparer.Ordinal);
                        else
                        {
                            var taken = held.Keys.Select(key => key.Split(' ')[0]).ToHashSet(StringComparer.OrdinalIgnoreCase);

                            keys = _catalog.Select(setting => setting.Key).Where(key => configured != "false" || !taken.Contains(key));
                        }

                        if ( query.TryGetValue("key", out var wanted) )
                            keys = keys.Where(key => string.Equals(key, wanted, StringComparison.OrdinalIgnoreCase));

                        // The server marks every setting as not configured, whichever it is.
                        var items = keys.Select(key => (Key: key, Setting: _catalog.Single(setting => setting.Key == key.Split(' ')[0]))).Select(item => new JObject
                        {
                            ["key"]         = item.Key,
                            ["description"] = $"Description of {item.Setting.Key}.",
                            ["syntax"]      = item.Setting.Syntax,
                            ["example"]     = item.Setting.Example,
                            ["configured"]  = false,
                        });

                        return (HttpStatusCode.OK, new JObject { ["items"] = new JArray(items) }.ToString(Formatting.None));
                    }

                    if ( path.EndsWith("/applications/Sample/configurations") )
                    {
                        if ( method == "GET" )
                            return (HttpStatusCode.OK, new JObject { ["items"] = new JArray(held.Select(configuration => JObject.Parse(Entry(configuration.Key, configuration.Value)))) }.ToString(Formatting.None));

                        if ( method == "POST" )
                        {
                            var body  = JObject.Parse(Received());
                            var asked = (string)body["key"];

                            if ( string.IsNullOrEmpty(asked) )
                                return Refused("Application configuration key is null or empty");

                            if ( body["value"] is not { Type: JTokenType.String } token )
                                return Refused("NULL argument (3) passed to ESSAPI function setApplicationConfigEntry");

                            var key   = Dropped(asked);
                            var value = Dropped((string)token);

                            if ( !_catalog.Any(setting => string.Equals(setting.Key, key.Split(' ')[0], StringComparison.OrdinalIgnoreCase)) )
                                return Refused("[Invalid configuration property]");

                            if ( held.ContainsKey(key) )
                                return Refused($"Application configuration '{key}' already exists in the application - 'Sample'");

                            if ( Split(key, value) )
                                return Missing(key);

                            held[key] = value;

                            return (HttpStatusCode.OK, Entry(asked, value));
                        }

                        if ( method == "PUT" )
                        {
                            var edited = new JArray();

                            foreach ( var entry in JArray.Parse(Received()).OfType<JObject>() )
                            {
                                var asked = (string)entry["key"];
                                var value = entry["value"] is { Type: JTokenType.String } token ? Dropped((string)token) : null;

                                if ( string.IsNullOrEmpty(value) )
                                    return Refused($"Application configuration value is null or empty for - '{asked}' ");

                                if ( !held.ContainsKey(Dropped(asked)) )
                                    return Missing(Dropped(asked));

                                held[Dropped(asked)] = value;

                                edited.Add(JObject.Parse(Entry(asked, value)));
                            }

                            return (HttpStatusCode.OK, edited.ToString(Formatting.None));
                        }
                    }

                    if ( Regex.Match(path, @"/applications/Sample/configurations/(?<key>[^/]+)$") is not { Success: true } match )
                        return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");

                    var asking = Uri.UnescapeDataString(match.Groups["key"].Value);

                    if ( method == "PUT" )
                    {
                        var value = JObject.Parse(Received())["value"] is { Type: JTokenType.String } token ? Dropped((string)token) : null;

                        if ( string.IsNullOrEmpty(value) )
                            return Refused($"Application configuration value is null or empty for - '{asking}' ");

                        if ( !held.ContainsKey(asking) )
                            return Missing(asking);

                        if ( value.IndexOfAny(new[] { ' ', '\t' }) >= 0 )
                        {
                            // The server removes the configuration, and stores the other words under a longer key.
                            held.Remove(asking);
                            Split(asking, value);

                            return Missing(asking);
                        }

                        held[asking] = value;

                        return (HttpStatusCode.OK, Entry(asking, value));
                    }

                    if ( !held.ContainsKey(asking) )
                        return Missing(asking);

                    if ( method == "DELETE" )
                    {
                        held.Remove(asking);

                        return (HttpStatusCode.NoContent, string.Empty);
                    }

                    return (HttpStatusCode.OK, Entry(asking, held[asking]));
                }
            };

            return stub;
        }

        #endregion
    }
}
