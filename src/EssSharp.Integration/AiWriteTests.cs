using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Integration.Setup;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(AiWriteTests), DisableParallelization = true), CollectionPriority(38)]
    public class AiWriteTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// The AI members that change something, against Essbase with an AI connection named <c>ess_ai_genai</c>. The tests work on an
    /// application, an AI connection, credentials and chat profiles that they make themselves and delete, and only read the AI
    /// connection of the server. They are skipped on a server without that connection, and what needs the chat model is skipped when
    /// the model does not answer. The test of credentials, chat profiles and vector indexes runs only when the test settings set
    /// <c>AiQuery:ConnectionWriteTests</c>.
    /// </summary>
    /// <remarks>
    /// Deleting an AI connection drops the credentials that it names from the database, whatever else names them. The connection of
    /// the tests therefore names only credentials of the tests, and is not deleted when it names any other.
    /// </remarks>
    [Collection(nameof(AiWriteTests)), Trait("type", "execute")]
    public class AiWriteTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public AiWriteTests( ITestOutputHelper output ) : base(output) { }

        private const string SharedConnection = @"ess_ai_genai";
        private const string SharedDatabase   = @"ess_ai_database";
        private const string ApplicationName  = @"esssharp_c17_live";
        private const string OwnConnection    = @"esssharp_c17_genai";
        private const string VectorCredential = @"esssharp_c17_vector";
        private const string ChatCredential   = @"esssharp_c17_chat";
        private const string OwnPrefix        = @"esssharp_c17_";

        // The connection of the tests names this as its chat credential. It is made as a vector credential, which the server takes,
        // since the server makes a chat credential only when the chat model answers.
        private const string ConnectionChatCredential = @"esssharp_c17_connchat";

        // A chat profile stays in the database until it is deleted, so each run has names of its own.
        private static readonly string Run = Guid.NewGuid().ToString("N").Substring(0, 8);

        [Fact(DisplayName = @"AiWriteTests - 01 - Essbase_OutlineOfAnApplicationWithAnAiConnection_CanBeVectorized_AndSearched"), Priority(01)]
        public async Task Essbase_OutlineOfAnApplicationWithAnAiConnection_CanBeVectorized_AndSearched()
        {
            var server = await GetAiServerAsync();
            var token  = TestContext.Current.CancellationToken;

            try
            {
                var (application, cube) = await CreateAssociatedCopyOfSampleBasicAsync(server);

                Assert.Equal(SharedConnection, await application.GetAiConnectionNameAsync(token));
                Assert.Null(await cube.GetOutlineVectorizationDateAsync(token));

                var before = DateTime.UtcNow.AddMinutes(-5);
                var job    = await cube.VectorizeOutlineAsync(token);

                job.ThrowIfFailed();

                Assert.Equal(EssJobType.VectorizeOutline, job.JobType);
                Assert.Equal(EssJobStatus.Completed, job.JobStatus);
                Assert.InRange((await cube.GetOutlineVectorizationDateAsync(token)).Value, before, DateTime.UtcNow.AddMinutes(5));

                // A member found by its name, and members found by meaning, each with a score.
                var named = JObject.Parse(await cube.SearchNearestNeighborsAsync(Search(@"New York"), @"MEM_NAME", cancellationToken: token));

                Assert.Equal(@"New York", (string)named["0"]["Market"]["New York"][0]["MEM_NAME"]);

                var meant = JObject.Parse(await cube.SearchNearestNeighborsAsync(Search(@"eastern states"), @"MEM_ID", 3, cancellationToken: token))["0"]["Market"]["eastern states"];

                Assert.Equal(3, meant.Count());
                Assert.All(meant, match =>
                {
                    Assert.Equal(@"Market", (string)match["DIM_NAME"]);
                    Assert.NotNull(match["MEM_ID"]);
                    Assert.NotNull(match["SCORE"]);
                });

                Assert.Empty(JObject.Parse(await cube.SearchNearestNeighborsAsync(new(), @"MEM_NAME", cancellationToken: token)));

                await cube.GetAiConversationsAsync(token);
                Assert.Empty(await cube.GetAiQueryConversationHistoryAsync($@"esssharp_c17_none_{Run}", token));

                // The server keeps a conversation about a script whether or not it could make one.
                var prompt = $@"Sum the markets {Run}";

                await TryAskModelAsync(() => cube.GenerateCalcScriptFromNaturalLanguageAsync(prompt, cancellationToken: token));

                var conversations = JObject.Parse(await cube.GetAiCalcConversationsAsync(token));
                var id            = conversations.Properties().Single(property => (string)property.Value == prompt).Name;

                JObject.Parse(await cube.GetAiCalcConversationAsync(id, token));

                await cube.DeleteAiCalcConversationAsync(id, token);

                Assert.Null(JObject.Parse(await cube.GetAiCalcConversationsAsync(token))[id]);
                await Assert.ThrowsAsync<Exception>(() => cube.DeleteAiCalcConversationAsync(@"esssharp_c17_none", token));

                await application.DissociateAiConnectionAsync(token);

                Assert.Null(await application.GetAiConnectionNameAsync(token));
                await Assert.ThrowsAsync<Exception>(() => application.DissociateAiConnectionAsync(token));
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"AiWriteTests - 02 - Essbase_PromptsAndSearches_MakeAChatProfile_ThatStaysUntilItIsDeleted"), Priority(02)]
        public async Task Essbase_PromptsAndSearches_MakeAChatProfile_ThatStaysUntilItIsDeleted()
        {
            var server   = await GetAiServerAsync();
            var token    = TestContext.Current.CancellationToken;
            var profiles = new[] { $@"esssharp_c17_pt_{Run}", $@"esssharp_c17_ss_{Run}" };
            var cube     = default(IEssCube);

            try
            {
                IEssApplication application;
                (application, cube) = await CreateAssociatedCopyOfSampleBasicAsync(server);

                (await cube.VectorizeOutlineAsync(token)).ThrowIfFailed();

                var said  = await TryAskModelAsync(() => application.SendAiPromptAsync(@"Reply with the single word ready.", profiles[0], cancellationToken: token));
                var found = await TryAskModelAsync(() => cube.SemanticSearchAsync(@"eastern states", profiles[1], @"MEM_NAME", cancellationToken: token));

                // Whether or not the model answered, each name has a profile now, and no other conversation starts under it.
                foreach ( var profile in profiles )
                {
                    var taken = await Assert.ThrowsAsync<Exception>(() => application.SendAiPromptAsync(@"Hello", profile, cancellationToken: token));

                    Assert.Contains(@"already exists", taken.Message);

                    await cube.ClearAiQueryConversationAsync(profile, token);
                }

                var script = await TryAskModelAsync(() => cube.GenerateCalcScriptFromNaturalLanguageAsync(@"Sum the markets", cancellationToken: token));

                Assert.SkipWhen(said is null || found is null || script is null, @"The chat model did not answer.");

                Assert.NotEmpty(said);
                Assert.NotEmpty(found);
                Assert.NotEmpty(script);
            }
            finally
            {
                // A profile that the test did not get as far as deleting.
                foreach ( var profile in profiles )
                    await IgnoreRefusalAsync(() => cube?.ClearAiQueryConversationAsync(profile, CancellationToken.None));

                await DeleteApplicationIfPresentAsync(server);
            }
        }

        [Fact(DisplayName = @"AiWriteTests - 03 - Essbase_CredentialsProfilesAndVectorIndexes_OfAnAiConnection_CanBeMadeAndDeleted"), Priority(03)]
        public async Task Essbase_CredentialsProfilesAndVectorIndexes_OfAnAiConnection_CanBeMadeAndDeleted()
        {
            Assert.SkipUnless(IntegrationTestFactory.AiQuery?.ConnectionWriteTests is true,
                @"The test makes credentials in the AI database and an AI connection on the server, and can leave a job behind. Set AiQuery:ConnectionWriteTests to true to run it.");

            var server   = await GetAiServerAsync();
            var token    = TestContext.Current.CancellationToken;
            var database = await GetConnectionOrSkipAsync(server, SharedDatabase);
            var profile  = $@"esssharp_c17_profile_{Run}";
            var narrator = $@"esssharp_c17_narrate_{Run}";
            var own      = default(IEssDatasourceConnection);

            using var http = IntegrationTestAiEnvironment.CreateEssbaseClient();

            var shared = JObject.Parse(await http.GetStringAsync($@"connections/{SharedConnection}", token));
            var key    = CreateKey();

            var vector = new EssAiVectorCredential
            {
                UserOcid    = @"ocid1.user.oc1..aaaaaaaaesssharpc17",
                TenancyOcid = @"ocid1.tenancy.oc1..aaaaaaaaesssharpc17",
                CompartmentOcid = (string)shared["oci_compartment_id"],
                PrivateKey  = key.PrivateKey,
                Fingerprint = key.Fingerprint,
                Url         = (string)shared["url"],
                EmbedModel  = (string)shared["embed_model"]
            };

            // What a run that was stopped might have left.
            await DeleteOwnConnectionAsync(http, token);
            await IgnoreRefusalAsync(() => database.DeleteAiVectorCredentialAsync(VectorCredential, token));
            await IgnoreRefusalAsync(() => database.DeleteAiVectorCredentialAsync(ConnectionChatCredential, token));

            try
            {
                await database.CreateAiVectorCredentialAsync(VectorCredential, vector, token);

                var again = await Assert.ThrowsAsync<Exception>(() => database.CreateAiVectorCredentialAsync(VectorCredential, vector, token));

                Assert.Contains(@"already exists", again.Message);

                await database.DeleteAiVectorCredentialAsync(VectorCredential, token);
                await Assert.ThrowsAsync<Exception>(() => database.DeleteAiVectorCredentialAsync(VectorCredential, token));

                // The server checks the key of a chat credential before anything else.
                var junk = new EssAiChatCredential { UserOcid = vector.UserOcid, TenancyOcid = vector.TenancyOcid, CompartmentOcid = vector.CompartmentOcid, PrivateKey = @"not-a-key", Fingerprint = @"00:11", ChatModel = (string)shared["chat_model"] };
                var refused = await Assert.ThrowsAsync<Exception>(() => database.CreateAiChatCredentialAsync(ChatCredential, junk, token));

                Assert.Contains(@"Chat credential creation failed", refused.Message);

                // It also asks the chat model, and keeps no credential when the model does not answer.
                junk.PrivateKey  = key.PrivateKey;
                junk.Fingerprint = key.Fingerprint;

                if ( await TryAskModelAsync(async () => { await database.CreateAiChatCredentialAsync(ChatCredential, junk, token); return ChatCredential; }) is not null )
                    await database.DeleteAiChatCredentialAsync(ChatCredential, token);

                await Assert.ThrowsAsync<Exception>(() => database.DeleteAiChatCredentialAsync(ChatCredential, token));

                // The connection of the test's own, which names credentials and a vector index of its own.
                await database.CreateAiVectorCredentialAsync(VectorCredential, vector, token);
                await database.CreateAiVectorCredentialAsync(ConnectionChatCredential, vector, token);
                await CreateOwnConnectionAsync(http, shared);

                own = await GetConnectionOrSkipAsync(server, OwnConnection);

                await own.CreateAiChatProfileAsync(profile, @"For a test", token);
                await Assert.ThrowsAsync<Exception>(() => own.CreateAiChatProfileAsync(profile, cancellationToken: token));
                await own.DeleteAiChatProfileAsync(profile, token);
                await Assert.ThrowsAsync<Exception>(() => own.DeleteAiChatProfileAsync(profile, token));

                // Without object storage for /shared the server's jobs fail; a job can also stay in progress, so the wait has an end.
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(token);
                wait.CancelAfter(TimeSpan.FromMinutes(5));

                var created = await own.CreateAiVectorIndexAsync(wait.Token);

                Assert.Equal(EssJobType.CreateVectorIndex, created.JobType);
                Assert.Contains(created.JobStatus, new[] { EssJobStatus.Completed, EssJobStatus.Failed });

                var dropped = await own.DeleteAiVectorIndexAsync(wait.Token);

                Assert.Equal(EssJobType.DropVectorIndex, dropped.JobType);
                Assert.Contains(dropped.JobStatus, new[] { EssJobStatus.Completed, EssJobStatus.Failed });

                // The index was dropped, or was never made.
                var narrated = await Assert.ThrowsAsync<Exception>(() => own.NarrateAiVectorIndexAsync(@"esssharp_c17_idx", narrator, @"esssharp_c17_docs", @"What is here?", cancellationToken: token));

                Assert.StartsWith(@"Unable to ask about the vector index", narrated.Message);
                Assert.Contains(@"esssharp_c17_idx", narrated.Message, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                await IgnoreRefusalAsync(() => own?.DeleteAiChatProfileAsync(profile, CancellationToken.None));
                await IgnoreRefusalAsync(() => own?.DeleteAiChatProfileAsync(narrator, CancellationToken.None));

                // Deleting the connection drops the two credentials that it names; the deletes after it are for a run that did not make it.
                await DeleteOwnConnectionAsync(http, CancellationToken.None);
                await IgnoreRefusalAsync(() => database.DeleteAiChatCredentialAsync(ChatCredential, CancellationToken.None));
                await IgnoreRefusalAsync(() => database.DeleteAiVectorCredentialAsync(VectorCredential, CancellationToken.None));
                await IgnoreRefusalAsync(() => database.DeleteAiVectorCredentialAsync(ConnectionChatCredential, CancellationToken.None));
            }
        }

        #region Helpers

        /// <summary>
        /// Returns the server, or skips the test when it has no AI connection for the tests to use.
        /// </summary>
        private async Task<IEssServer> GetAiServerAsync()
        {
            var server = GetEssServer();

            Assert.SkipUnless(await server.SupportsAsync(EssFeature.AI, TestContext.Current.CancellationToken), "The server does not report AI as enabled.");

            using var http     = IntegrationTestAiEnvironment.CreateEssbaseClient();
            using var response = await http.GetAsync($@"connections/{SharedConnection}", TestContext.Current.CancellationToken);

            Assert.SkipUnless(response.IsSuccessStatusCode, $@"The server has no AI connection named {SharedConnection}.");

            return server;
        }

        private static async Task<IEssDatasourceConnection> GetConnectionOrSkipAsync( IEssServer server, string name )
        {
            try
            {
                return await server.GetConnectionAsync(name, TestContext.Current.CancellationToken);
            }
            catch ( Exception e ) when ( e.Message.EndsWith(@"Connection cannot be found.", StringComparison.Ordinal) )
            {
                // The connection is there, but a library whose connection model requires ociAPIFormat cannot read it.
                Assert.Skip($@"The library cannot read the connection {name}.");
                return null;
            }
        }

        /// <summary>
        /// Returns what the member returns, or null when it failed because the chat model did not answer.
        /// </summary>
        private static async Task<string> TryAskModelAsync( Func<Task<string>> ask )
        {
            try
            {
                return await ask();
            }
            catch ( Exception e ) when ( e.Message.Contains(@"/actions/chat", StringComparison.Ordinal) )
            {
                TestContext.Current.TestOutputHelper.WriteLine(@"The chat model did not answer.");
                return null;
            }
        }

        private static async Task IgnoreRefusalAsync( Func<Task> delete )
        {
            try
            {
                if ( delete() is { } deleting )
                    await deleting;
            }
            catch ( Exception )
            {
                // There was nothing to delete.
            }
        }

        private static (string PrivateKey, string Fingerprint) CreateKey()
        {
            // A key made for the run, which belongs to no account.
            using var rsa = RSA.Create(2048);

            var fingerprint = Convert.ToHexString(MD5.HashData(rsa.ExportSubjectPublicKeyInfo())).ToLowerInvariant();

            return (Convert.ToBase64String(rsa.ExportPkcs8PrivateKey()), string.Join(':', fingerprint.Chunk(2).Select(pair => new string(pair))));
        }

        /// <summary>
        /// Makes an AI connection like the server's, with the names of a vector index of its own. The server's names are not the ones
        /// that the library's connection model reads, so the request is sent as it is.
        /// </summary>
        private static async Task CreateOwnConnectionAsync( HttpClient http, JObject shared )
        {
            var connection = new JObject
            {
                ["name"]                  = OwnConnection,
                ["type"]                  = "AI",
                ["subtype"]               = "AI",
                ["chat_credential"]       = ConnectionChatCredential,
                ["vector_credential"]     = VectorCredential,
                ["narrate_index_name"]    = @"esssharp_c17_idx",
                ["narrate_profile_name"]  = $@"esssharp_c17_index_{Run}",
                ["narrate_doc_directory"] = @"esssharp_c17_docs"
            };

            foreach ( var property in new[] { "ai_connection", "chat_model", "oci_compartment_id", "region", "url", "embed_model", "transfer_timeout", "oci_apiformat" } )
                connection[property] = shared[property];

            using var content  = new StringContent(connection.ToString(), Encoding.UTF8, "application/json");
            using var response = await http.PostAsync("connections", content, TestContext.Current.CancellationToken);

            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        /// <summary>
        /// Deletes the AI connection of the tests, if there is one, which drops the credentials that it names: so only one that
        /// names credentials of the tests.
        /// </summary>
        private static async Task DeleteOwnConnectionAsync( HttpClient http, CancellationToken cancellationToken )
        {
            using var found = await http.GetAsync($@"connections/{OwnConnection}", cancellationToken);

            if ( !found.IsSuccessStatusCode )
                return;

            var connection = JObject.Parse(await found.Content.ReadAsStringAsync(cancellationToken));

            foreach ( var credential in new[] { "chat_credential", "vector_credential" } )
            {
                var named = (string)connection[credential];

                // An answer without the name says nothing about what would be dropped, so the connection is then left.
                Assert.NotNull(named);
                Assert.StartsWith(OwnPrefix, named, StringComparison.OrdinalIgnoreCase);
            }

            using var deleted = await http.DeleteAsync($@"connections/{OwnConnection}", cancellationToken);
        }

        private static Dictionary<string, Dictionary<string, List<string>>> Search( string text ) =>
            new() { ["0"] = new() { ["Market"] = new() { text } } };

        /// <summary>
        /// Copies Sample.Basic into a new application, which is deleted first if a failed run left it, and associates the application
        /// with the server's AI connection. Sample is only read.
        /// </summary>
        private static async Task<(IEssApplication Application, IEssCube Cube)> CreateAssociatedCopyOfSampleBasicAsync( IEssServer server )
        {
            var token = TestContext.Current.CancellationToken;

            await DeleteApplicationIfPresentAsync(server);

            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: token);
            var sample      = await server.GetApplicationAsync(@"Sample", token).GetCubeAsync(@"Basic", token);

            await sample.CopyAsync(@"Basic", ApplicationName, token);
            await application.AssociateAiConnectionAsync(SharedConnection, token);

            return (application, await application.GetCubeAsync(@"Basic", token));
        }

        /// <summary>
        /// Deletes the application of the tests, after dissociating it, which deletes the vectors of its outlines.
        /// </summary>
        private static async Task DeleteApplicationIfPresentAsync( IEssServer server )
        {
            var existing = (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == ApplicationName);

            if ( existing is null )
                return;

            if ( await existing.GetAiConnectionNameAsync(CancellationToken.None) is not null )
                await existing.DissociateAiConnectionAsync(CancellationToken.None);

            await existing.DeleteAsync(CancellationToken.None);
        }

        #endregion
    }
}
