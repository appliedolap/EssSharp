using System;
using System.Collections.Generic;
using System.Globalization;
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
    [CollectionDefinition(nameof(SavedLayoutTests), DisableParallelization = true), CollectionPriority(28)]
    public class SavedLayoutTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// What the grid layouts that are saved in a cube do against Essbase: how they are saved, read, listed, changed, marked as a default, run and deleted, which names the
    /// server takes and refuses, how it treats the case of a name, what a change keeps of a layout, what a layout holds of a grid, and what a cube that is stopped, copied or
    /// deleted does with them. The tests work in two applications that they create themselves, one with a copy of Sample.Basic, which Sample.Basic is only read for, and
    /// delete both at the end (and at the start, should a failed run have left them), so nothing the server holds is changed.
    /// </summary>
    [Collection(nameof(SavedLayoutTests)), Trait("type", "execute")]
    public class SavedLayoutTests : IntegrationTestBase
    {
        private readonly ITestOutputHelper _output;

        /// <summary />
        /// <param name="output" />
        public SavedLayoutTests( ITestOutputHelper output ) : base(output) => _output = output;

        private const string ApplicationName  = @"esssharp_sl_a";
        private const string OtherApplication = @"esssharp_sl_b";
        private const string CopyName         = @"BasicCopy";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        /// <summary>
        /// The user who runs the tests, as the layouts of the tests have it for their user.
        /// </summary>
        private string AdminName => GetEssConnection().Username;

        [Fact(DisplayName = @"SavedLayoutTests - 01 - Essbase_Cube_SavesReadsListsAndDeletesLayouts_KeepsWhatTheyHold_AndRefusesWhatTheServerDoesNotTake"), Priority(01)]
        public async Task Essbase_Cube_SavesReadsListsAndDeletesLayouts_KeepsWhatTheyHold_AndRefusesWhatTheServerDoesNotTake()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);
                var grid = await cube.GetDefaultGridAsync(cancellationToken: Token);

                Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));

                // A layout is a name for a grid. The server stamps it with the user who saved it, and has no mark on it.
                var made = await cube.CreateSavedLayoutAsync("esssharp_sl_1", grid, new EssSavedLayoutOptions { Description = "The first\r\nlayout" }, Token);

                Assert.Equal("esssharp_sl_1", made.Name);
                Assert.Equal(EssType.SavedLayout, made.Type);
                Assert.Same(cube, made.Cube);
                Assert.Equal(AdminName, made.User, ignoreCase: true);
                Assert.Equal("The first\r\nlayout", made.Description);
                Assert.False(made.IsUserDefault);
                Assert.False(made.IsCubeDefault);
                Assert.Equal(grid.Alias, made.Alias);

                // It says where the dimensions of the grid sit: Year runs down the side, Measures across the top, and the others are in the point of view.
                Assert.Equal(grid.Dimensions.Select(dimension => dimension.Name), made.Dimensions.Select(dimension => dimension.Name));
                Assert.Equal(new[] { ("Year", EssSavedLayoutAxis.Row, 0), ("Measures", EssSavedLayoutAxis.Column, 0), ("Product", EssSavedLayoutAxis.Pov, 0), ("Market", EssSavedLayoutAxis.Pov, 1), ("Scenario", EssSavedLayoutAxis.Pov, 2) },
                    made.Dimensions.Select(dimension => (dimension.Name, dimension.Axis, dimension.Position)));

                var got = await cube.GetSavedLayoutAsync("esssharp_sl_1", cancellationToken: Token);

                Assert.Equal(made.User, got.User);
                Assert.Equal("The first\r\nlayout", got.Description);
                Assert.Equal(made.Dimensions.Select(dimension => (dimension.Name, dimension.Axis, dimension.Position)), got.Dimensions.Select(dimension => (dimension.Name, dimension.Axis, dimension.Position)));
                Assert.Equal(made.Data.Values, got.Data.Values);

                // The server matches the name of a layout exactly, and has no layout that is not there, whoever's it is asked for.
                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("ESSSHARP_SL_1", cancellationToken: Token));
                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("esssharp_sl_missing", cancellationToken: Token));
                await RefusedAsync("No layout exists", () => cube.GetSavedLayoutAsync("esssharp_sl_1", "esssharp_sl_nobody", Token));
                await Assert.ThrowsAsync<ArgumentException>(() => cube.GetSavedLayoutAsync(" ", cancellationToken: Token));

                // A name is the name of one layout of a user, so a layout is not saved twice. The server's refusal is a message of its database, which is as it is.
                await RefusedAsync(null, () => cube.CreateSavedLayoutAsync("esssharp_sl_1", grid, cancellationToken: Token));

                var second = await cube.CreateSavedLayoutAsync("esssharp_sl_2", grid, cancellationToken: Token);

                Assert.Null(second.Description);

                // The layouts are listed with their names, their users and their marks, and without what they hold, which a read of each of them gives. The server does not list
                // them in the order of their names.
                var listed = await cube.GetSavedLayoutsAsync(cancellationToken: Token);

                Assert.Equal(new[] { "esssharp_sl_1", "esssharp_sl_2" }, listed.Select(layout => layout.Name).Order(StringComparer.Ordinal));
                Assert.All(listed, layout => Assert.Same(cube, layout.Cube));
                Assert.All(listed, layout => Assert.Equal(AdminName, layout.User, ignoreCase: true));
                Assert.All(listed, layout => Assert.Null(layout.Description));
                Assert.All(listed, layout => Assert.Null(layout.Dimensions));
                Assert.All(listed, layout => Assert.Null(layout.Data));

                var first = listed.Single(layout => layout.Name == "esssharp_sl_1");

                await first.GetDetailsAsync(Token);

                Assert.Equal("The first\r\nlayout", first.Description);
                Assert.Equal(5, first.Dimensions.Count);
                Assert.Equal(made.Data.Values, first.Data.Values);

                var detailed = await cube.GetSavedLayoutsAsync(getDetails: true, Token);

                Assert.Equal(new[] { "esssharp_sl_1", "esssharp_sl_2" }, detailed.Select(layout => layout.Name).Order(StringComparer.Ordinal));
                Assert.All(detailed, layout => Assert.NotNull(layout.Data));
                Assert.Equal("The first\r\nlayout", detailed.Single(layout => layout.Name == "esssharp_sl_1").Description);

                // A layout is deleted by its name, once. The server refuses a layout that is not there, which it does not for an MDX report.
                await made.DeleteAsync(Token);

                Assert.Equal(new[] { "esssharp_sl_2" }, (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Select(layout => layout.Name));

                await RefusedAsync("No layout exists", () => made.DeleteAsync(Token));
                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("esssharp_sl_1", cancellationToken: Token));

                await second.DeleteAsync(Token);

                Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 02 - Essbase_Layout_HoldsTheCellsOfAGrid_AsTheServerConvertsAGrid"), Priority(02)]
        public async Task Essbase_Layout_HoldsTheCellsOfAGrid_AsTheServerConvertsAGrid()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);

                // The grid is a grid of Sales for the first quarter, which is neither its default nor one that has its cells as the server lays them out.
                var grid = await QuartersGridAsync(cube);
                var made = await cube.CreateSavedLayoutAsync("esssharp_sl_cells", grid, cancellationToken: Token);
                var read = await cube.GetSavedLayoutAsync("esssharp_sl_cells", cancellationToken: Token);

                // What the library cuts a grid into for a layout is what the server cuts it into for the layout of the grid that it answers on its own.
                var converted = await grid.GetGridLayoutAsync(Token);

                Assert.Equal(converted.Alias, read.Alias);
                Assert.Equal(converted.Data.Values, read.Data.Values);
                Assert.Equal(converted.Data.Types, read.Data.Types);
                Assert.Equal(converted.Data.Statuses, read.Data.Statuses);
                Assert.Equal(converted.Data.Texts, read.Data.Texts);
                Assert.Equal(converted.Data.EnumIds, read.Data.EnumIds);
                Assert.Equal(converted.Data.DataFormats, read.Data.DataFormats);
                Assert.Equal(converted.Data.Filters, read.Data.Filters);

                Assert.Equal(converted.Data.Values, made.Data.Values);

                // The members of the grid are the cells of the layout.
                Assert.Equal("Sales", read.Data.Values[1][1]);
                Assert.Equal("Qtr1", read.Data.Values[2][0]);
                Assert.Equal(3, read.Data.Values.Count);
                Assert.All(read.Data.Values, row => Assert.Equal(4, row.Count));

                // A grid that is not a grid of cells has nothing to save, and the library refuses it without asking the server.
                var empty = cube.GetGrid();

                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync("esssharp_sl_nothing", empty, cancellationToken: Token));
                await Assert.ThrowsAsync<ArgumentNullException>(() => cube.CreateSavedLayoutAsync("esssharp_sl_nothing", null, cancellationToken: Token));

                Assert.Single(await cube.GetSavedLayoutsAsync(cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 03 - Essbase_Layout_Names_AreKeptAsTheyAre_AreMatchedByCase_AndAreRefusedWhenTheyHoldWhatTheServerDoesNotTake"), Priority(03)]
        public async Task Essbase_Layout_Names_AreKeptAsTheyAre_AreMatchedByCase_AndAreRefusedWhenTheyHoldWhatTheServerDoesNotTake()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);
                var grid = await cube.GetDefaultGridAsync(cancellationToken: Token);

                // The server takes letters, digits and a few marks, with the spaces at the ends of a name. It keeps the name as it is given, and reads it by that name, which is
                // escaped as a part of a path.
                var accepted = new[] { "Ünïcödé-x", "café", "100%#&-x", " padded ", "%41", new string('n', 255) };

                foreach ( var name in accepted )
                {
                    var made = await cube.CreateSavedLayoutAsync(name, grid, cancellationToken: Token);
                    var got  = await cube.GetSavedLayoutAsync(name, cancellationToken: Token);

                    Assert.Equal(name, made.Name);
                    Assert.Equal(name, got.Name);
                    Assert.Equal(name.Length, got.Name.Length);
                    Assert.NotEmpty((await got.GetGridAsync(Token)).Slice.Data.Ranges);
                }

                Assert.Equal(accepted.Order(StringComparer.Ordinal), (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Select(layout => layout.Name).Order(StringComparer.Ordinal));

                // A name with its spaces is not a name without them.
                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("padded", cancellationToken: Token));
                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("A", cancellationToken: Token));

                foreach ( var layout in await cube.GetSavedLayoutsAsync(cancellationToken: Token) )
                    await layout.DeleteAsync(Token);

                Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));

                // The server matches a name by its case, so two layouts differ by it, and one is not read, run, changed, marked or deleted by the name of the other.
                var lower = await cube.CreateSavedLayoutAsync("esssharp_sl_case", grid, new EssSavedLayoutOptions { Description = "lower" }, Token);
                var upper = await cube.CreateSavedLayoutAsync("ESSSHARP_SL_CASE", grid, new EssSavedLayoutOptions { Description = "upper" }, Token);

                Assert.Equal("lower", (await cube.GetSavedLayoutAsync("esssharp_sl_case", cancellationToken: Token)).Description);
                Assert.Equal("upper", (await cube.GetSavedLayoutAsync("ESSSHARP_SL_CASE", cancellationToken: Token)).Description);
                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("Esssharp_Sl_Case", cancellationToken: Token));

                await upper.DeleteAsync(Token);

                Assert.Equal("lower", (await cube.GetSavedLayoutAsync("esssharp_sl_case", cancellationToken: Token)).Description);

                await lower.DeleteAsync(Token);

                // The server keeps the names in a store of single bytes, which has the letters of the western alphabets and not those of others. It takes a name of such letters,
                // and keeps it with a question mark for each, so the layout that it answers with is not one that it has under that name, which is read, run, changed, marked and
                // deleted by the name with the question marks, and two names of such letters that are as long as each other are one name to it.
                var kept = await cube.CreateSavedLayoutAsync("名前", grid, new EssSavedLayoutOptions { Description = "Kept as ??" }, Token);

                Assert.Equal("名前", kept.Name);
                Assert.Equal(new[] { "??" }, (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Select(layout => layout.Name));

                await RefusedAsync("No layout exists with this name", () => cube.GetSavedLayoutAsync("名前", cancellationToken: Token));
                await RefusedAsync("No layout exists", () => kept.DeleteAsync(Token));
                await RefusedAsync(null, () => cube.CreateSavedLayoutAsync("前名", grid, cancellationToken: Token));

                var stored = await cube.GetSavedLayoutAsync("??", cancellationToken: Token);

                Assert.Equal("Kept as ??", stored.Description);

                await stored.DeleteAsync(Token);

                Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));

                // A name with a space between its characters, or with one of the marks that a name of a path or a query would hold, is refused, as are names of one or two points
                // and one of 256 characters. A name that is blank is refused by the library, which has nothing to ask the server for it.
                var refused = new[] { "a b", "a.b", "a/b", "a?b", "a;b", "a:b", "a*b", "a<b", "a\\b", "a\"b", "a'b", "a+b", "a,b", "a=b", "a[b", "a]b", ".", "..", new string('n', 256) };

                foreach ( var name in refused )
                    await RefusedAsync("Invalid layout name", () => cube.CreateSavedLayoutAsync(name, grid, cancellationToken: Token));

                foreach ( var name in new[] { null, "", " ", "\t" } )
                    await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync(name, grid, cancellationToken: Token));

                Assert.Empty(await cube.GetSavedLayoutsAsync(cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 04 - Essbase_Layout_Update_ReplacesTheWholeLayoutAndClearsItsMarks_WhichAreMadeOneAtATimeForAUserAndForTheCube"), Priority(04)]
        public async Task Essbase_Layout_Update_ReplacesTheWholeLayoutAndClearsItsMarks_WhichAreMadeOneAtATimeForAUserAndForTheCube()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);
                var grid = await cube.GetDefaultGridAsync(cancellationToken: Token);

                var a = await cube.CreateSavedLayoutAsync("esssharp_sl_a", grid, new EssSavedLayoutOptions { Description = "A" }, Token);
                var b = await cube.CreateSavedLayoutAsync("esssharp_sl_b", grid, new EssSavedLayoutOptions { Description = "B" }, Token);

                Assert.Equal("esssharp_sl_a:, esssharp_sl_b:", await MarksAsync(cube));

                // A layout is the default of its user, or of the cube, once marked. The answer is the layout with its marks, and the others are as they were.
                await a.MarkAsUserDefaultAsync(Token);

                Assert.True(a.IsUserDefault);
                Assert.False(a.IsCubeDefault);
                Assert.Equal("esssharp_sl_a:U, esssharp_sl_b:", await MarksAsync(cube));

                await a.MarkAsCubeDefaultAsync(Token);

                Assert.True(a.IsUserDefault);
                Assert.True(a.IsCubeDefault);
                Assert.Equal("esssharp_sl_a:UD, esssharp_sl_b:", await MarksAsync(cube));

                // A user has one default layout, and a cube has one, so a mark moves from the layout that had it to the one that is marked, and the other mark stays where it is.
                await b.MarkAsUserDefaultAsync(Token);

                Assert.Equal("esssharp_sl_a:D, esssharp_sl_b:U", await MarksAsync(cube));

                await b.MarkAsCubeDefaultAsync(Token);

                Assert.Equal("esssharp_sl_a:, esssharp_sl_b:UD", await MarksAsync(cube));

                // A change replaces what the layout holds of a grid, its description and its preferences, and the server clears its marks, which a mark cannot take away.
                var quarters = await QuartersGridAsync(cube);

                await b.UpdateAsync(quarters, new EssSavedLayoutOptions { Description = "Changed", Preferences = new EssGridPreferences { Indentation = IndentationType.NONE, MissingText = "none" } }, Token);

                Assert.Equal("esssharp_sl_b", b.Name);
                Assert.Equal("Changed", b.Description);
                Assert.False(b.IsUserDefault);
                Assert.False(b.IsCubeDefault);
                Assert.Equal("Sales", b.Data.Values[1][1]);
                Assert.Equal("esssharp_sl_a:, esssharp_sl_b:", await MarksAsync(cube));

                var read = await cube.GetSavedLayoutAsync("esssharp_sl_b", cancellationToken: Token);

                Assert.Equal("Changed", read.Description);
                Assert.Equal("Sales", read.Data.Values[1][1]);
                Assert.Equal("Qtr1", read.Data.Values[2][0]);
                Assert.Equal(IndentationType.NONE, read.Preferences.Indentation);
                Assert.Equal("none", read.Preferences.MissingText);

                // A change with no options leaves the layout with none of a description and the preferences, as a save with none does.
                await b.UpdateAsync(grid, cancellationToken: Token);

                read = await cube.GetSavedLayoutAsync("esssharp_sl_b", cancellationToken: Token);

                Assert.Null(read.Description);
                Assert.Null(read.Preferences);
                Assert.Equal("Measures", read.Data.Values[1][1]);

                // A change that is not for a layout that is there, is refused, as is a mark.
                await a.DeleteAsync(Token);

                await RefusedAsync("No layout exists", () => a.UpdateAsync(grid, cancellationToken: Token));
                await RefusedAsync("No layout exists", () => a.MarkAsUserDefaultAsync(Token));
                await RefusedAsync("No layout exists", () => a.MarkAsCubeDefaultAsync(Token));
                await RefusedAsync("No layout exists", () => a.GetDetailsAsync(Token));
                await RefusedAsync("No layout exists", () => a.GetGridAsync(Token));

                // A layout that was marked is not left with its mark when it is deleted.
                await b.MarkAsUserDefaultAsync(Token);
                await b.MarkAsCubeDefaultAsync(Token);
                await b.DeleteAsync(Token);

                var c = await cube.CreateSavedLayoutAsync("esssharp_sl_c", grid, cancellationToken: Token);

                Assert.Equal("esssharp_sl_c:", await MarksAsync(cube));

                await c.DeleteAsync(Token);
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 05 - Essbase_Layout_Preferences_AreKeptAsTheyAreGiven_AndTheOnesALayoutDoesNotHoldAreAsANewSetHas"), Priority(05)]
        public async Task Essbase_Layout_Preferences_AreKeptAsTheyAreGiven_AndTheOnesALayoutDoesNotHoldAreAsANewSetHas()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);
                var grid = await cube.GetDefaultGridAsync(cancellationToken: Token);

                var preferences = new EssGridPreferences
                {
                    Indentation             = IndentationType.TOTALS,
                    RowSupression           = new EssGridPreferencesAxisSuppression { Missing = true, Zero = true, NoAccess = true },
                    ColumnSupression        = new EssGridPreferencesAxisSuppression { Derived = true, EmptyBlocks = true, Error = true, Invalid = true, UnderScore = true },
                    CellText                = false,
                    ZoomIn                  = new EssGridPreferencesZoomIn { Ancestor = ZoomInAncestor.BOTTOM, Mode = ZoomInMode.DESCENDENTS },
                    Navigate                = false,
                    IncludeSelection        = false,
                    RepeatMemberLabels      = false,
                    WithinSelectedGroup     = true,
                    RemoveUnSelectedGroup   = true,
                    IncludeDescriptionLabel = true,
                    MissingText             = "--",
                    NoAccessText            = "NA",
                    MaxRows                 = 1234,
                    FormulaRetention        = new EssGridPreferencesFormulaRetention { Comments = true, Zoom = true, Focus = true, Retrieve = true, Fill = true }
                };

                await cube.CreateSavedLayoutAsync("esssharp_sl_prefs", grid, new EssSavedLayoutOptions { Preferences = preferences }, Token);

                var read = (await cube.GetSavedLayoutAsync("esssharp_sl_prefs", cancellationToken: Token)).Preferences;

                Assert.Equal(IndentationType.TOTALS, read.Indentation);
                Assert.True(read.RowSupression.Missing);
                Assert.True(read.RowSupression.Zero);
                Assert.True(read.RowSupression.NoAccess);
                Assert.False(read.RowSupression.Derived);
                Assert.False(read.RowSupression.Error);
                Assert.True(read.ColumnSupression.Derived);
                Assert.True(read.ColumnSupression.EmptyBlocks);
                Assert.True(read.ColumnSupression.Error);
                Assert.True(read.ColumnSupression.Invalid);
                Assert.True(read.ColumnSupression.UnderScore);
                Assert.False(read.ColumnSupression.Missing);
                Assert.False(read.CellText);
                Assert.Equal(ZoomInAncestor.BOTTOM, read.ZoomIn.Ancestor);
                Assert.Equal(ZoomInMode.DESCENDENTS, read.ZoomIn.Mode);
                Assert.False(read.Navigate);
                Assert.False(read.IncludeSelection);
                Assert.False(read.RepeatMemberLabels);
                Assert.True(read.WithinSelectedGroup);
                Assert.True(read.RemoveUnSelectedGroup);
                Assert.True(read.IncludeDescriptionLabel);
                Assert.Equal("--", read.MissingText);
                Assert.Equal("NA", read.NoAccessText);
                Assert.Equal(1234, read.MaxRows);
                Assert.True(read.FormulaRetention.Comments);
                Assert.True(read.FormulaRetention.Zoom);
                Assert.True(read.FormulaRetention.Focus);
                Assert.True(read.FormulaRetention.Retrieve);
                Assert.True(read.FormulaRetention.Fill);

                // A layout has no place for some of the preferences of a grid, which are as a new set of preferences has them when it is read.
                var fresh = new EssGridPreferences();

                Assert.Equal(fresh.MaxColumns, read.MaxColumns);
                Assert.Equal(fresh.SendBlanksAsMissing, read.SendBlanksAsMissing);
                Assert.Equal(fresh.SmartViewParity, read.SmartViewParity);
                Assert.Equal(fresh.TrackDataChanges, read.TrackDataChanges);
                Assert.Equal(fresh.LatestMemberName, read.LatestMemberName);

                // Each kind of indentation, ancestor and mode that the server takes is read as it was saved.
                foreach ( var indentation in new[] { IndentationType.NONE, IndentationType.SUBITEMS, IndentationType.TOTALS } )
                {
                    foreach ( var (ancestor, mode) in new[] { (ZoomInAncestor.TOP, ZoomInMode.CHILDREN), (ZoomInAncestor.BOTTOM, ZoomInMode.BASE), (ZoomInAncestor.TOP, ZoomInMode.DESCENDENTS) } )
                    {
                        var layout = await cube.GetSavedLayoutAsync("esssharp_sl_prefs", cancellationToken: Token);

                        await layout.UpdateAsync(grid, new EssSavedLayoutOptions { Preferences = new EssGridPreferences { Indentation = indentation, ZoomIn = new EssGridPreferencesZoomIn { Ancestor = ancestor, Mode = mode } } }, Token);

                        var saved = (await cube.GetSavedLayoutAsync("esssharp_sl_prefs", cancellationToken: Token)).Preferences;

                        Assert.Equal(indentation, saved.Indentation);
                        Assert.Equal(ancestor, saved.ZoomIn.Ancestor);
                        Assert.Equal(mode, saved.ZoomIn.Mode);
                    }
                }
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 06 - Essbase_Layout_RunsByItsName_FromTheCellsItHolds_AndFailsWithTheServersMessage"), Priority(06)]
        public async Task Essbase_Layout_RunsByItsName_FromTheCellsItHolds_AndFailsWithTheServersMessage()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);

                // A layout is run as the grid it was made from is retrieved, with the members of its cells.
                var grid   = await QuartersGridAsync(cube);
                var layout = await cube.CreateSavedLayoutAsync("esssharp_sl_run", grid, cancellationToken: Token);
                var run    = await layout.GetGridAsync(Token);

                await grid.RefreshAsync(Token);

                Assert.Same(cube, run.Cube);
                Assert.Equal(grid.Slice.Rows, run.Slice.Rows);
                Assert.Equal(grid.Slice.Columns, run.Slice.Columns);

                var datum = run.Slice.Data.Ranges[0].Values[9];

                Assert.True(double.TryParse(datum, NumberStyles.Float, CultureInfo.InvariantCulture, out _), $@"The cell holds ""{datum}"", not a number.");
                Assert.Equal(grid.Slice.Data.Ranges[0].Values[9], datum);
                Assert.Equal("Sales", run.Slice.Data.Ranges[0].Values[5]);
                Assert.Equal("Qtr1", run.Slice.Data.Ranges[0].Values[8]);

                // The run does not change the layout, and what it runs from is its cells: what the layout says of its dimensions does not make another grid.
                var again = await layout.GetGridAsync(Token);

                Assert.Equal(datum, again.Slice.Data.Ranges[0].Values[9]);

                var bare = await QuartersGridAsync(cube);

                bare.Dimensions = new List<EssGridDimension>();

                var withoutDimensions = await cube.CreateSavedLayoutAsync("esssharp_sl_bare", bare, cancellationToken: Token);

                Assert.Empty(withoutDimensions.Dimensions);
                Assert.Equal(datum, (await withoutDimensions.GetGridAsync(Token)).Slice.Data.Ranges[0].Values[9]);

                // A layout that holds a member that the cube does not have is saved, and the server refuses to run it, with the name of the member.
                var unknown = await QuartersGridAsync(cube);
                var slice   = unknown.Slice;

                slice.Data.Ranges[0].Values[8] = "Qtr9";
                unknown.Slice = slice;

                var broken = await cube.CreateSavedLayoutAsync("esssharp_sl_unknown", unknown, cancellationToken: Token);

                await RefusedAsync("Input Grid contains unknown Members : Qtr9", () => broken.GetGridAsync(Token));
                Assert.Equal("Qtr9", (await cube.GetSavedLayoutAsync("esssharp_sl_unknown", cancellationToken: Token)).Data.Values[2][0]);

                // A layout that is not there is refused, with the server's message.
                await layout.DeleteAsync(Token);
                await RefusedAsync("No layout exists", () => layout.GetGridAsync(Token));
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 07 - Essbase_Layouts_OfAStoppedCube_AreSavedChangedMarkedAndDeleted_AndRunningOneStartsTheCube"), Priority(07)]
        public async Task Essbase_Layouts_OfAStoppedCube_AreSavedChangedMarkedAndDeleted_AndRunningOneStartsTheCube()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube     = await CreateCopyAsync(server);
                var grid     = await QuartersGridAsync(cube);
                var existing = await cube.CreateSavedLayoutAsync("esssharp_sl_1", grid, cancellationToken: Token);

                await cube.StopAsync(Token);

                Assert.Equal(EssApplicationStatus.Stopped, await CubeStatusAsync(server));

                // The server keeps the layouts in a store of its own, so a cube does not have to be running for any of its requests, which do not start it.
                var made = await cube.CreateSavedLayoutAsync("esssharp_sl_2", grid, new EssSavedLayoutOptions { Description = "Made while stopped" }, Token);

                Assert.Equal("Made while stopped", (await cube.GetSavedLayoutAsync("esssharp_sl_2", cancellationToken: Token)).Description);
                Assert.Equal(2, (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Count);

                await made.UpdateAsync(grid, new EssSavedLayoutOptions { Description = "Changed while stopped" }, Token);
                await made.MarkAsUserDefaultAsync(Token);
                await made.MarkAsCubeDefaultAsync(Token);
                await existing.DeleteAsync(Token);

                Assert.Equal("esssharp_sl_2:UD", await MarksAsync(cube));
                Assert.Equal("Changed while stopped", (await cube.GetSavedLayoutAsync("esssharp_sl_2", cancellationToken: Token)).Description);
                Assert.Equal(EssApplicationStatus.Stopped, await CubeStatusAsync(server));

                // Running a layout starts the cube, and gives the values of the layout.
                var run = await made.GetGridAsync(Token);

                Assert.True(double.TryParse(run.Slice.Data.Ranges[0].Values[9], NumberStyles.Float, CultureInfo.InvariantCulture, out _));
                Assert.Equal(EssApplicationStatus.Started, await CubeStatusAsync(server));
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 08 - Essbase_Layouts_AreCopiedWithTheirCube_AreDeletedWithTheirApplication_AndAreNotLeftForANewApplicationOfTheSameName"), Priority(08)]
        public async Task Essbase_Layouts_AreCopiedWithTheirCube_AreDeletedWithTheirApplication_AndAreNotLeftForANewApplicationOfTheSameName()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);
                var grid = await cube.GetDefaultGridAsync(cancellationToken: Token);

                var one = await cube.CreateSavedLayoutAsync("esssharp_sl_1", grid, new EssSavedLayoutOptions { Description = "One" }, Token);

                await cube.CreateSavedLayoutAsync("esssharp_sl_2", grid, cancellationToken: Token);
                await one.MarkAsUserDefaultAsync(Token);

                // A cube is copied while no user is connected to it, which the grid that was retrieved for the layouts has made. A cube that is stopped has the layouts that it
                // had, and its copy has them.
                await cube.StopAsync(Token);

                // A copy of a cube has the layouts of the cube, with their marks, which the server copies after it has answered the request for the copy.
                await cube.CopyAsync("BasicCopyTwo", cancellationToken: Token);

                var copy = await (await server.GetApplicationAsync(ApplicationName, Token)).GetCubeAsync("BasicCopyTwo", Token);

                Assert.Equal("esssharp_sl_1:U, esssharp_sl_2:", await MarksAsync(cube));
                Assert.Equal("esssharp_sl_1:U, esssharp_sl_2:", await MarksOfCopyAsync(copy, "esssharp_sl_1:U, esssharp_sl_2:"));
                Assert.Equal("One", (await copy.GetSavedLayoutAsync("esssharp_sl_1", cancellationToken: Token)).Description);

                // A layout of the copy is its own, so a change of one does not change the other.
                await (await copy.GetSavedLayoutAsync("esssharp_sl_2", cancellationToken: Token)).DeleteAsync(Token);

                Assert.Equal(2, (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).Count);
                Assert.Single(await copy.GetSavedLayoutsAsync(cancellationToken: Token));

                // A copy into another application has them too.
                var application = await server.CreateApplicationAsync(OtherApplication, CopyName, cancellationToken: Token);

                await copy.CopyAsync("Moved", OtherApplication, Token);

                var moved = await application.GetCubeAsync("Moved", Token);

                Assert.Equal("esssharp_sl_1:U", await MarksOfCopyAsync(moved, "esssharp_sl_1:U"));

                // The layouts go with their cube, so a cube that is made again under its name has none of them.
                await copy.DeleteAsync(Token);

                var sample = await server.GetApplicationAsync(@"Sample", Token).GetCubeAsync(@"Basic", Token);

                await sample.CopyAsync("BasicCopyTwo", ApplicationName, Token);

                Assert.Empty(await (await (await server.GetApplicationAsync(ApplicationName, Token)).GetCubeAsync("BasicCopyTwo", Token)).GetSavedLayoutsAsync(cancellationToken: Token));

                // The layouts go with the application, so the application that is made again has none, and the server does not keep them for a name.
                var other = await application.GetCubeAsync(CopyName, Token);

                // The cube of the application has an empty outline, which has no grid, so the layout is made of the grid of the copy. The server does not run it, and keeps it.
                await other.CreateSavedLayoutAsync("esssharp_sl_1", grid, cancellationToken: Token);

                Assert.Single(await other.GetSavedLayoutsAsync(cancellationToken: Token));

                await application.DeleteAsync(Token);

                var again = await (await server.CreateApplicationAsync(OtherApplication, CopyName, cancellationToken: Token)).GetCubeAsync(CopyName, Token);

                Assert.Empty(await again.GetSavedLayoutsAsync(cancellationToken: Token));
                await RefusedAsync("No layout exists with this name", () => again.GetSavedLayoutAsync("esssharp_sl_1", cancellationToken: Token));
            });
        }

        [Fact(DisplayName = @"SavedLayoutTests - 09 - Essbase_Layout_OfAGridThatWasChangedOrBuiltByHand_RunsToWhatARefreshOfItGives_AndItsPreferencesAreAppliedByTheGrid"), Priority(09)]
        public async Task Essbase_Layout_OfAGridThatWasChangedOrBuiltByHand_RunsToWhatARefreshOfItGives_AndItsPreferencesAreAppliedByTheGrid()
        {
            var server = GetEssServer();

            await RunAsync(server, async () =>
            {
                var cube = await CreateCopyAsync(server);

                // A member that is written into a blank cell of a grid that is not refreshed is in a cell that is typed as blank still.
                var edited = await cube.GetDefaultGridAsync(cancellationToken: Token);
                var slice  = edited.Slice;

                Assert.Equal("Measures", slice.Data.Ranges[0].Values[5]);
                Assert.Equal("7", slice.Data.Ranges[0].Types[6]);

                slice.Data.Ranges[0].Values[5] = "Sales";
                slice.Data.Ranges[0].Values[6] = "Profit";
                edited.Slice = slice;

                await AssertRunsAsRefreshedAsync(cube, "esssharp_sl_edited", edited, "Sales", "Profit", "Year");

                // A grid that is built by hand has no types, can hold nulls, and can hold text where the data is.
                var built = cube.GetGrid();

                built.Slice = new EssGridSlice { Columns = 3, Rows = 3 };
                built.Slice.Data.Ranges.Add(new EssGridRange { Start = 0, End = 8, Values = new List<string> { null, "Sales", "Profit", "Qtr1", null, null, "Qtr2", "a note", null } });

                await AssertRunsAsRefreshedAsync(cube, "esssharp_sl_built", built, "Sales", "Profit", "Qtr1", "Qtr2");

                // Text in a cell that the grid types as data is not a member, though it is in the first cell of the data, and a comment is not one wherever it is.
                var noted = await cube.GetDefaultGridAsync(cancellationToken: Token);
                var marks = noted.Slice;

                Assert.Equal("2", marks.Data.Ranges[0].Types[9]);

                marks.Data.Ranges[0].Values[0] = "a title";
                marks.Data.Ranges[0].Types[0]  = "3";
                marks.Data.Ranges[0].Values[9] = "Approved";
                noted.Slice = marks;

                var plain = await cube.GetDefaultGridAsync(cancellationToken: Token);
                var held  = await cube.CreateSavedLayoutAsync("esssharp_sl_noted", noted, cancellationToken: Token);

                Assert.Equal(plain.Slice.Data.Ranges[0].Values, (await held.GetGridAsync(Token)).Slice.Data.Ranges[0].Values);

                // The preferences that a layout was saved with are not applied when it is run, and are applied by giving them to the grid.
                var zoomed = await (await cube.GetDefaultGridAsync(cancellationToken: Token)).ZoomAsync(EssGridZoomType.ZOOMIN, new EssGridSelection(2, 0), Token);
                var layout = await cube.CreateSavedLayoutAsync("esssharp_sl_indent", zoomed, new EssSavedLayoutOptions { Preferences = new EssGridPreferences { Indentation = IndentationType.NONE } }, Token);

                bool Indented( IEssGrid grid ) => grid.Slice.Data.Ranges[0].Values.Any(value => value.StartsWith(" ", StringComparison.Ordinal));

                var run = await layout.GetGridAsync(Token);

                Assert.True(Indented(run), "The run of a layout that was saved without indentation has none, so the server applied the layout's preferences.");

                run.Preferences = layout.Preferences;

                await run.RefreshAsync(Token);

                Assert.False(Indented(run));
            });
        }

        #region Helpers

        /// <summary>
        /// Runs the test with the applications it uses cleaned away before it and after it, and without hiding why the test failed when the clean up after it fails as well.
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
        /// Asserts that the action is refused by the server: it throws an exception of the library, whose message has the server's refusal after it, which is HTTP 400, and the
        /// part of it that the given text names, if one is given.
        /// </summary>
        /// <param name="reason">A part of the server's message, or null for any.</param>
        /// <param name="action">The action.</param>
        private async Task RefusedAsync( string reason, Func<Task> action )
        {
            var exception = await Assert.ThrowsAsync<Exception>(action);

            _output.WriteLine(exception.Message);

            Assert.StartsWith("Unable to ", exception.Message);
            Assert.Contains("(BadRequest)", exception.Message);

            if ( reason is not null )
                Assert.Contains(reason, exception.Message, StringComparison.OrdinalIgnoreCase);

            Assert.NotNull(exception.InnerException);
        }

        /// <summary>
        /// Copies Sample.Basic into a new application and returns the copy. The application's own cube, Placeholder, has an empty outline. Sample.Basic is only read.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<IEssCube> CreateCopyAsync( IEssServer server )
        {
            var application = await server.CreateApplicationAsync(ApplicationName, @"Placeholder", cancellationToken: Token);
            var sample      = await server.GetApplicationAsync(@"Sample", Token).GetCubeAsync(@"Basic", Token);

            await sample.CopyAsync(CopyName, ApplicationName, Token);

            return await application.GetCubeAsync(CopyName, Token);
        }

        /// <summary>
        /// Returns the default grid of the cube, as one of Sales for the first quarter, which is retrieved with the members that it was changed to: a layout holds the
        /// members of the cells of a grid.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<IEssGrid> QuartersGridAsync( IEssCube cube )
        {
            var grid  = await cube.GetDefaultGridAsync(cancellationToken: Token);
            var slice = grid.Slice;

            // The grid is of three rows and four columns: the point of view of the cube across the top, the member of its Measures dimension in the second row, the member of its
            // Year dimension at the start of the third, and the cell that these two give after it.
            Assert.Equal(3, slice.Rows);
            Assert.Equal(4, slice.Columns);
            Assert.Equal("Measures", slice.Data.Ranges[0].Values[5]);
            Assert.Equal("Year", slice.Data.Ranges[0].Values[8]);

            slice.Data.Ranges[0].Values[5] = "Sales";
            slice.Data.Ranges[0].Values[8] = "Qtr1";
            grid.Slice = slice;

            return grid;
        }

        /// <summary>
        /// Saves a layout from the grid, and asserts that running it gives the cells that a refresh of the grid gives, with the given members among them.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="name">The name to save the layout by.</param>
        /// <param name="grid">The grid, which is refreshed.</param>
        /// <param name="members">The members that the run is to hold.</param>
        private static async Task AssertRunsAsRefreshedAsync( IEssCube cube, string name, IEssGrid grid, params string[] members )
        {
            var layout = await cube.CreateSavedLayoutAsync(name, grid, cancellationToken: Token);
            var run    = await layout.GetGridAsync(Token);

            await grid.RefreshAsync(Token);

            Assert.Equal(grid.Slice.Data.Ranges[0].Values, run.Slice.Data.Ranges[0].Values);

            foreach ( var member in members )
                Assert.Contains(member, run.Slice.Data.Ranges[0].Values.Select(value => value.Trim()));
        }

        /// <summary>
        /// Returns the marks of the layouts of the cube as a line, by the names of the layouts, with a U for the default of its user and a D for the default of the cube after
        /// each name, as the server lists them.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<string> MarksAsync( IEssCube cube ) =>
            string.Join(", ", (await cube.GetSavedLayoutsAsync(cancellationToken: Token)).OrderBy(layout => layout.Name, StringComparer.Ordinal)
                .Select(layout => $"{layout.Name}:{(layout.IsUserDefault ? "U" : string.Empty)}{(layout.IsCubeDefault ? "D" : string.Empty)}"));

        /// <summary>
        /// Returns the marks of the layouts of a cube that was copied, as <see cref="MarksAsync"/> does, once they are the marks that are expected, or when half a minute has
        /// gone by: the server answers the request for a copy before the layouts are in the copy, which they are in a moment.
        /// </summary>
        /// <param name="copy">The copy.</param>
        /// <param name="expected">The marks that the copy is to have.</param>
        private static async Task<string> MarksOfCopyAsync( IEssCube copy, string expected )
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while ( true )
            {
                var marks = await MarksAsync(copy);

                if ( marks == expected || DateTime.UtcNow > deadline )
                    return marks;

                await Task.Delay(TimeSpan.FromMilliseconds(500), Token);
            }
        }

        /// <summary>
        /// Returns the status of the copy, as the server has it now.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task<EssApplicationStatus> CubeStatusAsync( IEssServer server ) =>
            (await (await server.GetApplicationAsync(ApplicationName, Token)).GetCubeAsync(CopyName, Token)).Status;

        /// <summary>
        /// Deletes the applications of these tests, if the server has them, which it does when a failed run left them. The layouts of a cube go with it.
        /// </summary>
        /// <param name="server">The server.</param>
        private static async Task CleanUpAsync( IEssServer server )
        {
            for ( var attempt = 1; ; attempt++ )
            {
                try
                {
                    foreach ( var name in new[] { ApplicationName, OtherApplication } )
                    {
                        if ( (await server.GetApplicationsAsync(CancellationToken.None)).FirstOrDefault(candidate => candidate.Name == name) is { } application )
                            await application.DeleteAsync(CancellationToken.None);
                    }

                    if ( (await server.GetApplicationsAsync(CancellationToken.None)).Any(candidate => candidate.Name == ApplicationName || candidate.Name == OtherApplication) )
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
