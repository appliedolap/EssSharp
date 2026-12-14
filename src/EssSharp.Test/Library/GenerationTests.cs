using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Client-side tests of getting a generation or a level of a dimension by number, and of editing its name
    /// (<see cref="IEssDimension.GetGeneration(int)"/>, <see cref="IEssDimension.GetLevel(int)"/> and
    /// <see cref="IEssGeneration.Edit(string)"/>) against a loopback stub that scripts the server's responses and keeps the requests
    /// it receives. The stub holds the generations and levels of the dimension Year of Sample.Basic, and changes them as the server does:
    /// it drops the whitespace around a name, gives a generation or level its default name back for an empty name, and refuses a name
    /// that another generation or level has.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class GenerationTests
    {
        private const string _basePath = "/essbase/rest/v1";

        #region Get

        [Theory(DisplayName = "GenerationTests - GetAsync_GetsTheGenerationOrLevelOfTheNumber")]
        [InlineData(false, 1, "History", "History")]
        [InlineData(false, 3, "Months",  "Months")]
        [InlineData(true,  0, "Lev0",    null)]
        [InlineData(true,  2, "Lev2",    null)]
        public async Task GetAsync_GetsTheGenerationOrLevelOfTheNumber( bool isLevel, int number, string name, string actualName )
        {
            using var stub = Stub();

            var dimension = await GetDimensionAsync(stub);
            var found     = await GetAsync(dimension, isLevel, number);

            Assert.StartsWith($"GET {_basePath}/applications/Sample/databases/Basic/dimensions/Year/{(isLevel ? "levels" : "generations")}/{number} ", stub.Requests.Last());

            Assert.Equal(name,       found.Name);
            Assert.Equal(actualName, found.ActualName);
            Assert.Equal(number,     found.Number);
            Assert.Equal(isLevel,    found.IsLevel);
            Assert.Same(dimension,   found.Dimension);
        }

        [Theory(DisplayName = "GenerationTests - GetAsync_OfANumberTheDimensionDoesNotHave_ThrowsWithTheServersMessage")]
        [InlineData(false, 0)]
        [InlineData(false, 99)]
        [InlineData(true,  -1)]
        [InlineData(true,  99)]
        public async Task GetAsync_OfANumberTheDimensionDoesNotHave_ThrowsWithTheServersMessage( bool isLevel, int number )
        {
            // The server refuses a number it has none of with HTTP 400, not 404.
            using var stub = Stub();

            var dimension = await GetDimensionAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => GetAsync(dimension, isLevel, number));

            Assert.StartsWith($@"Unable to get {(isLevel ? "level" : "generation")} {number} of dimension ""Year"".", exception.Message);
            Assert.Contains($"'{number}'", exception.Message);
        }

        [Fact(DisplayName = "GenerationTests - TheListedGenerationsAndLevels_KnowTheirDimensionAndKind_AndAreEditable")]
        public async Task TheListedGenerationsAndLevels_KnowTheirDimensionAndKind_AndAreEditable()
        {
            using var stub = Stub();

            var dimension   = await GetDimensionAsync(stub);
            var generations = await dimension.GetGenerationsAsync(TestContext.Current.CancellationToken);
            var levels      = await dimension.GetLevelsAsync(TestContext.Current.CancellationToken);

            Assert.All(generations, generation => { Assert.False(generation.IsLevel); Assert.Same(dimension, generation.Dimension); });
            Assert.All(levels,      level      => { Assert.True(level.IsLevel);       Assert.Same(dimension, level.Dimension); });

            // An object from a list is edited through the endpoint of its kind.
            await generations[1].EditAsync("Qtr", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic/dimensions/Year/generations/2 ", LastOperation(stub));

            await levels[1].EditAsync("Quarters", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic/dimensions/Year/levels/1 ", LastOperation(stub));
        }

        #endregion

        #region Edit

        [Theory(DisplayName = "GenerationTests - EditAsync_PutsTheNameAsGiven_AndTakesTheNameTheServerStored")]
        [InlineData(false, 2)]
        [InlineData(true,  1)]
        public async Task EditAsync_PutsTheNameAsGiven_AndTakesTheNameTheServerStored( bool isLevel, int number )
        {
            using var stub = Stub();

            var dimension = await GetDimensionAsync(stub);
            var target    = await GetAsync(dimension, isLevel, number);
            var edited    = await target.EditAsync(" padded ", TestContext.Current.CancellationToken);

            var request = LastOperation(stub);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic/dimensions/Year/{(isLevel ? "levels" : "generations")}/{number} ", request);

            // The name is sent as it was given, for the server to decide on, and the object takes the name the server stored.
            Assert.Equal(" padded ", (string)JObject.Parse(Body(request))["name"]);

            // The number is in the path, so it is not in the body, and the actual name is the server's to give.
            Assert.Null(JObject.Parse(Body(request))["number"]);
            Assert.Null(JObject.Parse(Body(request))["actualName"]);

            Assert.Same(target, edited);
            Assert.Equal("padded", target.Name);
            Assert.Equal(isLevel ? null : "padded", target.ActualName);
            Assert.Equal(number,   target.Number);
            Assert.Equal(isLevel,  target.IsLevel);

            // What the server holds is what the object reports.
            Assert.Equal("padded", (await GetAsync(dimension, isLevel, number)).Name);
        }

        [Theory(DisplayName = "GenerationTests - EditAsync_WithAnEmptyName_GivesBackTheDefaultName")]
        [InlineData(false, 2, "Gen2")]
        [InlineData(true,  1, "Lev1")]
        public async Task EditAsync_WithAnEmptyName_GivesBackTheDefaultName( bool isLevel, int number, string defaultName )
        {
            using var stub = Stub();

            var target = await GetAsync(await GetDimensionAsync(stub), isLevel, number);

            // A level has its default name to begin with, which the server refuses to give back, so it is named first.
            await target.EditAsync("Named", TestContext.Current.CancellationToken);
            await target.EditAsync(string.Empty, TestContext.Current.CancellationToken);

            Assert.Equal(string.Empty, (string)JObject.Parse(Body(LastOperation(stub)))["name"]);

            Assert.Equal(defaultName, target.Name);
            Assert.Equal(isLevel ? null : string.Empty, target.ActualName);
        }

        [Theory(DisplayName = "GenerationTests - EditAsync_WithAnEmptyName_ForOneThatHasItsDefaultName_IsRefusedByTheServer")]
        [InlineData(false, 2, "Gen2")]
        [InlineData(true,  1, "Lev1")]
        public async Task EditAsync_WithAnEmptyName_ForOneThatHasItsDefaultName_IsRefusedByTheServer( bool isLevel, int number, string defaultName )
        {
            using var stub = Stub();

            var target = await GetAsync(await GetDimensionAsync(stub), isLevel, number);

            // A generation is named in Sample.Basic, so it is given its default name back first. A level has it.
            if ( !isLevel )
                await target.EditAsync(string.Empty, TestContext.Current.CancellationToken);

            Assert.Equal(defaultName, target.Name);

            // Giving it back again is refused, with the server's reason, and the name is as it was.
            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync(string.Empty, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to edit {(isLevel ? "level" : "generation")} {number} of dimension ""Year"".", exception.Message);
            Assert.Contains("Cannot find generation or level name", exception.Message);
            Assert.Equal(defaultName, target.Name);
        }

        [Theory(DisplayName = "GenerationTests - EditAsync_WithNothingButWhitespace_IsLeftToTheServerToRefuse")]
        [InlineData("   ")]
        [InlineData("\t")]
        public async Task EditAsync_WithNothingButWhitespace_IsLeftToTheServerToRefuse( string name )
        {
            // Only an empty name gives the default name back. Whitespace is not made an empty name, or dropped, before it is sent.
            using var stub = Stub();

            var target    = await GetAsync(await GetDimensionAsync(stub), false, 2);
            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync(name, TestContext.Current.CancellationToken));

            Assert.Equal(name, (string)JObject.Parse(Body(LastOperation(stub)))["name"]);

            Assert.Contains("Invalid generation or level name", exception.Message);
            Assert.Equal("Quarter", target.Name);
        }

        [Theory(DisplayName = "GenerationTests - EditAsync_WithNoName_Throws_AndAsksTheServerNothing")]
        [InlineData(false, 2)]
        [InlineData(true,  1)]
        public async Task EditAsync_WithNoName_Throws_AndAsksTheServerNothing( bool isLevel, int number )
        {
            using var stub = Stub();

            var target   = await GetAsync(await GetDimensionAsync(stub), isLevel, number);
            var requests = stub.Requests.Count;
            var name     = target.Name;

            await Assert.ThrowsAsync<ArgumentNullException>(() => target.EditAsync(null, TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
            Assert.Equal(name,     target.Name);
        }

        [Theory(DisplayName = "GenerationTests - EditAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheName")]
        [InlineData(false, 2, "MONTHS", "Quarter")]
        [InlineData(true,  1, "lev2",   "Lev1")]
        public async Task EditAsync_Refused_ThrowsWithTheServersMessage_AndKeepsTheName( bool isLevel, int number, string taken, string name )
        {
            // The server refuses a name another generation or level has, without regard to case.
            using var stub = Stub();

            var target    = await GetAsync(await GetDimensionAsync(stub), isLevel, number);
            var exception = await Assert.ThrowsAsync<Exception>(() => target.EditAsync(taken, TestContext.Current.CancellationToken));

            Assert.StartsWith($@"Unable to edit {(isLevel ? "level" : "generation")} {number} of dimension ""Year"".", exception.Message);
            Assert.Contains("already exists", exception.Message);

            Assert.Equal(name, target.Name);
        }

        [Theory(DisplayName = "GenerationTests - EditAsync_WhenTheAnswerLeavesOutWhatItShouldNot_KeepsTheNameAndNumber")]
        [InlineData("{}")]
        [InlineData(@"{""name"":"""",""number"":2}")]
        public async Task EditAsync_WhenTheAnswerLeavesOutWhatItShouldNot_KeepsTheNameAndNumber( string answer )
        {
            // The server's answer has no name, or an empty one, and no number, or the wrong one.
            var edited = false;

            using var stub = Stub(refuse: requestLine => edited && requestLine.StartsWith("PUT ") ? (HttpStatusCode.OK, answer) : null);

            var target = await GetAsync(await GetDimensionAsync(stub), false, 2);

            edited = true;

            await target.EditAsync("Qtr", TestContext.Current.CancellationToken);

            Assert.Equal("Quarter", target.Name);
            Assert.Equal(2,         target.Number);

            // Its number is still the one it is edited by.
            await target.EditAsync("Qtr", TestContext.Current.CancellationToken);

            Assert.StartsWith($"PUT {_basePath}/applications/Sample/databases/Basic/dimensions/Year/generations/2 ", LastOperation(stub));
        }

        [Fact(DisplayName = "GenerationTests - EditAsync_DoesNotChangeOtherObjectsForTheSameGeneration")]
        public async Task EditAsync_DoesNotChangeOtherObjectsForTheSameGeneration()
        {
            using var stub = Stub();

            var dimension = await GetDimensionAsync(stub);
            var listed    = (await dimension.GetGenerationsAsync(TestContext.Current.CancellationToken))[1];
            var got       = await dimension.GetGenerationAsync(2, TestContext.Current.CancellationToken);

            await got.EditAsync("Qtr", TestContext.Current.CancellationToken);

            // The object read before is as it was read, until it is read again, as the documentation says.
            Assert.Equal("Qtr",     got.Name);
            Assert.Equal("Quarter", listed.Name);
        }

        #endregion

        #region Cancellation And Synchronous Forms

        [Fact(DisplayName = "GenerationTests - EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing")]
        public async Task EveryMember_WhenCancelled_ThrowsTheCancellationUnwrapped_AndChangesNothing()
        {
            using var stub      = Stub();
            using var cancelled = new CancellationTokenSource();

            var dimension  = await GetDimensionAsync(stub);
            var generation = await dimension.GetGenerationAsync(2, TestContext.Current.CancellationToken);
            var level      = await dimension.GetLevelAsync(1, TestContext.Current.CancellationToken);

            cancelled.Cancel();

            // A caller that cancels is told so, as it is by every other member, and not given an exception that says the call failed.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => dimension.GetGenerationAsync(2, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => dimension.GetLevelAsync(1, cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => generation.EditAsync("Qtr", cancelled.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => level.EditAsync("Quarters", cancelled.Token));

            Assert.Equal("Quarter", generation.Name);
            Assert.Equal("Lev1",    level.Name);
        }

        [Fact(DisplayName = "GenerationTests - TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes")]
        public async Task TheSynchronousMembers_AreTheSynchronousFormsOfTheAsynchronousOnes()
        {
            using var stub = Stub();

            var dimension = await GetDimensionAsync(stub);

            var generation = dimension.GetGeneration(2);

            Assert.StartsWith($"GET {_basePath}/applications/Sample/databases/Basic/dimensions/Year/generations/2 ", stub.Requests.Last());
            Assert.False(generation.IsLevel);

            Assert.Same(generation, generation.Edit("Qtr"));
            Assert.Equal("Qtr", (string)JObject.Parse(Body(LastOperation(stub)))["name"]);

            var level = dimension.GetLevel(1);

            Assert.StartsWith($"GET {_basePath}/applications/Sample/databases/Basic/dimensions/Year/levels/1 ", stub.Requests.Last());
            Assert.True(level.IsLevel);

            Assert.Same(level, level.Edit("Quarters"));
            Assert.Equal("Quarters", (string)JObject.Parse(Body(LastOperation(stub)))["name"]);
        }

        [Fact(DisplayName = "GenerationTests - TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns")]
        public async Task TheSynchronousMembers_FinishForACallerWhoseSynchronizationContextNeverRuns()
        {
            using var stub = Stub();

            var dimension = await GetDimensionAsync(stub);

            // A caller on a window's thread would never be given the thread back for the first thing awaited without ConfigureAwait(false).
            await BlockedContext.RunAsync(() =>
            {
                dimension.GetGeneration(2).Edit("Qtr");
                dimension.GetLevel(1).Edit("Quarters");
            });
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Gets the generation or level of the given number from the dimension.
        /// </summary>
        /// <param name="dimension">The dimension.</param>
        /// <param name="isLevel">Whether to get a level.</param>
        /// <param name="number">The number.</param>
        private static Task<IEssGeneration> GetAsync( IEssDimension dimension, bool isLevel, int number ) => isLevel
            ? dimension.GetLevelAsync(number, TestContext.Current.CancellationToken)
            : dimension.GetGenerationAsync(number, TestContext.Current.CancellationToken);

        /// <summary>
        /// Gets the dimension Year of the cube Basic of the application Sample from the stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssDimension> GetDimensionAsync( LoopbackEssbaseStub stub )
        {
            var cube = await new EssServer(stub.BasePath, "admin", "password").GetApplicationAsync("Sample", TestContext.Current.CancellationToken).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

            return (await cube.GetDimensionsAsync(TestContext.Current.CancellationToken)).Single(dimension => dimension.Name == "Year");
        }

        /// <summary>
        /// Returns the body of a request, as it arrived.
        /// </summary>
        /// <param name="request">The request's raw text.</param>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Returns the last request that was not a get, which is the edit a test asked for.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static string LastOperation( LoopbackEssbaseStub stub ) => stub.Requests.Last(request => !request.StartsWith("GET "));

        /// <summary>
        /// Returns a stub of a server that has the application Sample, its cube Basic, and the dimension Year, whose generations and levels
        /// it answers for, and edits as the server does: it drops the whitespace around a name and changes a tab to a space, gives the default
        /// name back for an empty name (which it refuses for one that has its default name already), refuses a name of nothing but
        /// whitespace, and refuses a name that another generation or level has without regard to case. That is part of what the server
        /// refuses: it also refuses a name a member has, a control character and a name of more than 1,024 characters, which the stub
        /// does not, and the live tests cover.
        /// </summary>
        /// <param name="refuse">The status code and body to answer a request with, given its request line, or null to answer as usual.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null )
        {
            var generations = new Dictionary<int, (string Name, string ActualName)> { [1] = ("History", "History"), [2] = ("Quarter", "Quarter"), [3] = ("Months", "Months") };
            var levels      = new Dictionary<int, string> { [0] = "Lev0", [1] = "Lev1", [2] = "Lev2" };

            string Generation( int number ) => $@"{{""name"":""{generations[number].Name}"",""actualName"":""{generations[number].ActualName}"",""number"":{number}}}";
            string Level( int number )      => $@"{{""name"":""{levels[number]}"",""number"":{number}}}";

            LoopbackEssbaseStub stub = null;

            stub = new LoopbackEssbaseStub()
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

                    if ( method == "GET" && path.EndsWith("/applications/Sample/databases/Basic/dimensions") )
                        return (HttpStatusCode.OK, @"{""items"":[{""name"":""Year"",""type"":""DENSE"",""members"":19,""storedMembers"":12}]}");

                    if ( method == "GET" && path.EndsWith("/dimensions/Year/generations") )
                        return (HttpStatusCode.OK, $@"{{""items"":[{string.Join(",", generations.Keys.OrderBy(key => key).Select(Generation))}]}}");

                    if ( method == "GET" && path.EndsWith("/dimensions/Year/levels") )
                        return (HttpStatusCode.OK, $@"{{""items"":[{string.Join(",", levels.Keys.OrderBy(key => key).Select(Level))}]}}");

                    if ( Regex.Match(path, @"/dimensions/Year/(?<kind>generations|levels)/(?<number>-?\d+)$") is not { Success: true } match )
                        return (HttpStatusCode.NotFound, @"{""message"":""Not Found""}");

                    var isLevel = match.Groups["kind"].Value == "levels";
                    var number  = int.Parse(match.Groups["number"].Value);
                    var noun    = isLevel ? "Level" : "Generation";

                    if ( !(isLevel ? levels.ContainsKey(number) : generations.ContainsKey(number)) )
                        return (HttpStatusCode.BadRequest, $@"{{""errorMessage"":""{noun} '{number}' does not exists for dimension 'Year' in 'Sample'-'Basic'""}}");

                    if ( method == "GET" )
                        return (HttpStatusCode.OK, isLevel ? Level(number) : Generation(number));

                    // The request being answered is the last the stub has kept, and the tests send one at a time.
                    string request;

                    lock ( stub.Requests )
                        request = stub.Requests.Last();

                    if ( JObject.Parse(Body(request))["name"] is not { Type: JTokenType.String } token )
                        return (HttpStatusCode.BadRequest, @"{""errorMessage"":""""}");

                    var name = (string)token;

                    if ( name.Length == 0 )
                    {
                        // The server cannot give the default name back to one that has it already.
                        if ( isLevel ? levels[number] == $"Lev{number}" : generations[number].ActualName.Length == 0 )
                            return (HttpStatusCode.BadRequest, $@"{{""errorMessage"":""Error deleting {noun.ToLowerInvariant()} number {number} for dimension Year. Reason is Cannot find generation or level name\n""}}");

                        if ( isLevel )
                            levels[number] = $"Lev{number}";
                        else
                            generations[number] = ($"Gen{number}", string.Empty);
                    }
                    else
                    {
                        var stored = name.Replace('\t', ' ').Trim(' ', '\r', '\n');

                        if ( stored.Length == 0 )
                            return (HttpStatusCode.BadRequest, $@"{{""errorMessage"":""Error setting {noun.ToLowerInvariant()} name and number {number} for dimension Year. Reason is Invalid generation or level name ()\n""}}");

                        var others = generations.Where(generation => isLevel || generation.Key != number).Select(generation => generation.Value.Name)
                            .Concat(levels.Where(level => !isLevel || level.Key != number).Select(level => level.Value));

                        if ( others.Any(other => string.Equals(other, stored, StringComparison.OrdinalIgnoreCase)) )
                            return (HttpStatusCode.BadRequest, $@"{{""errorMessage"":""Error setting {noun.ToLowerInvariant()} name {stored} and number {number} for dimension Year. Reason is Generation or level name ({stored}) already exists\n""}}");

                        if ( isLevel )
                            levels[number] = stored;
                        else
                            generations[number] = (stored, stored);
                    }

                    return (HttpStatusCode.OK, isLevel ? Level(number) : Generation(number));
                }
            };

            return stub;
        }

        #endregion
    }
}
