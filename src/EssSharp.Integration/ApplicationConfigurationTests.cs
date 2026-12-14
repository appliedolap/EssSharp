using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(ApplicationConfigurationTests), DisableParallelization = true), CollectionPriority(16)]
    public class ApplicationConfigurationTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The configurations of an application against Essbase: the settings the server describes, and a configuration that is created,
    /// got, edited singly and in a list, and deleted. The tests work in an application they create themselves, under a name no other test
    /// uses, and delete the application at the end (and at the start, should a failed run have left it), so no configuration of an
    /// application the server holds is changed.
    /// </summary>
    [Collection(nameof(ApplicationConfigurationTests)), Trait("type", "execute")]
    public class ApplicationConfigurationTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public ApplicationConfigurationTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName = @"esssharp_cfg_a";
        private const string CubeName        = @"Placeholder";

        [Fact(DisplayName = @"ApplicationConfigurationTests - 01 - Essbase_ConfigurationKeys_AreTheSettingsTheServerDescribes_AndCanBeFiltered"), Priority(01)]
        public async Task Essbase_ConfigurationKeys_AreTheSettingsTheServerDescribes_AndCanBeFiltered()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server);

                // A new application has no configurations, and the server describes the settings it could have.
                Assert.Empty(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                var keys = await application.GetConfigurationKeysAsync(cancellationToken: TestContext.Current.CancellationToken);

                Assert.True(keys.Count > 20);
                Assert.All(keys, key => Assert.False(string.IsNullOrWhiteSpace(key.Key)));

                var calcTrace = keys.Single(key => key.Key == @"CALCTRACE");

                Assert.False(string.IsNullOrWhiteSpace(calcTrace.Description));
                Assert.Contains(@"CALCTRACE", calcTrace.Syntax);
                Assert.Contains(@"CALCTRACE", calcTrace.Example);

                // The server matches a key whole, without regard to case, so part of a key finds nothing.
                Assert.Equal(new[] { @"CALCTRACE" }, (await application.GetConfigurationKeysAsync(@"calctrace", cancellationToken: TestContext.Current.CancellationToken)).Select(key => key.Key));
                Assert.Empty(await application.GetConfigurationKeysAsync(@"CALC", cancellationToken: TestContext.Current.CancellationToken));

                // Whether the application has configured them is asked for, and not told by the entries.
                Assert.Empty(await application.GetConfigurationKeysAsync(configured: true, cancellationToken: TestContext.Current.CancellationToken));
                Assert.Equal(keys.Count, (await application.GetConfigurationKeysAsync(configured: false, cancellationToken: TestContext.Current.CancellationToken)).Count);

                await application.CreateConfigurationAsync(@"CALCTRACE", @"ON", TestContext.Current.CancellationToken);

                Assert.Equal(new[] { @"CALCTRACE" }, (await application.GetConfigurationKeysAsync(configured: true, cancellationToken: TestContext.Current.CancellationToken)).Select(key => key.Key));
                Assert.Equal(keys.Count - 1, (await application.GetConfigurationKeysAsync(configured: false, cancellationToken: TestContext.Current.CancellationToken)).Count);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationConfigurationTests - 02 - Essbase_Configuration_CanBeCreated_Got_Edited_AndDeleted"), Priority(02)]
        public async Task Essbase_Configuration_CanBeCreated_Got_Edited_AndDeleted()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server);

                var created = await application.CreateConfigurationAsync(@"CALCTRACE", @"ON", TestContext.Current.CancellationToken);

                Assert.Equal(@"CALCTRACE", created.Key);
                Assert.Equal(@"ON",        created.Value);
                Assert.Same(application,   created.Application);

                // The server matches a key without regard to case, and answers it as it was asked.
                var got = await application.GetConfigurationAsync(@"calctrace", TestContext.Current.CancellationToken);

                Assert.Equal(@"calctrace", got.Key);
                Assert.Equal(@"ON",        got.Value);

                var listed = Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                Assert.Equal(@"CALCTRACE", listed.Key);
                Assert.Equal(@"ON",        listed.Value);

                // The configuration takes the value the server stored, which has no whitespace around it.
                Assert.Same(created, await created.EditAsync(@"  OFF ", TestContext.Current.CancellationToken));

                Assert.Equal(@"OFF", created.Value);
                Assert.Equal(@"OFF", (await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken)).Value);

                // The server refuses an empty value, and the configuration keeps its value.
                var empty = await Assert.ThrowsAsync<Exception>(() => created.EditAsync(string.Empty, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit the configuration ""CALCTRACE"" of application ""esssharp_cfg_a"".", empty.Message);
                Assert.Contains(@"null or empty", empty.Message);
                Assert.Equal(@"OFF", created.Value);

                // The server drops the whitespace around a key and a value when it creates one too, and does not check the value of every
                // setting: it stores MAYBE for this one, which is written TRUE | FALSE, and so it does when the value is edited.
                var padded = await application.CreateConfigurationAsync(@" IGNORECONSTANTS ", @"  MAYBE ", TestContext.Current.CancellationToken);

                Assert.Equal(@"IGNORECONSTANTS", padded.Key);
                Assert.Equal(@"MAYBE",           padded.Value);

                Assert.Equal(@"PERHAPS", (await padded.EditAsync(@"PERHAPS", TestContext.Current.CancellationToken)).Value);

                // A value of non-ASCII characters is stored as given.
                Assert.Equal("héllo✓", (await padded.EditAsync("héllo✓", TestContext.Current.CancellationToken)).Value);
                Assert.Equal("héllo✓", (await application.GetConfigurationAsync(@"IGNORECONSTANTS", TestContext.Current.CancellationToken)).Value);

                // It does check the value of some: a setting that takes a number is refused a run of letters, and nothing is created.
                var grid = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync(@"MAX_RESPONSE_GRID_SIZE", @"abc", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to create the configuration ""MAX_RESPONSE_GRID_SIZE"" of application ""esssharp_cfg_a"".", grid.Message);
                Assert.Contains(@"Invalid value", grid.Message);
                Assert.DoesNotContain(@"MAX_RESPONSE_GRID_SIZE", (await application.GetConfigurationsAsync(TestContext.Current.CancellationToken)).Select(configuration => configuration.Key));

                // The server refuses a key it has no setting for, and a configuration the application has already, and it changes nothing.
                var unknown = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync(@"NOSUCHKEY", @"1", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to create the configuration ""NOSUCHKEY"" of application ""esssharp_cfg_a"".", unknown.Message);
                Assert.Contains(@"Invalid configuration property", unknown.Message);

                var duplicate = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync(@"CALCTRACE", @"ON", TestContext.Current.CancellationToken));

                Assert.Contains(@"already exists", duplicate.Message);
                Assert.Equal(@"OFF", (await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken)).Value);

                Assert.Equal(new[] { @"CALCTRACE", @"IGNORECONSTANTS" }, (await application.GetConfigurationsAsync(TestContext.Current.CancellationToken)).Select(configuration => configuration.Key).OrderBy(key => key, StringComparer.Ordinal));

                // The server answers HTTP 400, not 404, for a configuration the application does not have, whether or not the key is a setting.
                foreach ( var key in new[] { @"QUERYTRACE", @"NOSUCHKEY" } )
                {
                    var missing = await Assert.ThrowsAsync<Exception>(() => application.GetConfigurationAsync(key, TestContext.Current.CancellationToken));

                    Assert.StartsWith($@"Unable to get the configuration ""{key}"" of application ""esssharp_cfg_a"".", missing.Message);
                    Assert.Contains(@"does not exist", missing.Message);
                    Assert.True(IsBadRequest(missing), @"The server did not answer HTTP 400.");
                }

                // The server matches the key of an edit and of a delete without regard to case too, and the configuration has the key it was
                // asked for by.
                var lowercase = await application.GetConfigurationAsync(@"calctrace", TestContext.Current.CancellationToken);

                Assert.Equal(@"ON", (await lowercase.EditAsync(@"ON", TestContext.Current.CancellationToken)).Value);
                Assert.Equal(@"calctrace", lowercase.Key);
                Assert.Equal(@"ON", (await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken)).Value);

                // Deleting it removes it, and deleting it again is refused. An edit of one that is gone is refused too, and does not add it.
                var other = await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken);

                await lowercase.DeleteAsync(TestContext.Current.CancellationToken);

                Assert.Equal(new[] { @"IGNORECONSTANTS" }, (await application.GetConfigurationsAsync(TestContext.Current.CancellationToken)).Select(configuration => configuration.Key));

                var again = await Assert.ThrowsAsync<Exception>(() => created.DeleteAsync(TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to delete the configuration ""CALCTRACE"" of application ""esssharp_cfg_a"".", again.Message);
                Assert.Contains(@"does not exist", again.Message);

                var gone = await Assert.ThrowsAsync<Exception>(() => other.EditAsync(@"ON", TestContext.Current.CancellationToken));

                Assert.Contains(@"does not exist", gone.Message);
                Assert.Equal(@"ON", other.Value);
                Assert.Equal(new[] { @"IGNORECONSTANTS" }, (await application.GetConfigurationsAsync(TestContext.Current.CancellationToken)).Select(configuration => configuration.Key));

                await padded.DeleteAsync(TestContext.Current.CancellationToken);

                Assert.Empty(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationConfigurationTests - 03 - Essbase_Configuration_OfASettingForACube_IsGivenTheCubesNameInItsKey"), Priority(03)]
        public async Task Essbase_Configuration_OfASettingForACube_IsGivenTheCubesNameInItsKey()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server);
                var key         = $@"CALCCACHE {CubeName}";

                // The key has the cube's name in it, as the list of the application's configurations has it, and it is the key to get,
                // edit and delete the configuration by. A key with a space in it is sent whole.
                var created = await application.CreateConfigurationAsync(key, @"FALSE", TestContext.Current.CancellationToken);

                Assert.Equal(key,     created.Key);
                Assert.Equal(@"FALSE", created.Value);

                Assert.Equal(key, Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken)).Key);

                var got = await application.GetConfigurationAsync(key, TestContext.Current.CancellationToken);

                Assert.Equal(key,     got.Key);
                Assert.Equal(@"FALSE", got.Value);

                // The key without the cube's name is not refused, as one for a configuration the application does not have is, but gives a
                // value that is not the one of this configuration.
                var unqualified = await application.GetConfigurationAsync(@"CALCCACHE", TestContext.Current.CancellationToken);

                Assert.Equal(@"CALCCACHE", unqualified.Key);
                Assert.NotEqual(@"FALSE", unqualified.Value, StringComparer.OrdinalIgnoreCase);

                Assert.Equal(@"TRUE", (await got.EditAsync(@"TRUE", TestContext.Current.CancellationToken)).Value);
                Assert.Equal(@"TRUE", (await application.GetConfigurationAsync(key, TestContext.Current.CancellationToken)).Value);

                Assert.Equal(new[] { key }, (await application.GetConfigurationKeysAsync(configured: true, cancellationToken: TestContext.Current.CancellationToken)).Select(entry => entry.Key));

                await got.DeleteAsync(TestContext.Current.CancellationToken);

                Assert.Empty(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationConfigurationTests - 04 - Essbase_Configuration_WithAValueOfSeveralWords_IsSplitByTheServer_AsTheDocumentationSays"), Priority(04)]
        public async Task Essbase_Configuration_WithAValueOfSeveralWords_IsSplitByTheServer_AsTheDocumentationSays()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server);

                // The server takes the first word of a value of several for part of the key, stores the configuration so, and then answers
                // HTTP 400, which is thrown.
                var create = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync(@"IGNORECONSTANTS", @"a b", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to create the configuration ""IGNORECONSTANTS"" of application ""esssharp_cfg_a"".", create.Message);

                var stored = Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                Assert.Equal(@"IGNORECONSTANTS a", stored.Key);
                Assert.Equal(@"b",                 stored.Value);

                await stored.DeleteAsync(TestContext.Current.CancellationToken);

                // An edit to such a value removes the configuration it edits and stores the other, and the configuration it was made of keeps
                // its value.
                var target = await application.CreateConfigurationAsync(@"IGNORECONSTANTS", @"TRUE", TestContext.Current.CancellationToken);
                var edit   = await Assert.ThrowsAsync<Exception>(() => target.EditAsync(@"c d", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit the configuration ""IGNORECONSTANTS"" of application ""esssharp_cfg_a"".", edit.Message);
                Assert.Equal(@"TRUE", target.Value);

                var left = Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                Assert.Equal(@"IGNORECONSTANTS c", left.Key);
                Assert.Equal(@"d",                 left.Value);

                await left.DeleteAsync(TestContext.Current.CancellationToken);

                // The same is so of a list: the server removes the configuration, stores the other words under a longer key, and answers
                // HTTP 400, whichever endpoint edits it.
                target = await application.CreateConfigurationAsync(@"IGNORECONSTANTS", @"TRUE", TestContext.Current.CancellationToken);

                var several = await Assert.ThrowsAsync<Exception>(() => application.EditConfigurationsAsync(new[] { new KeyValuePair<string, string>(@"IGNORECONSTANTS", @"e f") }, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit the configurations of application ""esssharp_cfg_a"".", several.Message);

                left = Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                Assert.Equal(@"IGNORECONSTANTS e", left.Key);
                Assert.Equal(@"f",                 left.Value);

                await left.DeleteAsync(TestContext.Current.CancellationToken);

                // Given in the value of a setting that takes a cube's name, the name is stored in the key, and the server answers HTTP 400 or
                // with a value that is not the one it stored.
                var cubeKey  = $@"CALCCACHE {CubeName}";
                var answered = await application.CreateConfigurationAsync(@"CALCCACHE", $@"{CubeName} FALSE", TestContext.Current.CancellationToken);

                Assert.NotEqual(@"FALSE", answered.Value, StringComparer.OrdinalIgnoreCase);

                var storedAs = Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                Assert.Equal(cubeKey,  storedAs.Key);
                Assert.Equal(@"FALSE", storedAs.Value);

                await storedAs.DeleteAsync(TestContext.Current.CancellationToken);

                var number = await Assert.ThrowsAsync<Exception>(() => application.CreateConfigurationAsync(@"QUERYRESULTLIMIT", $@"{CubeName} 100000", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to create the configuration ""QUERYRESULTLIMIT"" of application ""esssharp_cfg_a"".", number.Message);

                storedAs = Assert.Single(await application.GetConfigurationsAsync(TestContext.Current.CancellationToken));

                Assert.Equal($@"QUERYRESULTLIMIT {CubeName}", storedAs.Key);
                Assert.Equal(@"100000",                      storedAs.Value);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"ApplicationConfigurationTests - 05 - Essbase_Configurations_CanBeEditedInOneRequest_ButNotAllOrNothing"), Priority(05)]
        public async Task Essbase_Configurations_CanBeEditedInOneRequest_ButNotAllOrNothing()
        {
            var server = GetEssServer();

            try
            {
                var application = await CreateApplicationAsync(server);

                await application.CreateConfigurationAsync(@"CALCTRACE", @"ON", TestContext.Current.CancellationToken);
                await application.CreateConfigurationAsync(@"SUPNA", @"ON", TestContext.Current.CancellationToken);
                await application.CreateConfigurationAsync(@"IGNORECONSTANTS", @"TRUE", TestContext.Current.CancellationToken);

                // The server edits the list in order, and the configurations are as it stored them, without the whitespace around a value.
                var edited = await application.EditConfigurationsAsync(new[]
                {
                    new KeyValuePair<string, string>(@" SUPNA ",   @"  OFF "),
                    new KeyValuePair<string, string>(@"calctrace", @"OFF"),
                }, TestContext.Current.CancellationToken);

                Assert.Equal(new[] { @"SUPNA", @"CALCTRACE" }, edited.Select(configuration => configuration.Key), StringComparer.OrdinalIgnoreCase);
                Assert.Equal(new[] { @"OFF",   @"OFF" },       edited.Select(configuration => configuration.Value));
                Assert.All(edited, configuration => Assert.Same(application, configuration.Application));

                Assert.Equal(@"OFF",  (await application.GetConfigurationAsync(@"SUPNA", TestContext.Current.CancellationToken)).Value);
                Assert.Equal(@"OFF",  (await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken)).Value);
                Assert.Equal(@"TRUE", (await application.GetConfigurationAsync(@"IGNORECONSTANTS", TestContext.Current.CancellationToken)).Value);

                // An object of the answer is edited and deleted like any other.
                await edited[0].EditAsync(@"ON", TestContext.Current.CancellationToken);

                Assert.Equal(@"ON", (await application.GetConfigurationAsync(@"SUPNA", TestContext.Current.CancellationToken)).Value);

                // The server refuses a value that a setting of ON | OFF cannot have, which it does not for every setting, and the
                // configuration keeps its value.
                var supna     = await application.GetConfigurationAsync(@"SUPNA", TestContext.Current.CancellationToken);
                var impossible = await Assert.ThrowsAsync<Exception>(() => supna.EditAsync(@"MAYBE", TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit the configuration ""SUPNA"" of application ""esssharp_cfg_a"".", impossible.Message);
                Assert.Contains(@"boolean value is invalid", impossible.Message);
                Assert.Equal(@"ON", supna.Value);

                // The server refuses a configuration the application does not have, and an edit never adds one. It does not undo what it edited
                // before, and does not go on to what follows.
                var refused = await Assert.ThrowsAsync<Exception>(() => application.EditConfigurationsAsync(new[]
                {
                    new KeyValuePair<string, string>(@"CALCTRACE",       @"ON"),
                    new KeyValuePair<string, string>(@"QUERYTRACE",      @"-1"),
                    new KeyValuePair<string, string>(@"IGNORECONSTANTS", @"FALSE"),
                }, TestContext.Current.CancellationToken));

                Assert.StartsWith(@"Unable to edit the configurations of application ""esssharp_cfg_a"".", refused.Message);
                Assert.Contains(@"QUERYTRACE", refused.Message);
                Assert.Contains(@"does not exist", refused.Message);

                Assert.Equal(@"ON",   (await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken)).Value);
                Assert.Equal(@"TRUE", (await application.GetConfigurationAsync(@"IGNORECONSTANTS", TestContext.Current.CancellationToken)).Value);
                Assert.Equal(3, (await application.GetConfigurationsAsync(TestContext.Current.CancellationToken)).Count);

                // What the server would refuse for want of a key or a value is refused before it is asked, so nothing before it is edited.
                await Assert.ThrowsAnyAsync<ArgumentException>(() => application.EditConfigurationsAsync(new[]
                {
                    new KeyValuePair<string, string>(@"CALCTRACE", @"OFF"),
                    new KeyValuePair<string, string>(@" ",         @"OFF"),
                }, TestContext.Current.CancellationToken));

                Assert.Equal(@"ON", (await application.GetConfigurationAsync(@"CALCTRACE", TestContext.Current.CancellationToken)).Value);

                // An empty list is not sent.
                Assert.Empty(await application.EditConfigurationsAsync(Array.Empty<KeyValuePair<string, string>>(), TestContext.Current.CancellationToken));
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        #region Helpers

        private static bool IsBadRequest( Exception exception )
        {
            for ( var current = exception; current is not null; current = current.InnerException )
            {
                if ( current is ApiException { ErrorCode: 400 } || current is WebException { Response: WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } } )
                    return true;
            }

            return false;
        }

        private static async Task<IEssApplication> CreateApplicationAsync( IEssServer server )
        {
            await DeleteApplicationIfPresentAsync(server);

            return await server.CreateApplicationAsync(ApplicationName, CubeName, cancellationToken: TestContext.Current.CancellationToken);
        }

        private static async Task DeleteApplicationIfPresentAsync( IEssServer server )
        {
            var existing = (await server.GetApplicationsAsync(TestContext.Current.CancellationToken)).FirstOrDefault(candidate => candidate.Name == ApplicationName);

            if ( existing != null )
                await existing.DeleteAsync(TestContext.Current.CancellationToken);
        }

        #endregion
    }
}
