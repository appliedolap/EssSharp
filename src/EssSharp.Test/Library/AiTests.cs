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
    /// Client-side tests of the AI members of <see cref="IEssServer"/>, <see cref="IEssApplication"/>, <see cref="IEssCube"/> and
    /// <see cref="IEssDatasourceConnection"/> against a loopback stub that scripts the server's responses and keeps the requests it
    /// receives. The server's OpenAPI document does not describe most of the answers, so the stub's are made up, and these tests show
    /// what the library sends and how it hands the answer on, not what a server answers.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class AiTests
    {
        private const string _basePath = "/essbase/rest/v1";
        private const string _cube     = "/ai/applications/Sample/databases/Basic";
        private const string _database = "/ai/dbconnection/database";
        private const string _genai    = "/ai/aiconnection/genai";

        // The vectorize request answers the ID of its job as text, and the vector index requests answer the record of theirs.
        private const string _vectorizeStarted = @"{""message"":""Job 7 is initiated to vectorize outline"",""jobType"":""Vectorize Outline"",""job_ID"":""7""}";
        private const string _indexStarted     = @"{""job_ID"":7,""jobtype"":""Create vector index"",""statusCode"":100}";

        /// <summary>
        /// A member: the request it sends and the answer the stub gives it, and both of its forms, which return what they read.
        /// </summary>
        private sealed record Member( string Request, string Body, string Answer, object Result, Func<Objects, CancellationToken, Task<object>> Async, Func<Objects, object> Sync )
        {
            /// <summary>
            /// The record of the finished job, for a member that waits for one.
            /// </summary>
            public string Job { get; init; }
        }

        /// <summary>
        /// The objects whose members are called.
        /// </summary>
        private sealed record Objects( IEssServer Server, IEssApplication Application, IEssCube Cube, IEssDatasourceConnection Database, IEssDatasourceConnection GenAi, IEssDatasourceConnection OfApplication );

        private static readonly Dictionary<string, Member> _members = new Dictionary<string, Member>
        {
            ["GetAiVectorIndex"] = new("GET /ai/vectorindex", null, @"{""status_code"":300}", @"{""status_code"":300}",
                async (o, t) => await o.Server.GetAiVectorIndexAsync(t), o => o.Server.GetAiVectorIndex()),

            // The server answers the bare name, labelled as JSON.
            ["GetAiConnectionName"] = new("GET /ai/connection?application=Sample", null, "genai", "genai",
                async (o, t) => await o.Application.GetAiConnectionNameAsync(t), o => o.Application.GetAiConnectionName()),

            ["AssociateAiConnection"] = new("POST /ai/applications/Sample/connection/genai", null, string.Empty, null,
                async (o, t) => { await o.Application.AssociateAiConnectionAsync("genai", t); return null; }, o => { o.Application.AssociateAiConnection("genai"); return null; }),

            ["DissociateAiConnection"] = new("DELETE /ai/applications/Sample/connection", null, string.Empty, null,
                async (o, t) => { await o.Application.DissociateAiConnectionAsync(t); return null; }, o => { o.Application.DissociateAiConnection(); return null; }),

            ["SendAiPrompt"] = new("POST /ai/applications/Sample/chat/passThrough?isConvStart=false&profileName=P1", @"{""prompt"":""Hello there""}", "A plain answer.", "A plain answer.",
                async (o, t) => await o.Application.SendAiPromptAsync("Hello there", "P1", false, t), o => o.Application.SendAiPrompt("Hello there", "P1", false)),

            ["VectorizeOutline"] = new("POST /ai/applications/Sample/job/vectorize/databases/Basic", null, _vectorizeStarted, "7 Completed VectorizeOutline",
                async (o, t) => Describe(await o.Cube.VectorizeOutlineAsync(t)), o => Describe(o.Cube.VectorizeOutline())) { Job = Finished("Vectorize outline") },

            ["GetOutlineVectorizationDate"] = new($"POST {_cube}/vectorizationDate", null, "1797302165000", new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(1797302165000),
                async (o, t) => await o.Cube.GetOutlineVectorizationDateAsync(t), o => o.Cube.GetOutlineVectorizationDate()),

            ["SearchNearestNeighbors"] = new($"POST {_cube}/nnearestneighboursearch?aliasType=Long Names&responseParam=r&threshold=0.5&topMatches=3", @"{""data"":{""Market"":{""Market"":[""east""]}}}", @"{""answer"":1}", @"{""answer"":1}",
                async (o, t) => await o.Cube.SearchNearestNeighborsAsync(Data(), "r", 3, "Long Names", 0.5, t), o => o.Cube.SearchNearestNeighbors(Data(), "r", 3, "Long Names", 0.5)),

            ["SemanticSearch"] = new($"POST {_cube}/semanticsearch?aliasType=Default&isConvStart=true&nlq=coastal & inland&profileName=P1&responseParam=r", null, @"{""answer"":1}", @"{""answer"":1}",
                async (o, t) => await o.Cube.SemanticSearchAsync("coastal & inland", "P1", "r", true, "Default", t), o => o.Cube.SemanticSearch("coastal & inland", "P1", "r", true, "Default")),

            ["GenerateCalcScriptFromNaturalLanguage"] = new($"POST {_cube}/calculation/generate", @"{""user_prompt"":""Sum the markets"",""conversation_id"":""c1"",""conversation_count"":2}", @"{""script"":""AGG (Market);""}", @"{""script"":""AGG (Market);""}",
                async (o, t) => await o.Cube.GenerateCalcScriptFromNaturalLanguageAsync("Sum the markets", "c1", 2, t), o => o.Cube.GenerateCalcScriptFromNaturalLanguage("Sum the markets", "c1", 2)),

            ["GetAiCalcConversations"] = new($"GET {_cube}/calculation/conversation", null, "{ }", "{ }",
                async (o, t) => await o.Cube.GetAiCalcConversationsAsync(t), o => o.Cube.GetAiCalcConversations()),

            ["GetAiCalcConversation"] = new($"GET {_cube}/calculation/conversation/c 1", null, @"{""answer"":1}", @"{""answer"":1}",
                async (o, t) => await o.Cube.GetAiCalcConversationAsync("c 1", t), o => o.Cube.GetAiCalcConversation("c 1")),

            ["DeleteAiCalcConversation"] = new($"DELETE {_cube}/calculation/conversation/c1", null, string.Empty, null,
                async (o, t) => { await o.Cube.DeleteAiCalcConversationAsync("c1", t); return null; }, o => { o.Cube.DeleteAiCalcConversation("c1"); return null; }),

            ["GetAiConversations"] = new($"GET {_cube}/conversation", null, @"[""P1"",{""since"":""2026-01-02T03:04:05+06:00""}]", new[] { "P1", @"{""since"":""2026-01-02T03:04:05+06:00""}" },
                async (o, t) => await o.Cube.GetAiConversationsAsync(t), o => o.Cube.GetAiConversations()),

            ["GetAiQueryConversationHistory"] = new($"GET {_cube}/conversationHistory?profileName=P1", null, "[ ]", "[ ]",
                async (o, t) => await o.Cube.GetAiQueryConversationHistoryAsync("P1", t), o => o.Cube.GetAiQueryConversationHistory("P1")),

            ["CreateAiChatCredential"] = new($"POST {_database}/chat/credential/signingkey/chat", @"{""user_ocid"":""user"",""tenancy_ocid"":""tenancy"",""private_key"":""not-a-key"",""fingerprint"":""00:11"",""chat_model"":""model"",""compartment_ocid"":""compartment""}", string.Empty, null,
                async (o, t) => { await o.Database.CreateAiChatCredentialAsync("chat", ChatCredential(), t); return null; }, o => { o.Database.CreateAiChatCredential("chat", ChatCredential()); return null; }),

            ["DeleteAiChatCredential"] = new($"DELETE {_database}/chat/credential/chat", null, string.Empty, null,
                async (o, t) => { await o.Database.DeleteAiChatCredentialAsync("chat", t); return null; }, o => { o.Database.DeleteAiChatCredential("chat"); return null; }),

            ["CreateAiVectorCredential"] = new($"POST {_database}/vector/credential/vector", @"{""user_ocid"":""user"",""tenancy_ocid"":""tenancy"",""compartment_ocid"":""compartment"",""private_key"":""not-a-key"",""fingerprint"":""00:11"",""url"":""https://embed.invalid/"",""embed_model"":""model""}", string.Empty, null,
                async (o, t) => { await o.Database.CreateAiVectorCredentialAsync("vector", VectorCredential(), t); return null; }, o => { o.Database.CreateAiVectorCredential("vector", VectorCredential()); return null; }),

            ["DeleteAiVectorCredential"] = new($"DELETE {_database}/vector/credential/vector", null, string.Empty, null,
                async (o, t) => { await o.Database.DeleteAiVectorCredentialAsync("vector", t); return null; }, o => { o.Database.DeleteAiVectorCredential("vector"); return null; }),

            ["CreateAiChatProfile"] = new($"POST {_genai}/chat/profile/P1?description=For tests", null, string.Empty, null,
                async (o, t) => { await o.GenAi.CreateAiChatProfileAsync("P1", "For tests", t); return null; }, o => { o.GenAi.CreateAiChatProfile("P1", "For tests"); return null; }),

            ["DeleteAiChatProfile"] = new($"DELETE {_genai}/chat/profile/P1", null, string.Empty, null,
                async (o, t) => { await o.GenAi.DeleteAiChatProfileAsync("P1", t); return null; }, o => { o.GenAi.DeleteAiChatProfile("P1"); return null; }),

            ["CreateAiVectorIndex"] = new($"POST {_genai}/job/vectorindex", null, _indexStarted, "7 Completed CreateVectorIndex",
                async (o, t) => Describe(await o.GenAi.CreateAiVectorIndexAsync(t)), o => Describe(o.GenAi.CreateAiVectorIndex())) { Job = Finished("Create vector index") },

            ["DeleteAiVectorIndex"] = new($"DELETE {_genai}/job/vectorindex", null, _indexStarted, "7 Completed DropVectorIndex",
                async (o, t) => Describe(await o.GenAi.DeleteAiVectorIndexAsync(t)), o => Describe(o.GenAi.DeleteAiVectorIndex())) { Job = Finished("Drop vector index") },

            ["NarrateAiVectorIndex"] = new($"GET {_genai}/vectorindex/docs/narrate/P1?docDirName=/shared/docs&isConvStart=false&prompt=What is new?", null, "Nothing.", "Nothing.",
                async (o, t) => await o.GenAi.NarrateAiVectorIndexAsync("docs", "P1", "/shared/docs", "What is new?", false, t), o => o.GenAi.NarrateAiVectorIndex("docs", "P1", "/shared/docs", "What is new?", false))
        };

        public static TheoryData<string> Members => new TheoryData<string>(_members.Keys);

        #region Every Member

        [Theory(DisplayName = "AiTests - Member_SendsItsRequest_AndReadsTheAnswer"), MemberData(nameof(Members))]
        public async Task Member_SendsItsRequest_AndReadsTheAnswer( string name )
        {
            var member = _members[name];

            using var stub = Stub(requestLine => (HttpStatusCode.OK, requestLine.Contains("/jobs/7") ? member.Job : member.Answer));

            var objects = await GetObjectsAsync(stub);
            var before  = stub.Requests.Count;
            var result  = await member.Async(objects, TestContext.Current.CancellationToken);
            var request = stub.Requests[before];

            Assert.Equal(member.Request, Line(request));

            if ( member.Body is not null )
                Assert.True(JToken.DeepEquals(JToken.Parse(member.Body), JToken.Parse(Body(request))), Body(request));
            else
                Assert.Empty(Body(request));

            Assert.Equal(member.Result, result);

            // Only the members that wait for a job send a second request, for how the job is doing.
            Assert.All(stub.Requests.Skip(before + 1), poll => Assert.Equal("GET /jobs/7", Line(poll)));
        }

        [Theory(DisplayName = "AiTests - SynchronousMember_DoesNotDeadlockACallerThatBlocksItsContext"), MemberData(nameof(Members))]
        public async Task SynchronousMember_DoesNotDeadlockACallerThatBlocksItsContext( string name )
        {
            var member = _members[name];

            using var stub = Stub(requestLine => (HttpStatusCode.OK, requestLine.Contains("/jobs/7") ? member.Job : member.Answer));

            var objects = await GetObjectsAsync(stub);
            object result = null;

            await BlockedContext.RunAsync(() => result = member.Sync(objects));

            Assert.Equal(member.Result, result);
        }

        [Theory(DisplayName = "AiTests - Member_ThatTheServerRefuses_ThrowsWithTheServersMessage"), MemberData(nameof(Members))]
        public async Task Member_ThatTheServerRefuses_ThrowsWithTheServersMessage( string name )
        {
            using var stub = Stub(_ => (HttpStatusCode.BadRequest, @"{""errorMessage"":""Refused by the stub.""}"));

            var objects   = await GetObjectsAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => _members[name].Async(objects, TestContext.Current.CancellationToken));

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("Refused by the stub.", exception.Message);
            Assert.IsType<WebException>(exception.InnerException);
        }

        [Theory(DisplayName = "AiTests - Member_OnAServerWithoutTheEndpoint_ThrowsNotSupported"), MemberData(nameof(Members))]
        public async Task Member_OnAServerWithoutTheEndpoint_ThrowsNotSupported( string name )
        {
            using var stub = Stub(_ => (HttpStatusCode.NotFound, @"{""errorMessage"":""No such resource.""}"));

            var objects   = await GetObjectsAsync(stub);
            var exception = await Assert.ThrowsAsync<NotSupportedException>(() => _members[name].Async(objects, TestContext.Current.CancellationToken));

            Assert.StartsWith("AI is not supported by this Essbase server.", exception.Message);
        }

        [Theory(DisplayName = "AiTests - Member_WhenCancelled_ThrowsTheCancellationUnwrapped"), MemberData(nameof(Members))]
        public async Task Member_WhenCancelled_ThrowsTheCancellationUnwrapped( string name )
        {
            using var stub      = Stub(_ => null);
            using var cancelled = new CancellationTokenSource();

            var objects = await GetObjectsAsync(stub);

            cancelled.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _members[name].Async(objects, cancelled.Token));
        }

        #endregion

        #region Arguments

        [Fact(DisplayName = "AiTests - Members_WithAMissingArgument_Throw_AndAskTheServerNothing")]
        public async Task Members_WithAMissingArgument_Throw_AndAskTheServerNothing()
        {
            using var stub = Stub(_ => null);

            var o        = await GetObjectsAsync(stub);
            var before   = stub.Requests.Count;
            var token    = TestContext.Current.CancellationToken;
            var guarded  = new List<(string Argument, Func<Task> Call)>
            {
                ("connectionName",    () => o.Application.AssociateAiConnectionAsync(" ", token)),
                ("prompt",            () => o.Application.SendAiPromptAsync(null, "P1", cancellationToken: token)),
                ("profileName",       () => o.Application.SendAiPromptAsync("Hello", "", cancellationToken: token)),
                ("data",              () => o.Cube.SearchNearestNeighborsAsync(null, "r", cancellationToken: token)),
                ("responseParam",     () => o.Cube.SearchNearestNeighborsAsync(Data(), " ", cancellationToken: token)),
                ("topMatches",        () => o.Cube.SearchNearestNeighborsAsync(Data(), "r", 0, cancellationToken: token)),
                ("query",             () => o.Cube.SemanticSearchAsync(null, "P1", "r", cancellationToken: token)),
                ("profileName",       () => o.Cube.SemanticSearchAsync("q", " ", "r", cancellationToken: token)),
                ("responseParam",     () => o.Cube.SemanticSearchAsync("q", "P1", null, cancellationToken: token)),
                ("prompt",            () => o.Cube.GenerateCalcScriptFromNaturalLanguageAsync(" ", cancellationToken: token)),
                ("conversationId",    () => o.Cube.GetAiCalcConversationAsync(null, token)),
                ("conversationId",    () => o.Cube.DeleteAiCalcConversationAsync("", token)),
                ("profileName",       () => o.Cube.GetAiQueryConversationHistoryAsync(" ", token)),
                ("credentialName",    () => o.Database.CreateAiChatCredentialAsync(null, ChatCredential(), token)),
                ("credential",        () => o.Database.CreateAiChatCredentialAsync("chat", null, token)),
                ("credentialName",    () => o.Database.DeleteAiChatCredentialAsync(" ", token)),
                ("credentialName",    () => o.Database.CreateAiVectorCredentialAsync("", VectorCredential(), token)),
                ("credential",        () => o.Database.CreateAiVectorCredentialAsync("vector", null, token)),
                ("credentialName",    () => o.Database.DeleteAiVectorCredentialAsync(null, token)),
                ("profileName",       () => o.GenAi.CreateAiChatProfileAsync(" ", cancellationToken: token)),
                ("profileName",       () => o.GenAi.DeleteAiChatProfileAsync(null, token)),
                ("vectorIndexName",   () => o.GenAi.NarrateAiVectorIndexAsync(null, "P1", "dir", "q", cancellationToken: token)),
                ("profileName",       () => o.GenAi.NarrateAiVectorIndexAsync("docs", "", "dir", "q", cancellationToken: token)),
                ("documentDirectory", () => o.GenAi.NarrateAiVectorIndexAsync("docs", "P1", " ", "q", cancellationToken: token)),
                ("prompt",            () => o.GenAi.NarrateAiVectorIndexAsync("docs", "P1", "dir", null, cancellationToken: token))
            };

            // Each property of a credential is required.
            foreach ( var property in typeof(EssAiChatCredential).GetProperties() )
            {
                var credential = ChatCredential();
                property.SetValue(credential, " ");
                guarded.Add(("credential", () => o.Database.CreateAiChatCredentialAsync("chat", credential, token)));
            }

            foreach ( var property in typeof(EssAiVectorCredential).GetProperties() )
            {
                var credential = VectorCredential();
                property.SetValue(credential, null);
                guarded.Add(("credential", () => o.Database.CreateAiVectorCredentialAsync("vector", credential, token)));
            }

            foreach ( var (argument, call) in guarded )
            {
                var exception = await Assert.ThrowsAnyAsync<ArgumentException>(call);

                Assert.Equal(argument, exception.ParamName);
            }

            Assert.Equal(before, stub.Requests.Count);
        }

        [Fact(DisplayName = "AiTests - ConnectionMembers_OnAConnectionOfAnApplication_AreRefused_AndAskTheServerNothing")]
        public async Task ConnectionMembers_OnAConnectionOfAnApplication_AreRefused_AndAskTheServerNothing()
        {
            using var stub = Stub(_ => null);

            var o      = await GetObjectsAsync(stub);
            var before = stub.Requests.Count;
            var own    = o with { Database = o.OfApplication, GenAi = o.OfApplication };
            var names  = _members.Keys.Where(name => name.Contains("Credential") || name.Contains("ChatProfile") || name.Contains("VectorIndex") && name is not "GetAiVectorIndex").ToList();

            Assert.Equal(9, names.Count);

            foreach ( var name in names )
                await Assert.ThrowsAsync<NotSupportedException>(() => _members[name].Async(own, TestContext.Current.CancellationToken));

            Assert.Equal(before, stub.Requests.Count);
        }

        #endregion

        #region Answers

        [Theory(DisplayName = "AiTests - GetAiConnectionNameAsync_WhenTheServerNamesNone_ReturnsNull")]
        [InlineData("")]
        [InlineData("\n")]
        public async Task GetAiConnectionNameAsync_WhenTheServerNamesNone_ReturnsNull( string answer )
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, answer));

            var objects = await GetObjectsAsync(stub);

            Assert.Null(await objects.Application.GetAiConnectionNameAsync(TestContext.Current.CancellationToken));
        }

        [Fact(DisplayName = "AiTests - GetOutlineVectorizationDateAsync_WhenTheServerHoldsNone_ReturnsNull")]
        public async Task GetOutlineVectorizationDateAsync_WhenTheServerHoldsNone_ReturnsNull()
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, "-1"));

            var objects = await GetObjectsAsync(stub);

            Assert.Null(await objects.Cube.GetOutlineVectorizationDateAsync(TestContext.Current.CancellationToken));
        }

        [Theory(DisplayName = "AiTests - GetAiConversationsAsync_WithNoItems_IsEmpty")]
        [InlineData("[ ]")]
        [InlineData("{ }")]
        [InlineData("")]
        public async Task GetAiConversationsAsync_WithNoItems_IsEmpty( string answer )
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, answer));

            var objects = await GetObjectsAsync(stub);

            Assert.Empty(await objects.Cube.GetAiConversationsAsync(TestContext.Current.CancellationToken));
        }

        [Theory(DisplayName = "AiTests - Member_WithAnAnswerItCannotRead_Throws")]
        [InlineData("GetAiConversations",          @"{""conversations"":[]}")]
        [InlineData("GetAiConversations",          "Not a list.")]
        [InlineData("GetOutlineVectorizationDate", "soon")]
        [InlineData("VectorizeOutline",            @"{""message"":""Started.""}")]
        [InlineData("CreateAiVectorIndex",         "Started.")]
        [InlineData("DeleteAiVectorIndex",         "")]
        [InlineData("CreateAiVectorIndex",         @"{""job_ID"":""soon""}")]
        public async Task Member_WithAnAnswerItCannotRead_Throws( string name, string answer )
        {
            using var stub = Stub(_ => (HttpStatusCode.OK, answer));

            var objects   = await GetObjectsAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => _members[name].Async(objects, TestContext.Current.CancellationToken));

            // The answer is in the message, since it is all there is to go on.
            Assert.IsType<InvalidOperationException>(exception.InnerException);
            Assert.Contains(answer, exception.Message);
        }

        [Fact(DisplayName = "AiTests - VectorizeOutlineAsync_WaitsForTheJobOnAnotherSession_AndReturnsAFailedJob")]
        public async Task VectorizeOutlineAsync_WaitsForTheJobOnAnotherSession_AndReturnsAFailedJob()
        {
            var polls = 0;

            // The job runs through a poll before it fails, and every response opens a distinct session.
            using var stub = Stub(requestLine => requestLine.Contains("/jobs/7")
                    ? (HttpStatusCode.OK, $@"{{""job_ID"":7,""statusCode"":{(Interlocked.Increment(ref polls) < 2 ? 100 : 400)},""jobOutputInfo"":{{""errorMessage"":""No model.""}}}}")
                    : (HttpStatusCode.OK, _vectorizeStarted),
                index => new[] { $"JSESSIONID=S{index}X; Path=/; HttpOnly" });

            var objects = await GetObjectsAsync(stub);
            var before  = stub.Requests.Count;
            var job     = await objects.Cube.VectorizeOutlineAsync(TestContext.Current.CancellationToken);

            Assert.Equal(EssJobStatus.Failed, job.JobStatus);
            Assert.Contains("No model.", Assert.Throws<Exception>(() => job.ThrowIfFailed()).Message);
            Assert.Equal(2, polls);

            // The session that started the job is the one its response opened.
            var jobSession = $"JSESSIONID=S{before}X";

            Assert.All(stub.Requests.Skip(before + 1), poll => Assert.DoesNotContain(jobSession, poll));
        }

        #endregion

        #region Helpers

        private static Dictionary<string, Dictionary<string, List<string>>> Data() =>
            new Dictionary<string, Dictionary<string, List<string>>> { ["Market"] = new Dictionary<string, List<string>> { ["Market"] = new List<string> { "east" } } };

        private static EssAiChatCredential ChatCredential() =>
            new EssAiChatCredential { UserOcid = "user", TenancyOcid = "tenancy", CompartmentOcid = "compartment", PrivateKey = "not-a-key", Fingerprint = "00:11", ChatModel = "model" };

        private static EssAiVectorCredential VectorCredential() =>
            new EssAiVectorCredential { UserOcid = "user", TenancyOcid = "tenancy", CompartmentOcid = "compartment", PrivateKey = "not-a-key", Fingerprint = "00:11", Url = "https://embed.invalid/", EmbedModel = "model" };

        private static string Finished( string jobType ) => $@"{{""job_ID"":7,""jobType"":""{jobType}"",""statusCode"":200}}";

        private static string Describe( IEssJob job ) => $"{job.JobID} {job.JobStatus} {job.JobType}";

        /// <summary>
        /// Returns the method, the path below the API and the query of a request, with the query's parameters in order and decoded.
        /// </summary>
        private static string Line( string request )
        {
            var parts  = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal)).Split(' ');
            var target = parts[1].Substring(_basePath.Length).Split('?');
            var query  = target.Length > 1 ? "?" + string.Join("&", target[1].Split('&').Select(Uri.UnescapeDataString).OrderBy(pair => pair.Split('=')[0], StringComparer.Ordinal)) : string.Empty;

            return $"{parts[0]} {Uri.UnescapeDataString(target[0])}{query}";
        }

        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns a stub that answers the requests for the objects itself. The given function answers the requests of the members,
        /// and those for how a member's job is doing.
        /// </summary>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> answer, Func<int, string[]> cookies = null )
        {
            var stub = cookies is null ? new LoopbackEssbaseStub() : new LoopbackEssbaseStub(cookies);

            stub.ResponseProvider = requestLine =>
            {
                var path = requestLine.Split(' ')[1];

                if ( path.Contains("/ai/") || path.EndsWith("/jobs/7") )
                    return answer(requestLine);

                if ( path.EndsWith("/connections/database") )
                    return (HttpStatusCode.OK, @"{""name"":""database"",""type"":""DB"",""subtype"":""ORACLE"",""ociAPIFormat"":""GENERIC""}");

                if ( path.EndsWith("/connections/genai") || path.EndsWith("/connections/own") )
                    return (HttpStatusCode.OK, $@"{{""name"":""{path.Split('/').Last()}"",""type"":""AI"",""subtype"":""AI"",""ociAPIFormat"":""GENERIC""}}");

                return path.EndsWith("/databases/Basic") ? (HttpStatusCode.OK, @"{""name"":""Basic""}") : (HttpStatusCode.OK, @"{""name"":""Sample""}");
            };

            return stub;
        }

        private static async Task<Objects> GetObjectsAsync( LoopbackEssbaseStub stub )
        {
            var token       = TestContext.Current.CancellationToken;
            var server      = new EssServer(stub.BasePath, "admin", "password");
            var application = await server.GetApplicationAsync("Sample", token);

            return new Objects(
                server,
                application,
                await application.GetCubeAsync("Basic", token),
                await server.GetConnectionAsync("database", token),
                await server.GetConnectionAsync("genai", token),
                await application.GetConnectionAsync("own", token));
        }

        #endregion
    }
}
