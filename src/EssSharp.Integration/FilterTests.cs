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
    [CollectionDefinition(nameof(FilterTests), DisableParallelization = true), CollectionPriority(23)]
    public class FilterTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What the filters of a cube do against Essbase: how they are made, read, changed, copied, renamed, checked and deleted, which
    /// names and rows the server refuses, and to whom a filter can be given. The tests work on a copy of Sample.Basic and a copy of the
    /// application ASOSamp, in applications they create themselves, with users and a group of their own, and delete all of them at the
    /// end (and at the start, should a failed run have left them), so no cube the server holds is changed. They only read Sample.Basic
    /// and ASOSamp.
    /// </summary>
    [Collection(nameof(FilterTests)), Trait("type", "execute")]
    public class FilterTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public FilterTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string BlockApplication     = @"esssharp_flt_a";
        private const string AggregateApplication = @"esssharp_flt_b";
        private const string CopyName             = @"BasicCopy";
        private const string Password             = @"Passw0rd!2026";

        private const string Reader      = @"esssharp_flt_u1";
        private const string AppManager  = @"esssharp_flt_u2";
        private const string NoRole      = @"esssharp_flt_u3";
        private const string DbManager   = @"esssharp_flt_u4";
        private const string Group       = @"esssharp_flt_g1";

        private static readonly string[] Users = { Reader, AppManager, NoRole, DbManager };

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"FilterTests - 01 - Essbase_BlockStorageCube_MakesReadsChangesCopiesRenamesChecksAndDeletesFilters_AndRefusesTheNamesAndRowsItDoesNotTake"), Priority(01)]
        public async Task Essbase_BlockStorageCube_MakesReadsChangesCopiesRenamesChecksAndDeletesFilters_AndRefusesTheNamesAndRowsItDoesNotTake()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube   = await CreateCopyOfSampleBasicAsync(server);
                var before = await FilterNamesAsync(cube);

                // A filter is made of rows, and is by the name the server answers: it trims the name and keeps its case.
                var rows = new[]
                {
                    new EssFilterRow(EssFilterAccess.Read,     "@IDESCENDANTS(\"East\")"),
                    new EssFilterRow(EssFilterAccess.None,     "West"),
                    new EssFilterRow(EssFilterAccess.Write,    "Central"),
                    new EssFilterRow(EssFilterAccess.MetaRead, "South"),
                    new EssFilterRow(EssFilterAccess.Read,     "East, Sales"),
                    new EssFilterRow(EssFilterAccess.Write,    "@CHILDREN(\"Market\"), Actual")
                };

                var made = await cube.CreateFilterAsync("esssharp_F1", rows, Token);

                Assert.Equal("esssharp_F1", made.Name);
                Assert.Equal(EssType.Filter, made.Type);
                Assert.Same(cube, made.Cube);

                var padded = await cube.CreateFilterAsync(" esssharp_f2 ", new[] { new EssFilterRow(EssFilterAccess.Read, "East") }, Token);

                Assert.Equal("esssharp_f2", padded.Name);
                Assert.Equal(before.Concat(new[] { "esssharp_F1", "esssharp_f2" }).Order(StringComparer.Ordinal), await FilterNamesAsync(cube));

                // The filter is got by a name in any case, and has the name it was asked by. The rows are those that were given, but not in
                // the order they were given, which the server does not keep.
                var got = await cube.GetFilterAsync("ESSSHARP_f1", Token);

                Assert.Equal("ESSSHARP_f1", got.Name);
                Assert.Equal(Describe(rows), Describe(await got.GetRowsAsync(Token)));

                // Two rows that are the same are kept as two.
                var twice   = new[] { new EssFilterRow(EssFilterAccess.Read, "East"), new EssFilterRow(EssFilterAccess.Read, "East") };
                var doubled = await cube.CreateFilterAsync("esssharp_twice", twice, Token);

                Assert.Equal(Describe(twice), Describe(await doubled.GetRowsAsync(Token)));

                await doubled.DeleteAsync(Token);

                // A name the server has a filter of already is refused, whatever its case, and so is one that it does not take.
                await RefusedAsync("already exists", () => cube.CreateFilterAsync("ESSSHARP_F1", rows, Token));
                await RefusedAsync("contains a space character", () => cube.CreateFilterAsync("esssharp f3", rows, Token));
                await RefusedAsync("invalid special character", () => cube.CreateFilterAsync("esssharp/f3", rows, Token));
                await RefusedAsync("invalid special character", () => cube.CreateFilterAsync("esssharp'f3", rows, Token));
                await RefusedAsync("does not exist", () => cube.GetFilterAsync("esssharp_missing", Token));

                // A member that the cube does not have, and a function it does not know, are refused with a number for the row that is not
                // reliably theirs, as the server numbers the rows in an order of its own, and make no filter. The server also refuses a row with
                // no member specification, but with a message that is not the reason and leaves a filter of its own making behind, so the library
                // refuses it first and asks the server nothing.
                await RefusedAsync("Invalid syntax in filter line [", () => cube.CreateFilterAsync("esssharp_bad1", new[] { new EssFilterRow(EssFilterAccess.Read, "NoSuchMember") }, Token));
                await RefusedAsync("Invalid syntax in filter line [", () => cube.CreateFilterAsync("esssharp_bad2", new[] { new EssFilterRow(EssFilterAccess.Read, "East"), new EssFilterRow(EssFilterAccess.Read, "@NOSUCHFUNCTION(\"East\")") }, Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateFilterAsync("esssharp_bad3", new[] { new EssFilterRow(EssFilterAccess.Read, "") }, Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateFilterAsync("esssharp_bad4", new[] { new EssFilterRow((EssFilterAccess)7, "East") }, Token));

                Assert.Equal(before.Concat(new[] { "esssharp_F1", "esssharp_f2" }).Order(StringComparer.Ordinal), await FilterNamesAsync(cube));

                // A check makes no filter, takes the name of a filter that the cube has, and refuses what a creation refuses.
                await cube.ValidateFilterAsync("esssharp_checked", rows, Token);
                await cube.ValidateFilterAsync("esssharp_F1", rows, Token);
                await RefusedAsync("Invalid syntax in filter line [", () => cube.ValidateFilterAsync("esssharp_checked", new[] { new EssFilterRow(EssFilterAccess.Read, "NoSuchMember") }, Token));
                await RefusedAsync("contains a space character", () => cube.ValidateFilterAsync("esssharp checked", rows, Token));

                Assert.Equal(before.Concat(new[] { "esssharp_F1", "esssharp_f2" }).Order(StringComparer.Ordinal), await FilterNamesAsync(cube));

                // The rows of a filter are replaced, and the filter keeps its name. Rows that the server refuses leave it the rows it had.
                var replacement = new[] { new EssFilterRow(EssFilterAccess.Write, "@IDESCENDANTS(\"West\")"), new EssFilterRow(EssFilterAccess.None, "South") };

                await got.EditAsync(replacement, Token);

                Assert.Equal(Describe(replacement), Describe(await got.GetRowsAsync(Token)));

                await RefusedAsync("Invalid syntax in filter line [", () => got.EditAsync(new[] { new EssFilterRow(EssFilterAccess.Read, "NoSuchMember") }, Token));

                Assert.Equal(Describe(replacement), Describe(await got.GetRowsAsync(Token)));
                Assert.Equal("ESSSHARP_f1", got.Name);

                // A copy has the rows of its filter, and its own name, and the filter is as it was.
                var copy = await got.CopyAsync(" esssharp_f1c ", Token);

                Assert.Equal("esssharp_f1c", copy.Name);
                Assert.Equal(Describe(replacement), Describe(await copy.GetRowsAsync(Token)));
                Assert.Equal(Describe(replacement), Describe(await got.GetRowsAsync(Token)));

                await RefusedAsync("already exists", () => got.CopyAsync("esssharp_f2", Token));
                await RefusedAsync("already exists", () => got.CopyAsync("ESSSHARP_F1C", Token));
                await Assert.ThrowsAsync<ArgumentException>(() => got.CopyAsync("esssharp_F1", Token));
                await Assert.ThrowsAsync<ArgumentException>(() => got.CopyAsync(" ", Token));

                // A filter is renamed, and is by its new name from then on, and by no other.
                await copy.RenameAsync("esssharp_f1r", Token);

                Assert.Equal("esssharp_f1r", copy.Name);
                Assert.Equal(Describe(replacement), Describe(await copy.GetRowsAsync(Token)));
                Assert.Equal("esssharp_f1r", (await cube.GetFilterAsync("esssharp_f1r", Token)).Name);

                await RefusedAsync("does not exist", () => cube.GetFilterAsync("esssharp_f1c", Token));
                await RefusedAsync("already exists", () => copy.RenameAsync("esssharp_f2", Token));
                await RefusedAsync("contains a space character", () => copy.RenameAsync("esssharp f1r", Token));
                await Assert.ThrowsAsync<ArgumentException>(() => copy.RenameAsync("ESSSHARP_F1R", Token));

                Assert.Equal("esssharp_f1r", copy.Name);

                // A filter that is deleted is gone, and the server does not have it to delete again.
                await copy.DeleteAsync(Token);

                await RefusedAsync("does not exist", () => cube.GetFilterAsync("esssharp_f1r", Token));
                await RefusedAsync("does not exist", () => copy.DeleteAsync(Token));
                await RefusedAsync("does not exist", () => copy.GetRowsAsync(Token));

                Assert.Equal(before.Concat(new[] { "esssharp_F1", "esssharp_f2" }).Order(StringComparer.Ordinal), await FilterNamesAsync(cube));

                // Everything that was made is deleted with the application, and the filters of the cube are not those of Sample.Basic.
                await made.DeleteAsync(Token);
                await padded.DeleteAsync(Token);

                Assert.Equal(before, await FilterNamesAsync(cube));

                // A cube that is stopped takes a filter as a started one does, and gives its rows.
                await cube.StopAsync(Token);

                Assert.Equal(EssApplicationStatus.Stopped, cube.Status);

                var stopped = await cube.CreateFilterAsync("esssharp_stopped", new[] { new EssFilterRow(EssFilterAccess.Read, "East") }, Token);

                Assert.Equal(new[] { "Read|East" }, Describe(await stopped.GetRowsAsync(Token)));

                await stopped.DeleteAsync(Token);

                Assert.Equal(before, await FilterNamesAsync(cube));
            });
        }

        [Fact(DisplayName = @"FilterTests - 02 - Essbase_Filter_IsGivenToUsersAndGroupsWhoHoldARoleThatTakesIt_AndTheServerSkipsWithoutSayingSoWhatItWillNotTake"), Priority(02)]
        public async Task Essbase_Filter_IsGivenToUsersAndGroupsWhoHoldARoleThatTakesIt_AndTheServerSkipsWithoutSayingSoWhatItWillNotTake()
        {
            var server = GetEssServer();

            Assert.SkipUnless(await server.SupportsAsync(EssFeature.UserGroupManagement, Token), "The server does not manage users and groups, so there are no users to give a filter.");

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyOfSampleBasicAsync(server);

                foreach ( var id in Users )
                    await server.CreateUserAsync(new EssUserCreationOptions(id, Password, EssServerRole.User), Token);

                await server.CreateGroupAsync(Group, EssServerRole.User, null, Token);

                // The roles that take a filter are those of a user of the data: the server refuses an application manager, and a user with no role.
                await cube.Application.CreatePermissionsAsync(Reader,     EssApplicationRole.db_access,   cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(DbManager,  EssApplicationRole.db_manager,  cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(AppManager, EssApplicationRole.app_manager, cancellationToken: Token);
                await cube.Application.CreatePermissionsAsync(Group,      EssApplicationRole.db_update,   isGroup: true, cancellationToken: Token);

                var rows   = new[] { new EssFilterRow(EssFilterAccess.Read, "East"), new EssFilterRow(EssFilterAccess.None, "West") };
                var filter = await cube.CreateFilterAsync("esssharp_perm", rows, Token);

                Assert.Empty(await filter.GetPermissionsAsync(Token));

                // A user or a group is given the filter, and the permission is of the kind it was given as.
                var user  = await filter.CreatePermissionAsync(Reader, cancellationToken: Token);
                var group = await filter.CreatePermissionAsync(Group, isGroup: true, cancellationToken: Token);

                Assert.Equal((Reader, EssPermissionType.User),  (user.Name,  user.PermissionType));
                Assert.Equal((Group,  EssPermissionType.Group), (group.Name, group.PermissionType));
                Assert.Equal(EssType.FilterPermission, user.Type);
                Assert.Same(filter, user.Filter);
                Assert.Equal(new[] { (Group, EssPermissionType.Group), (Reader, EssPermissionType.User) }, await PermissionsAsync(filter));

                // Giving it again makes no second permission, and the server lists a user by the ID it has them by, not by the one it was asked by.
                await filter.CreatePermissionAsync(Reader, cancellationToken: Token);
                await filter.CreatePermissionAsync(Reader.ToUpperInvariant(), cancellationToken: Token);

                Assert.Equal(new[] { (Group, EssPermissionType.Group), (Reader, EssPermissionType.User) }, await PermissionsAsync(filter));

                // The server refuses a user that holds no role that takes a filter, one it does not have, and an ID that is of the other kind.
                await RefusedAsync("not allowed to be assigned to a filter", () => filter.CreatePermissionAsync(AppManager, cancellationToken: Token));
                await RefusedAsync("not allowed to be assigned to a filter", () => filter.CreatePermissionAsync(NoRole, cancellationToken: Token));
                await RefusedAsync("does not exist", () => filter.CreatePermissionAsync("esssharp_flt_nobody", cancellationToken: Token));
                await RefusedAsync("does not exist", () => filter.CreatePermissionAsync(Group, cancellationToken: Token));
                await RefusedAsync("does not exist", () => filter.CreatePermissionAsync(Reader, isGroup: true, cancellationToken: Token));

                Assert.Equal(new[] { (Group, EssPermissionType.Group), (Reader, EssPermissionType.User) }, await PermissionsAsync(filter));

                // A change of rows, a rename and a copy: the filter keeps its permissions through the first two, and the copy has none.
                await filter.EditAsync(new[] { new EssFilterRow(EssFilterAccess.Write, "Central") }, Token);

                Assert.Equal(new[] { (Group, EssPermissionType.Group), (Reader, EssPermissionType.User) }, await PermissionsAsync(filter));

                var copy = await filter.CopyAsync("esssharp_perm_c", Token);

                Assert.Empty(await copy.GetPermissionsAsync(Token));

                await filter.RenameAsync("esssharp_perm_r", Token);

                Assert.Equal(new[] { (Group, EssPermissionType.Group), (Reader, EssPermissionType.User) }, await PermissionsAsync(filter));

                // The permissions are replaced with those that the server takes. It does not refuse the others and does not say that it left
                // them out: it has no permission of a user with no role, of a user it does not have, or of a user's ID given as a group's, and
                // it takes an ID that is given twice once. It does take an application manager, whom the permission of one is refused to.
                var held = await filter.ReplacePermissionsAsync(new[] { Reader, AppManager, NoRole, "esssharp_flt_nobody", Reader }, new[] { Group, "esssharp_flt_nogroup", Reader }, Token);

                var expected = new[] { (Group, EssPermissionType.Group), (Reader, EssPermissionType.User), (AppManager, EssPermissionType.User) };

                Assert.Equal(expected, held.Select(item => (item.Name, item.PermissionType)).Order());
                Assert.Equal(expected, await PermissionsAsync(filter));

                held = await filter.ReplacePermissionsAsync(new[] { Reader }, cancellationToken: Token);

                Assert.Equal(new[] { (Reader, EssPermissionType.User) }, held.Select(item => (item.Name, item.PermissionType)));

                held = await filter.ReplacePermissionsAsync(Array.Empty<string>(), new[] { Group }, Token);

                Assert.Equal(new[] { (Group, EssPermissionType.Group) }, held.Select(item => (item.Name, item.PermissionType)));

                // None is given to leave the filter with none, and the permission is removed on its own, and the server does not mind one that
                // is not there.
                Assert.Empty(await filter.ReplacePermissionsAsync(Array.Empty<string>(), cancellationToken: Token));

                await filter.CreatePermissionAsync(Reader, cancellationToken: Token);
                await filter.CreatePermissionAsync(Group, isGroup: true, cancellationToken: Token);

                var permissions = await filter.GetPermissionsAsync(Token);

                await permissions.Single(item => item.Name == Reader).RemoveAsync(Token);

                Assert.Equal(new[] { (Group, EssPermissionType.Group) }, await PermissionsAsync(filter));

                await permissions.Single(item => item.Name == Reader).RemoveAsync(Token);

                Assert.Equal(new[] { (Group, EssPermissionType.Group) }, await PermissionsAsync(filter));

                // A filter that is deleted takes its permissions with it, and a filter of the same name made again has none.
                await filter.DeleteAsync(Token);

                var again = await cube.CreateFilterAsync("esssharp_perm_r", rows, Token);

                Assert.Empty(await again.GetPermissionsAsync(Token));

                // A user's permission goes with the role that makes it possible.
                await again.CreatePermissionAsync(Reader, cancellationToken: Token);

                await (await cube.Application.GetPermissionsAsync(cancellationToken: Token)).Single(item => item.Name == Reader).RemovePermissionsAsync(Token);

                Assert.Empty(await again.GetPermissionsAsync(Token));

                // A database manager takes a filter as a user with access to the data does.
                var manager = await again.CreatePermissionAsync(DbManager, cancellationToken: Token);

                Assert.Equal((DbManager, EssPermissionType.User), (manager.Name, manager.PermissionType));
                Assert.Equal(new[] { (DbManager, EssPermissionType.User) }, await PermissionsAsync(again));
            });
        }

        [Fact(DisplayName = @"FilterTests - 03 - Essbase_AggregateStorageCube_MakesReadsChangesCopiesRenamesAndDeletesFilters"), Priority(03)]
        public async Task Essbase_AggregateStorageCube_MakesReadsChangesCopiesRenamesAndDeletesFilters()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube   = await CreateCopyOfAsoSampAsync(server);
                var before = await FilterNamesAsync(cube);

                var rows   = new[] { new EssFilterRow(EssFilterAccess.Read, "@IDESCENDANTS(\"Stores\")"), new EssFilterRow(EssFilterAccess.None, "Stores") };
                var filter = await cube.CreateFilterAsync("esssharp_aso", rows, Token);

                Assert.Equal("esssharp_aso", filter.Name);
                Assert.Equal(Describe(rows), Describe(await filter.GetRowsAsync(Token)));

                await cube.ValidateFilterAsync("esssharp_aso_checked", rows, Token);
                await RefusedAsync("Invalid syntax in filter line [", () => cube.CreateFilterAsync("esssharp_aso_bad", new[] { new EssFilterRow(EssFilterAccess.Read, "NoSuchMember") }, Token));
                await RefusedAsync("already exists", () => cube.CreateFilterAsync("ESSSHARP_ASO", rows, Token));

                await filter.EditAsync(new[] { new EssFilterRow(EssFilterAccess.Write, "Stores") }, Token);

                Assert.Equal(new[] { "Write|Stores" }, Describe(await filter.GetRowsAsync(Token)));

                var copy = await filter.CopyAsync("esssharp_aso_c", Token);

                await copy.RenameAsync("esssharp_aso_r", Token);

                Assert.Equal(before.Concat(new[] { "esssharp_aso", "esssharp_aso_r" }).Order(StringComparer.Ordinal), await FilterNamesAsync(cube));
                Assert.Equal(new[] { "Write|Stores" }, Describe(await (await cube.GetFilterAsync("esssharp_aso_r", Token)).GetRowsAsync(Token)));

                await copy.DeleteAsync(Token);
                await filter.DeleteAsync(Token);

                Assert.Equal(before, await FilterNamesAsync(cube));
            });
        }

        #region Helpers

        /// <summary>
        /// Runs the test with the applications, users and group it uses cleaned away before it and after it, and without hiding why the test
        /// failed when the clean up after it fails as well.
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
        /// Asserts that the action is refused by the server: it throws an exception of the library, whose message has the server's refusal
        /// after it, which is HTTP 400, and the part of it that the given text names.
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
        /// Returns the rows as the access and the member specification of each, in order, which are the same for the same rows however
        /// the server gives them.
        /// </summary>
        /// <param name="rows">The rows.</param>
        private static string[] Describe( IEnumerable<EssFilterRow> rows ) =>
            rows.Select(row => $"{row.Access}|{row.MemberSpecification}").Order(StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Returns the names of the filters of the cube, in order.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<string[]> FilterNamesAsync( IEssCube cube ) =>
            (await cube.GetFiltersAsync(Token)).Select(filter => filter.Name).Order(StringComparer.Ordinal).ToArray();

        /// <summary>
        /// Returns the IDs and kinds of the permissions on the filter, in order.
        /// </summary>
        /// <param name="filter">The filter.</param>
        private static async Task<(string Id, EssPermissionType Type)[]> PermissionsAsync( IEssFilter filter ) =>
            (await filter.GetPermissionsAsync(Token)).Select(permission => (permission.Name, permission.PermissionType)).Order().ToArray();

        /// <summary>
        /// Creates the application that holds a copy of Sample.Basic, and returns the copy. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfSampleBasicAsync( IEssServer server )
        {
            var application = await server.CreateApplicationAsync(BlockApplication, @"Placeholder", cancellationToken: Token);
            var sample      = await server.GetApplicationAsync(@"Sample", Token).GetCubeAsync(@"Basic", Token);

            // The server refuses to copy a cube while another user is connected to it, which another test of the library or a person at the
            // server may be, for as long as they are. It is asked again after a pause, and a refusal for any other reason is not.
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    await sample.CopyAsync(CopyName, BlockApplication, Token);

                    return await application.GetCubeAsync(CopyName, Token);
                }
                catch ( Exception exception ) when ( attempt < 6 && exception.Message.Contains("other users are connected", StringComparison.OrdinalIgnoreCase) )
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), Token);
                }
            }
        }

        /// <summary>
        /// Copies the application ASOSamp, whose cube Basic is an aggregate storage cube that has members, and returns the copy's cube. An
        /// aggregate storage application has one cube, so the copy is of the whole application. ASOSamp is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyOfAsoSampAsync( IEssServer server )
        {
            await (await server.GetApplicationAsync(@"ASOSamp", Token)).CopyAsync(AggregateApplication, Token);

            return await server.GetApplicationAsync(AggregateApplication, Token).GetCubeAsync(@"Basic", Token);
        }

        /// <summary>
        /// Deletes the applications, the users and the group of these tests, if the server has them, which it does when a failed run left
        /// them. The users and the group are deleted by their IDs, as a search does not find one that a failed request left half made. The
        /// server's directory service fails for a minute or so now and then after a burst of user requests, so a deletion that fails is
        /// tried again after a pause, and one that still fails fails the test, so that it is noticed.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            var applications = new[] { BlockApplication, AggregateApplication };

            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    foreach ( var name in applications )
                    {
                        if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == name) is { } application )
                            await application.DeleteAsync(CancellationToken.None);
                    }

                    // A user or a group the server does not have is not one to delete, and one it could not delete is a failure, which is tried again.
                    foreach ( var result in (await server.DeleteUsersAsync(Users, CancellationToken.None)).Concat(await server.DeleteGroupsAsync(new[] { Group }, CancellationToken.None)) )
                    {
                        if ( !result.Succeeded && result.Message?.Contains("does not exist", StringComparison.OrdinalIgnoreCase) is not true )
                            throw new InvalidOperationException($"{result.Id} was not deleted: {result.Message}");
                    }

                    // The server's list of applications is empty while its directory service fails, so the applications are looked for again,
                    // to be sure that they are gone.
                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).Any(candidate => applications.Contains(candidate.Name)) )
                        throw new InvalidOperationException("An application of the test is still listed.");

                    return;
                }
                catch when ( attempt < 6 )
                {
                    await Task.Delay(TimeSpan.FromSeconds(20), CancellationToken.None);
                }
            }
        }

        #endregion
    }
}
