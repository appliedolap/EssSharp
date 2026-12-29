using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Tests that lists of children and dimensions come back whole, and that reading them can be cancelled, against a
    /// loopback stub. Like Essbase, the stub returns 50 members when a member request names no limit, and every member when
    /// the limit is 0.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class MemberListTests
    {
        /// <summary>
        /// The number of members in each of the stub's lists, more than the 50 that Essbase returns unasked.
        /// </summary>
        private const int Wide = 60;

        [Fact(DisplayName = "MemberListTests - GetDimensionMembersAsync_WithMoreThanFiftyDimensions_ReturnsThemAll")]
        public async Task GetDimensionMembersAsync_WithMoreThanFiftyDimensions_ReturnsThemAll()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);

            var dimensions = await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(Names("Dimension"), dimensions.Select(member => member.Name));
        }

        [Fact(DisplayName = "MemberListTests - GetChildrenAsync_OfAMemberWithMoreThanFiftyChildren_ReturnsThemAll")]
        public async Task GetChildrenAsync_OfAMemberWithMoreThanFiftyChildren_ReturnsThemAll()
        {
            using var stub = Stub();
            var cube   = await CubeAsync(stub);
            var member = (await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            var children = await member.GetChildrenAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(Names("Child"), children.Select(child => child.Name));
        }

        [Fact(DisplayName = "MemberListTests - GetDescendantsAsync_WithABranchPastTheFiftiethChild_ReturnsThatBranchToo")]
        public async Task GetDescendantsAsync_WithABranchPastTheFiftiethChild_ReturnsThatBranchToo()
        {
            using var stub = Stub();
            var cube   = await CubeAsync(stub);
            var member = (await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            // Only the last child has children of its own, so a shortened list of children loses them all.
            var descendants = await member.GetDescendantsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(Names("Child").Concat(Names("Grandchild")), descendants.Select(descendant => descendant.Name));
        }

        [Fact(DisplayName = "MemberListTests - GetChildrenAsync_OfADimensionWithMoreThanFiftyChildren_ReturnsThemAll")]
        public async Task GetChildrenAsync_OfADimensionWithMoreThanFiftyChildren_ReturnsThemAll()
        {
            using var stub = Stub();
            var cube      = await CubeAsync(stub);
            var dimension = (await cube.GetDimensionsAsync(TestContext.Current.CancellationToken)).Single();

            var children = await dimension.GetChildrenAsync(TestContext.Current.CancellationToken);

            Assert.Equal(Names("Child"), children.Select(child => child.Name));
        }

        [Fact(DisplayName = "MemberListTests - GetMembersAsync_WithoutALimit_StillReturnsFifty")]
        public async Task GetMembersAsync_WithoutALimit_StillReturnsFifty()
        {
            using var stub = Stub();
            var cube = await CubeAsync(stub);

            // The caller can see and change this limit, so its default stays as it was.
            var members = await cube.GetMembersAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(50, members.Count);
        }

        [Theory(DisplayName = "MemberListTests - ReadingAList_WhenCancelledDuringARequest_ThrowsAndAsksNoMore")]
        [InlineData("dimension members")]
        [InlineData("children")]
        [InlineData("children of a dimension")]
        [InlineData("descendants")]
        [InlineData("bottom-level descendants")]
        [InlineData("siblings")]
        [InlineData("members by generation")]
        [InlineData("members by level")]
        [InlineData("same generation members")]
        public async Task ReadingAList_WhenCancelledDuringARequest_ThrowsAndAsksNoMore( string list )
        {
            using var stub = Stub();
            var cube      = await CubeAsync(stub);
            var member    = (await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var child     = (await member.GetChildrenAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var dimension = (await cube.GetDimensionsAsync(TestContext.Current.CancellationToken)).Single();

            using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var requestsAtCancel = CancelOnTheNextList(stub, source, _ => true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => list switch
            {
                "dimension members"        => cube.GetDimensionMembersAsync(cancellationToken: source.Token),
                "children"                 => member.GetChildrenAsync(cancellationToken: source.Token),
                "children of a dimension"  => dimension.GetChildrenAsync(source.Token),
                "descendants"              => member.GetDescendantsAsync(cancellationToken: source.Token),
                "bottom-level descendants" => member.GetBottomLevelDescendantsAsync(cancellationToken: source.Token),
                "siblings"                 => child.GetSiblingsAsync(cancellationToken: source.Token),
                "members by generation"    => cube.GetMembersByGenerationAsync("Dimension01", 2, cancellationToken: source.Token),
                "members by level"         => cube.GetMembersByLevelAsync("Dimension01", 0, cancellationToken: source.Token),
                "same generation members"  => child.GetSameGenerationMembersAsync(cancellationToken: source.Token),
                _                          => throw new ArgumentOutOfRangeException(nameof(list))
            });

            Assert.Equal(requestsAtCancel(), stub.Requests.Count);
        }

        [Fact(DisplayName = "MemberListTests - GetDescendantsAsync_WhenCancelledBelowTheTop_Throws")]
        public async Task GetDescendantsAsync_WhenCancelledBelowTheTop_Throws()
        {
            using var stub = Stub();
            var cube   = await CubeAsync(stub);
            var member = (await cube.GetDimensionMembersAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            using var source = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var requestsAtCancel = CancelOnTheNextList(stub, source, requestLine => requestLine.Contains("parent=Child60"));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => member.GetDescendantsAsync(cancellationToken: source.Token));

            Assert.Equal(requestsAtCancel(), stub.Requests.Count);
        }

        /// <summary>
        /// Makes the stub cancel the given source while it holds the next matching request for a whole list, and returns a
        /// way to ask how many requests it had received by then.
        /// </summary>
        /// <param name="stub">The stub.</param>
        /// <param name="source">The source to cancel.</param>
        /// <param name="matches">Returns whether to cancel on the given request line.</param>
        private static Func<int> CancelOnTheNextList( LoopbackEssbaseStub stub, CancellationTokenSource source, Func<string, bool> matches )
        {
            var answer = stub.ResponseProvider;
            var count  = -1;

            stub.ResponseProvider = requestLine =>
            {
                if ( requestLine.Contains("limit=0") && matches(requestLine) && !source.IsCancellationRequested )
                {
                    count = stub.Requests.Count;
                    source.Cancel();

                    // Hold the answer, so the client sees the cancellation first.
                    Thread.Sleep(300);
                }

                return answer(requestLine);
            };

            return () => count;
        }

        /// <summary>
        /// Returns the names of one of the stub's lists, in order.
        /// </summary>
        /// <param name="prefix">What each name starts with.</param>
        private static IEnumerable<string> Names( string prefix ) =>
            Enumerable.Range(1, Wide).Select(number => $"{prefix}{number:00}");

        /// <summary>
        /// Returns a stub holding Sample.Basic, whose first dimension has children, the last of which has children too.
        /// </summary>
        private static LoopbackEssbaseStub Stub() => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine => requestLine.Split(' ')[1].Split('?') switch
            {
                [ var path ]            when path.EndsWith("/applications/Sample")                            => (HttpStatusCode.OK, @"{""name"":""Sample""}"),
                [ var path ]            when path.EndsWith("/applications/Sample/databases/Basic")            => (HttpStatusCode.OK, @"{""name"":""Basic""}"),
                [ var path, .. ]        when path.EndsWith("/applications/Sample/databases/Basic/dimensions") => (HttpStatusCode.OK, @"{""items"":[{""name"":""Dimension01""}]}"),
                [ var path, .. ]        when path.EndsWith("/outline/Sample/Basic/Dimension01")               => (HttpStatusCode.OK, $@"{{""name"":""Dimension01"",""numberOfChildren"":{Wide}}}"),
                [ var path ]            when path.EndsWith("/outline/Sample/Basic")                           => (HttpStatusCode.OK, Members(string.Empty)),
                [ var path, var query ] when path.EndsWith("/outline/Sample/Basic")                           => (HttpStatusCode.OK, Members(query)),
                _ => null
            }
        };

        /// <summary>
        /// Returns the body answering a member request with the given query.
        /// </summary>
        /// <param name="query">The query string, without its question mark.</param>
        private static string Members( string query )
        {
            var parameters = query.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries)
                                  .Select(parameter => parameter.Split('='))
                                  .ToDictionary(parameter => parameter[0], parameter => parameter[1]);

            var prefix = !parameters.TryGetValue("parent", out var parent) ? "Dimension"
                       : parent is "Dimension01"                          ? "Child"
                       : parent is "Child60"                              ? "Grandchild"
                       : null;

            var limit = parameters.TryGetValue("limit", out var given) ? int.Parse(given) : 50;
            var names = prefix is null ? Enumerable.Empty<string>() : Names(prefix).Take(limit is 0 ? Wide : limit);

            var items = names.Select(name => $@"{{""name"":""{name}"",""parentName"":""{parent}"",""dimensionName"":""Dimension01"",""numberOfChildren"":{(name is "Dimension01" or "Child60" ? Wide : 0)}}}");

            return $@"{{""items"":[{string.Join(",", items)}]}}";
        }

        /// <summary>
        /// Returns Sample.Basic from the given stub.
        /// </summary>
        /// <param name="stub">The stub.</param>
        private static async Task<IEssCube> CubeAsync( LoopbackEssbaseStub stub ) =>
            await new EssServer(stub.BasePath, "admin", "password")
                .GetApplicationAsync("Sample", TestContext.Current.CancellationToken)
                .GetCubeAsync("Basic", TestContext.Current.CancellationToken);
    }
}
