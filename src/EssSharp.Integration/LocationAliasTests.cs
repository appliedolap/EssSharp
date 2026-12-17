using System;
using System.Collections.Generic;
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
    [CollectionDefinition(nameof(LocationAliasTests), DisableParallelization = true), CollectionPriority(26)]
    public class LocationAliasTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What the location aliases of a cube do against Essbase: how they are made, read, listed, pointed at another cube and deleted, which
    /// names the server takes and refuses, and what an alias made with a connection is. The tests work in two applications that they create
    /// themselves, with connections of their own that point at hosts that are not there (an alias does not connect to what it points at),
    /// and delete all of them at the end (and at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(LocationAliasTests)), Trait("type", "execute")]
    public class LocationAliasTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public LocationAliasTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string HolderApplication = @"esssharp_la_a";
        private const string TargetApplication = @"esssharp_la_b";
        private const string CubeName          = @"Basic";
        private const string ServerConnection  = @"esssharp_la_gc";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"LocationAliasTests - 01 - Essbase_Cube_MakesReadsListsPointsAtAnotherCubeAndDeletesLocationAliases_AndRefusesTheNamesItDoesNotTake"), Priority(01)]
        public async Task Essbase_Cube_MakesReadsListsPointsAtAnotherCubeAndDeletesLocationAliases_AndRefusesTheNamesItDoesNotTake()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateApplicationsAsync(server);

                Assert.Empty(await cube.GetLocationAliasesAsync(cancellationToken: Token));

                // An alias is made of a name and the cube that it points at, and has the server that holds it, which is not the one that was given.
                var made = await cube.CreateLocationAliasAsync("esssharp_la_1", TargetApplication, CubeName, cancellationToken: Token);

                Assert.Equal("esssharp_la_1", made.Name);
                Assert.Equal(EssType.LocationAlias, made.Type);
                Assert.Same(cube, made.Cube);
                Assert.Equal(TargetApplication, made.TargetApplicationName);
                Assert.Equal(CubeName, made.TargetCubeName);
                Assert.EndsWith("/essbase/agent", made.ServerName);
                Assert.Equal(string.Empty, made.UserName);

                // The server trims the name, and lists the aliases newest first, not by name.
                var padded = await cube.CreateLocationAliasAsync(" \t esssharp_la_2\t\r\n ", TargetApplication, CubeName, cancellationToken: Token);

                Assert.Equal("esssharp_la_2", padded.Name);
                Assert.Equal(new[] { "esssharp_la_2", "esssharp_la_1" }, await AliasNamesAsync(cube));

                // The alias is got by a name in any case, and has the name it was made with. The server does not trim the name it is asked for.
                var got = await cube.GetLocationAliasAsync("ESSSHARP_LA_1", Token);

                Assert.Equal("esssharp_la_1", got.Name);
                Assert.Equal(TargetApplication, got.TargetApplicationName);

                await RefusedAsync("does not exist", () => cube.GetLocationAliasAsync(" esssharp_la_1 ", Token));
                await RefusedAsync("does not exist", () => cube.GetLocationAliasAsync("esssharp_la_missing", Token));

                // A name that the cube has an alias of is refused, whatever its case, and so is one that is too long. The library refuses a blank one first.
                await RefusedAsync("already exists", () => cube.CreateLocationAliasAsync("ESSSHARP_LA_2", TargetApplication, CubeName, cancellationToken: Token));
                await RefusedAsync("Name too long", () => cube.CreateLocationAliasAsync(new string('n', 31), TargetApplication, CubeName, cancellationToken: Token));
                await RefusedAsync("Name too long", () => cube.CreateLocationAliasAsync("esssharp_la_3", new string('a', 31), CubeName, cancellationToken: Token));
                await RefusedAsync("Name too long", () => cube.CreateLocationAliasAsync("esssharp_la_3", TargetApplication, new string('c', 31), cancellationToken: Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateLocationAliasAsync(" ", TargetApplication, CubeName, cancellationToken: Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateLocationAliasAsync("esssharp_la_3", "", CubeName, cancellationToken: Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateLocationAliasAsync("esssharp_la_3", TargetApplication, null, cancellationToken: Token));

                var longest = await cube.CreateLocationAliasAsync(new string('n', 30), new string('a', 30), new string('c', 30), cancellationToken: Token);

                // The length is a string's: a character that is two of them counts as two, and not as the bytes that it is.
                var wide = await cube.CreateLocationAliasAsync(new string('\u00fc', 30), TargetApplication, CubeName, cancellationToken: Token);

                await RefusedAsync("Name too long", () => cube.CreateLocationAliasAsync(string.Concat(Enumerable.Repeat("\U0001F600", 16)), TargetApplication, CubeName, cancellationToken: Token));
                await wide.DeleteAsync(Token);

                Assert.Equal(new string('n', 30), longest.Name);
                Assert.Equal(new string('c', 30), longest.TargetCubeName);

                // The server does not look for the cube that an alias points at, and keeps the names as they are given, spaces included.
                var elsewhere = await cube.CreateLocationAliasAsync("esssharp_la_4", " esssharp_la_nowhere ", "NoCube", cancellationToken: Token);

                Assert.Equal(" esssharp_la_nowhere ", elsewhere.TargetApplicationName);
                Assert.Equal("NoCube", (await cube.GetLocationAliasAsync("esssharp_la_4", Token)).TargetCubeName);

                Assert.Equal(new[] { "esssharp_la_4", new string('n', 30), "esssharp_la_2", "esssharp_la_1" }, await AliasNamesAsync(cube));

                // The aliases are listed by what they point at and the server they are on, whatever the case of what they are asked by, and a blank filter is none.
                var serverName = made.ServerName;

                Assert.Equal(new[] { "esssharp_la_2", "esssharp_la_1" }, await AliasNamesAsync(cube, application: TargetApplication.ToUpperInvariant(), target: CubeName));
                Assert.Equal(new[] { "esssharp_la_4" }, await AliasNamesAsync(cube, target: "nocube"));
                Assert.Equal(new[] { new string('n', 30) }, await AliasNamesAsync(cube, application: new string('a', 30)));
                Assert.Equal(new[] { "esssharp_la_4", new string('n', 30), "esssharp_la_2", "esssharp_la_1" }, await AliasNamesAsync(cube, server: serverName));
                Assert.Empty(await AliasNamesAsync(cube, application: TargetApplication, target: "NoCube"));
                Assert.Empty(await AliasNamesAsync(cube, server: "no-such-host:1423"));
                Assert.Equal(4, (await AliasNamesAsync(cube, application: " ", target: "", server: "")).Length);

                // An alias is pointed at another cube, and keeps its name and its server. The cube does not have to be there. The server lists the alias first
                // after it, as it does the newest.
                await got.UpdateAsync(HolderApplication, CubeName, Token);

                Assert.Equal("esssharp_la_1", got.Name);
                Assert.Equal(HolderApplication, got.TargetApplicationName);
                Assert.Equal(serverName, got.ServerName);
                Assert.Equal(HolderApplication, (await cube.GetLocationAliasAsync("esssharp_la_1", Token)).TargetApplicationName);
                Assert.Equal(new[] { "esssharp_la_1", "esssharp_la_4", new string('n', 30), "esssharp_la_2" }, await AliasNamesAsync(cube));

                await got.UpdateAsync(new string('a', 30), "Nothing", Token);

                Assert.Equal("Nothing", (await cube.GetLocationAliasAsync("esssharp_la_1", Token)).TargetCubeName);

                // The server changes an alias by deleting it and making it again, and one that it cannot make again is gone, so the library refuses a name that is blank or too
                // long and asks the server nothing. The alias is as it was.
                await Assert.ThrowsAsync<ArgumentException>(() => got.UpdateAsync(TargetApplication, new string('c', 31), Token));
                await Assert.ThrowsAsync<ArgumentException>(() => got.UpdateAsync(new string('a', 31), CubeName, Token));
                await Assert.ThrowsAsync<ArgumentException>(() => got.UpdateAsync(TargetApplication, " ", Token));

                Assert.Equal(new string('a', 30), (await cube.GetLocationAliasAsync("esssharp_la_1", Token)).TargetApplicationName);
                Assert.Equal("Nothing", (await cube.GetLocationAliasAsync("esssharp_la_1", Token)).TargetCubeName);

                // An alias that is not there is not changed, and one that is deleted is not deleted twice.
                var gone = await cube.GetLocationAliasAsync("esssharp_la_4", Token);

                await gone.DeleteAsync(Token);

                await RefusedAsync("Alias name does not exist", () => gone.UpdateAsync(TargetApplication, CubeName, Token));
                await RefusedAsync("not found -- delete failed", () => gone.DeleteAsync(Token));
                await RefusedAsync("does not exist", () => cube.GetLocationAliasAsync("esssharp_la_4", Token));

                Assert.Equal(new[] { "esssharp_la_1", new string('n', 30), "esssharp_la_2" }, await AliasNamesAsync(cube));

                // A no-break space is not trimmed by the server, as a tab is, so the alias is got by the name with it.
                var kept = await cube.CreateLocationAliasAsync("\u00a0esssharp_la_nb\u00a0", TargetApplication, CubeName, cancellationToken: Token);

                Assert.Equal("\u00a0esssharp_la_nb\u00a0", kept.Name);
                Assert.Equal("\u00a0esssharp_la_nb\u00a0", (await cube.GetLocationAliasAsync("\u00a0esssharp_la_nb\u00a0", Token)).Name);

                await kept.DeleteAsync(Token);

                // A name can have a space and most special characters, and the member of the alias that has one reaches it.
                foreach ( var name in new[] { "esssharp la 5", "esssharp/la/6", "esssharp?la#7", "esssharp%41", "esssharp;la.8", "esssharpünï", "esssharp'q'" } )
                {
                    var awkward = await cube.CreateLocationAliasAsync(name, TargetApplication, CubeName, cancellationToken: Token);

                    Assert.Equal(name, awkward.Name);
                    Assert.Equal(name, (await cube.GetLocationAliasAsync(name, Token)).Name);

                    await awkward.UpdateAsync(HolderApplication, CubeName, Token);

                    Assert.Equal(HolderApplication, (await cube.GetLocationAliasAsync(name, Token)).TargetApplicationName);

                    await awkward.DeleteAsync(Token);

                    await RefusedAsync("does not exist", () => cube.GetLocationAliasAsync(name, Token));
                }

                // The aliases are deleted, and the other aliases are as they were.
                await padded.DeleteAsync(Token);

                Assert.Equal(new[] { "esssharp_la_1", new string('n', 30) }, await AliasNamesAsync(cube));

                await longest.DeleteAsync(Token);
                await got.DeleteAsync(Token);

                Assert.Empty(await cube.GetLocationAliasesAsync(cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"LocationAliasTests - 02 - Essbase_Cube_MakesLocationAliasesWithTheConnectionsOfTheServerAndOfTheApplication_WhichCannotBePointedAtAnotherCube"), Priority(02)]
        public async Task Essbase_Cube_MakesLocationAliasesWithTheConnectionsOfTheServerAndOfTheApplication_WhichCannotBePointedAtAnotherCube()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube        = await CreateApplicationsAsync(server);
                var application = cube.Application;
                var target      = await server.GetApplicationAsync(TargetApplication, Token);

                // Connections to Essbase instances that are not there, which an alias takes the host and port and the user of. The server of one is the server's, and the
                // other is the application's.
                var ofServer      = await server.CreateConnectionAsync(Connection(ServerConnection, "esssharp-no-such-host.invalid", 1423, "remote_user"), Token);
                var ofApplication = await application.CreateConnectionAsync(Connection("esssharp_la_ac", "esssharp-other-host.invalid", 9000, "application_user"), Token);
                var ofTarget      = await target.CreateConnectionAsync(Connection("esssharp_la_bc", "esssharp-third-host.invalid", 9001, "target_user"), Token);

                var remote = await cube.CreateLocationAliasAsync("esssharp_la_g", TargetApplication, CubeName, ofServer, Token);

                Assert.Equal("esssharp-no-such-host.invalid:1423", remote.ServerName);
                Assert.Equal("remote_user", remote.UserName);
                Assert.Equal(TargetApplication, remote.TargetApplicationName);

                var local = await cube.CreateLocationAliasAsync("esssharp_la_a", TargetApplication, CubeName, ofApplication, Token);

                Assert.Equal("esssharp-other-host.invalid:9000", local.ServerName);
                Assert.Equal("application_user", local.UserName);

                // A connection is looked for by its exact name, among the connections of the server, or among those of the application that holds the cube, so the library
                // refuses a connection of the application of another cube, which the server would take for the one of its own of that name.
                var wrong = await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateLocationAliasAsync("esssharp_la_t", TargetApplication, CubeName, ofTarget, Token));

                Assert.Equal("connection", wrong.ParamName);

                Assert.Equal(new[] { "esssharp_la_a", "esssharp_la_g" }, await AliasNamesAsync(cube));

                // The aliases are listed by the server they are on, which the server matches without regard to case, and not by a part of it.
                Assert.Equal(new[] { "esssharp_la_g" }, await AliasNamesAsync(cube, server: "ESSSHARP-NO-SUCH-HOST.INVALID:1423"));
                Assert.Empty(await AliasNamesAsync(cube, server: "esssharp-no-such-host.invalid"));

                // The server does not point an alias that was made with a connection at another cube, and changes nothing.
                await RefusedAsync("cannot be updated", () => remote.UpdateAsync(HolderApplication, CubeName, Token));
                await RefusedAsync("cannot be updated", () => local.UpdateAsync(HolderApplication, CubeName, Token));

                Assert.Equal(TargetApplication, remote.TargetApplicationName);
                Assert.Equal(TargetApplication, (await cube.GetLocationAliasAsync("esssharp_la_g", Token)).TargetApplicationName);
                Assert.Equal(TargetApplication, (await cube.GetLocationAliasAsync("esssharp_la_a", Token)).TargetApplicationName);

                // The alias does not keep its connection: it is as it was when the connection is deleted.
                await ofServer.DeleteConnectionAsync(Token);
                await ofApplication.DeleteConnectionAsync(Token);

                // A connection that is not there is refused by the server, and makes no alias.
                await RefusedAsync("No connection exists with name", () => cube.CreateLocationAliasAsync("esssharp_la_t", TargetApplication, CubeName, ofServer, Token));
                await RefusedAsync("No connection exists with name", () => cube.CreateLocationAliasAsync("esssharp_la_t", TargetApplication, CubeName, ofApplication, Token));

                var kept = await cube.GetLocationAliasAsync("esssharp_la_g", Token);

                Assert.Equal("esssharp-no-such-host.invalid:1423", kept.ServerName);
                Assert.Equal("remote_user", kept.UserName);
                Assert.Equal("esssharp-other-host.invalid:9000", (await cube.GetLocationAliasAsync("esssharp_la_a", Token)).ServerName);

                await kept.DeleteAsync(Token);
                await local.DeleteAsync(Token);

                Assert.Empty(await cube.GetLocationAliasesAsync(cancellationToken: Token));
            });
        }

        #region Helpers

        /// <summary>
        /// Runs the test with the applications and the connection it uses cleaned away before it and after it, and without hiding why the test failed when the
        /// clean up after it fails as well.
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
        /// Asserts that the action is refused by the server: it throws an exception of the library, whose message has the server's refusal after it, which is
        /// HTTP 400, and the part of it that the given text names.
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
        /// Gives the options of a connection to an Essbase instance that is not there.
        /// </summary>
        /// <param name="name">The name of the connection.</param>
        /// <param name="host">The host.</param>
        /// <param name="port">The port.</param>
        /// <param name="user">The user.</param>
        private static EssDatasourceConnectionOptions Connection( string name, string host, int port, string user ) =>
            new EssDatasourceConnectionOptions(name, EssDatasourceConnectionType.ESSBASE) { Host = host, Port = port, User = user, Password = "not-used" };

        /// <summary>
        /// Returns the names of the aliases of the cube that the filters leave, in the order the server lists them.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="application">The name of the application that the aliases point at, or null for any.</param>
        /// <param name="target">The name of the cube that the aliases point at, or null for any.</param>
        /// <param name="server">The name of the server, or null for any.</param>
        private static async Task<string[]> AliasNamesAsync( IEssCube cube, string application = null, string target = null, string server = null ) =>
            (await cube.GetLocationAliasesAsync(application, target, server, Token)).Select(alias => alias.Name).ToArray();

        /// <summary>
        /// Creates the application that holds the aliases, and the one that they point at, each with a cube, and returns the cube that holds the aliases.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateApplicationsAsync( IEssServer server )
        {
            await server.CreateApplicationAsync(TargetApplication, CubeName, cancellationToken: Token);

            return await (await server.CreateApplicationAsync(HolderApplication, CubeName, cancellationToken: Token)).GetCubeAsync(CubeName, Token);
        }

        /// <summary>
        /// Deletes the applications and the connection of these tests, if the server has them, which it does when a failed run left them. The connections of
        /// an application go with it.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    foreach ( var name in new[] { HolderApplication, TargetApplication } )
                    {
                        if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == name) is { } application )
                            await application.DeleteAsync(CancellationToken.None);
                    }

                    if ( (await server.GetConnectionsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == ServerConnection) is { } connection )
                        await connection.DeleteConnectionAsync(CancellationToken.None);

                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).Any(candidate => candidate.Name == HolderApplication || candidate.Name == TargetApplication) )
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
