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
    /// Client-side tests of the grid layouts that are saved in a cube, against a loopback stub that answers as the server does: the layout that was saved, changed or
    /// marked for a save, a change and a mark, nothing for a deletion, the layout by the name and the user it is asked for or the layouts in a list, the grid of a
    /// run, and a refusal with the server's message.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class SavedLayoutTests
    {
        private const string _base    = "/essbase/rest/v1";
        private const string _root    = _base + "/applications/Sample";
        private const string _layouts = _root + "/databases/Basic/layouts";
        private const string _run     = _root + "/databases/Basic/grid/layout";

        private const string _refusal = @"{""errorMessage"":""nope"",""errorCode"":1}";

        #region Make

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_PostsTheNameAndTheGridsAliasDimensionsAndCells_AndGivesTheLayoutTheServerAnswers")]
        public async Task CreateSavedLayoutAsync_PostsTheNameAndTheGridsAliasDimensionsAndCells_AndGivesTheLayoutTheServerAnswers()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var layout = await cube.CreateSavedLayoutAsync("Made", Grid(cube), new EssSavedLayoutOptions { Description = "A description" }, TestContext.Current.CancellationToken);

            var post = stub.Requests.Single(request => request.StartsWith("POST "));

            Assert.Equal($"POST {_layouts} HTTP/1.1", RequestLine(post));
            Assert.Contains("Content-Type: application/json", post);

            var body = JObject.Parse(Body(post));

            Assert.Equal(new[] { "header", "spec" }, body.Properties().Select(property => property.Name).Order(StringComparer.Ordinal));

            // The header is the name and nothing else: the server takes the user, and the marks are made by marking.
            Assert.Equal(new[] { "databaseDefault", "name", "session", "userDefault" }, ((JObject)body["header"]).Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("Made", (string)body["header"]["name"]);
            Assert.False((bool)body["header"]["userDefault"]);
            Assert.False((bool)body["header"]["databaseDefault"]);
            Assert.False((bool)body["header"]["session"]);

            var spec = (JObject)body["spec"];

            Assert.Equal(new[] { "description", "grid" }, spec.Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("A description", (string)spec["description"]);
            Assert.Equal("Default", (string)spec["grid"]["alias"]);

            // The cells are in rows of the width of the grid, a kind of detail after another.
            var data = (JObject)spec["grid"]["data"];

            Assert.Equal(new[] { 3, 4 }, new[] { data["values"].Count(), data["values"][0].Count() });
            Assert.Equal(Compact(Rows(ValueCells, 4)), Compact(data["values"]));
            Assert.Equal(Compact(Rows(TypeCells, 4)), Compact(data["types"]));
            Assert.Equal(Compact(Rows(StatusCells, 4)), Compact(data["statuses"]));
            Assert.Equal(Compact(Rows(EnumCells, 4)), Compact(data["enumIds"]));
            Assert.Equal(Compact(Rows(TextCells, 4)), Compact(data["texts"]));
            Assert.Empty(data["dataFormats"]);
            Assert.Empty(data["filters"]);

            // The dimensions say where each one sits, which the grid says by the row or the column that holds its members.
            var dimensions = ((JArray)spec["grid"]["dimensions"]).Select(dimension => ((string)dimension["name"], (string)dimension["axis"], (int?)dimension["position"] ?? 0)).ToList();

            Assert.Equal(new[] { ("Year", "Row", 0), ("Measures", "Column", 0), ("Product", "POV", 0), ("Market", "POV", 1), ("Scenario", "POV", 2) }, dimensions);

            // No preferences were given, so none are saved. No read back follows, as the server answered with the layout that it saved.
            Assert.Null(spec["preferences"]);
            Assert.Equal(stub.Requests.Count - 1, stub.Requests.IndexOf(post));

            Assert.Equal("Made", layout.Name);
            Assert.Equal(EssType.SavedLayout, layout.Type);
            Assert.Same(cube, layout.Cube);
            Assert.Equal("admin", layout.User);
            Assert.False(layout.IsUserDefault);
            Assert.False(layout.IsCubeDefault);

            // What the layout holds is what the server answered, and not what was sent.
            Assert.Equal("The description", layout.Description);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_SendsEveryPreferenceTheServerKeeps_AsItKeepsThem")]
        public async Task CreateSavedLayoutAsync_SendsEveryPreferenceTheServerKeeps_AsItKeepsThem()
        {
            using var stub = Stub();

            var cube        = await GetCubeAsync(stub);
            var preferences = new EssGridPreferences
            {
                Indentation             = IndentationType.TOTALS,
                RowSupression           = new EssGridPreferencesAxisSuppression { Missing = true, Zero = true },
                ColumnSupression        = new EssGridPreferencesAxisSuppression { Derived = true, EmptyBlocks = true, Error = true, Invalid = true, NoAccess = true, UnderScore = true },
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
                MaxRows                 = 7,
                FormulaRetention        = new EssGridPreferencesFormulaRetention { Comments = true, Zoom = true, Focus = true, Retrieve = true, Fill = true }
            };

            await cube.CreateSavedLayoutAsync("Made", Grid(cube), new EssSavedLayoutOptions { Preferences = preferences }, TestContext.Current.CancellationToken);

            var sent = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["spec"]["preferences"];

            Assert.Equal("TOTALS", (string)sent["indentation"]);
            Assert.True((bool)sent["rowSuppression"]["missing"]);
            Assert.True((bool)sent["rowSuppression"]["zero"]);
            Assert.False((bool)sent["rowSuppression"]["error"]);
            Assert.Equal(new[] { "derived", "emptyBlocks", "error", "invalid", "noAccess", "underScore" }, ((JObject)sent["columnSuppression"]).Properties().Where(property => (bool)property.Value).Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.False((bool)sent["cellText"]);
            Assert.Equal("bottom", (string)sent["zoomIn"]["ancestor"]);
            Assert.Equal("descendents", (string)sent["zoomIn"]["mode"]);
            Assert.False((bool)sent["navigate"]);
            Assert.False((bool)sent["includeSelection"]);
            Assert.False((bool)sent["repeatMemberLabels"]);
            Assert.True((bool)sent["withinSelectedGroup"]);
            Assert.True((bool)sent["removeUnSelectedGroup"]);
            Assert.True((bool)sent["includeDescriptionLabel"]);
            Assert.Equal("--", (string)sent["missingText"]);
            Assert.Equal("NA", (string)sent["noAccessText"]);
            Assert.Equal(7, (int)sent["maxRows"]);

            // The server spells one of the five retentions as it does not: retrive.
            Assert.Equal(new[] { "comments", "fill", "focus", "retrive", "zoom" }, ((JObject)sent["formulaRetention"]).Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.All(((JObject)sent["formulaRetention"]).Properties(), property => Assert.True((bool)property.Value));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_WithNoOptions_SavesNoDescriptionAndNoPreferences")]
        public async Task CreateSavedLayoutAsync_WithNoOptions_SavesNoDescriptionAndNoPreferences()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, Layout("Made", description: null, preferences: false)) : null);

            var cube   = await GetCubeAsync(stub);
            var layout = await cube.CreateSavedLayoutAsync("Made", Grid(cube), cancellationToken: TestContext.Current.CancellationToken);

            var spec = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["spec"];

            Assert.Equal(new[] { "grid" }, spec.Properties().Select(property => property.Name));
            Assert.Null(layout.Description);
            Assert.Null(layout.Preferences);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_PlacesEachDimensionOnTheAxisThatHoldsItsMembers_AtItsPlaceAmongThoseOfTheAxis")]
        public async Task CreateSavedLayoutAsync_PlacesEachDimensionOnTheAxisThatHoldsItsMembers_AtItsPlaceAmongThoseOfTheAxis()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);
            var grid = Grid(cube);

            // The grid lists its dimensions in no order of its axes: a column holds the members of a row-axis dimension, and a row those of a column-axis one.
            grid.Dimensions = new List<EssGridDimension>
            {
                new() { Name = "A", Row = -1, Column = 1 },
                new() { Name = "B", Row = 2,  Column = -1, DisplayName = "Bee", Hidden = true },
                new() { Name = "C", Row = -1, Column = -1, Pov = "C" },
                new() { Name = "D", Row = -1, Column = 0, Expanded = true },
                new() { Name = "E", Row = 1,  Column = -1 },
                new() { Name = "F", Row = -1, Column = -1, Pov = "F" },
                new() { Name = "G", Row = 0,  Column = -1 },
                new() { Name = "H", Row = -1, Column = 3 },
                new() { Name = "I", Row = -1, Column = 3 }
            };

            await cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken);

            var sent = (JArray)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["spec"]["grid"]["dimensions"];

            Assert.Equal(new[] { ("A", "Row", 1), ("B", "Column", 2), ("C", "POV", 0), ("D", "Row", 0), ("E", "Column", 1), ("F", "POV", 1), ("G", "Column", 0), ("H", "Row", 2), ("I", "Row", 3) },
                sent.Select(dimension => ((string)dimension["name"], (string)dimension["axis"], (int?)dimension["position"] ?? 0)));

            Assert.Equal("Bee", (string)sent[1]["displayName"]);
            Assert.True((bool)sent[1]["hidden"]);
            Assert.False((bool)sent[0]["hidden"]);
            Assert.True((bool)sent[3]["expanded"]);
            Assert.False((bool)sent[0]["expanded"]);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_CutsTheCellsIntoRowsOfTheGridsWidth_AndLeavesAnEmptyListForWhatTheGridDoesNotHave")]
        public async Task CreateSavedLayoutAsync_CutsTheCellsIntoRowsOfTheGridsWidth_AndLeavesAnEmptyListForWhatTheGridDoesNotHave()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);
            var grid = cube.GetGrid();

            grid.Slice = new EssGridSlice { Columns = 2, Rows = 3 };
            grid.Slice.Data.Ranges.Add(new EssGridRange { Start = 0, End = 5, Values = new List<string> { "a", "b", "c", "d", "e", "f" }, Types = new List<string> { "0", "0", "0", "0", "0", "0" } });

            await cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken);

            var data = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["spec"]["grid"]["data"];

            Assert.Equal(@"[[""a"",""b""],[""c"",""d""],[""e"",""f""]]", Compact(data["values"]));
            Assert.Equal(@"[[""0"",""0""],[""0"",""0""],[""0"",""0""]]", Compact(data["types"]));

            foreach ( var kind in new[] { "texts", "dataFormats", "statuses", "filters", "enumIds" } )
                Assert.Empty(data[kind]);

            // A grid that has no dimensions sends none.
            var sent = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["spec"]["grid"];

            Assert.Empty(sent["dimensions"]);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_WhenTheServerAnswersWithoutAHeaderOrASpec_GivesTheLayoutTheNameAndTheGridItWasMadeWith")]
        public async Task CreateSavedLayoutAsync_WhenTheServerAnswersWithoutAHeaderOrASpec_GivesTheLayoutTheNameAndTheGridItWasMadeWith()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.OK, "{}") : null);

            var cube   = await GetCubeAsync(stub);
            var layout = await cube.CreateSavedLayoutAsync("Made", Grid(cube), new EssSavedLayoutOptions { Description = "Sent" }, TestContext.Current.CancellationToken);

            Assert.Equal("Made", layout.Name);
            Assert.Null(layout.User);
            Assert.Equal("Sent", layout.Description);
            Assert.Equal("Default", layout.Alias);
            Assert.Equal(5, layout.Dimensions.Count);
            Assert.Equal("Year", layout.Data.Values[2][0]);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_GivenABlankName_ANullGrid_OrAGridWithNoCells_Throws_AndAsksTheServerNothing")]
        public async Task CreateSavedLayoutAsync_GivenABlankName_ANullGrid_OrAGridWithNoCells_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var name in new[] { null, "", " ", "\t" } )
                await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync(name, Grid(cube), cancellationToken: TestContext.Current.CancellationToken));

            await Assert.ThrowsAsync<ArgumentNullException>(() => cube.CreateSavedLayoutAsync("Made", null, cancellationToken: TestContext.Current.CancellationToken));

            // A grid with no cells is saved by the server, which cannot run it.
            var empty = cube.GetGrid();

            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync("Made", empty, cancellationToken: TestContext.Current.CancellationToken));

            empty.Slice = new EssGridSlice { Columns = 2, Rows = 2 };

            await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync("Made", empty, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage")]
        public async Task CreateSavedLayoutAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("POST ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Invalid layout name."",""errorCode"":200001}") : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.CreateSavedLayoutAsync("a b", Grid(cube), cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to create saved layout ""a b"" in cube ""Basic""", exception.Message);
            Assert.Contains("Invalid layout name.", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        #endregion

        #region Read

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutAsync_GetsTheLayoutByItsEscapedName_AndSendsTheUserOnlyWhenItIsGiven")]
        public async Task GetSavedLayoutAsync_GetsTheLayoutByItsEscapedName_AndSendsTheUserOnlyWhenItIsGiven()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            var own   = await cube.GetSavedLayoutAsync("a b%/c", cancellationToken: TestContext.Current.CancellationToken);
            var other = await cube.GetSavedLayoutAsync("a b%/c", "bob", TestContext.Current.CancellationToken);

            foreach ( var blank in new[] { null, "", " " } )
                await cube.GetSavedLayoutAsync("Plain", blank, TestContext.Current.CancellationToken);

            // The request lines as they arrived, so that a name that was sent without its escapes is not taken for one that was.
            var sent = stub.Requests.Skip(requests).Select(RawRequestLine).ToList();

            Assert.Equal(new[]
            {
                $"GET {_layouts}/a%20b%25%2Fc HTTP/1.1",
                $"GET {_layouts}/a%20b%25%2Fc?user=bob HTTP/1.1",
                $"GET {_layouts}/Plain HTTP/1.1",
                $"GET {_layouts}/Plain HTTP/1.1",
                $"GET {_layouts}/Plain HTTP/1.1"
            }, sent);

            Assert.Equal("a b%/c", own.Name);
            Assert.Equal("admin", own.User);
            Assert.Equal("bob", other.User);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutAsync_GivesWhatTheLayoutHolds")]
        public async Task GetSavedLayoutAsync_GivesWhatTheLayoutHolds()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Held") ? (HttpStatusCode.OK, Layout("Held", user: "bob", userDefault: true, databaseDefault: true)) : null);

            var layout = await (await GetCubeAsync(stub)).GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("Held", layout.Name);
            Assert.Equal("bob", layout.User);
            Assert.Equal("The description", layout.Description);
            Assert.True(layout.IsUserDefault);
            Assert.True(layout.IsCubeDefault);
            Assert.Equal("Default", layout.Alias);

            Assert.Equal(new[] { ("Year", EssSavedLayoutAxis.Row, 0), ("Measures", EssSavedLayoutAxis.Column, 0), ("Product", EssSavedLayoutAxis.Pov, 0), ("Market", EssSavedLayoutAxis.Pov, 1), ("Scenario", EssSavedLayoutAxis.Pov, 2) },
                layout.Dimensions.Select(dimension => (dimension.Name, dimension.Axis, dimension.Position)));

            Assert.True(layout.Dimensions[3].Hidden);
            Assert.True(layout.Dimensions[4].Expanded);
            Assert.Equal("Scen", layout.Dimensions[4].DisplayName);
            Assert.Equal(2, layout.Dimensions[4].Page);

            Assert.Equal(ValueCells, layout.Data.Values.SelectMany(row => row));
            Assert.Equal(TypeCells, layout.Data.Types.SelectMany(row => row));
            Assert.Equal(StatusCells, layout.Data.Statuses.SelectMany(row => row));
            Assert.Equal(3, layout.Data.Values.Count);
            Assert.Empty(layout.Data.Filters);

            var preferences = layout.Preferences;

            Assert.Equal(IndentationType.TOTALS, preferences.Indentation);
            Assert.True(preferences.RowSupression.Missing);
            Assert.True(preferences.RowSupression.Zero);
            Assert.False(preferences.RowSupression.Error);
            Assert.True(preferences.ColumnSupression.Missing);
            Assert.True(preferences.ColumnSupression.Error);
            Assert.False(preferences.CellText);
            Assert.Equal(ZoomInAncestor.BOTTOM, preferences.ZoomIn.Ancestor);
            Assert.Equal(ZoomInMode.BASE, preferences.ZoomIn.Mode);
            Assert.False(preferences.Navigate);
            Assert.False(preferences.IncludeSelection);
            Assert.False(preferences.RepeatMemberLabels);
            Assert.True(preferences.WithinSelectedGroup);
            Assert.True(preferences.RemoveUnSelectedGroup);
            Assert.True(preferences.IncludeDescriptionLabel);
            Assert.Equal("--", preferences.MissingText);
            Assert.Equal("NA", preferences.NoAccessText);
            Assert.Equal(7, preferences.MaxRows);
            Assert.True(preferences.FormulaRetention.Comments);
            Assert.True(preferences.FormulaRetention.Zoom);
            Assert.True(preferences.FormulaRetention.Focus);
            Assert.True(preferences.FormulaRetention.Retrieve);
            Assert.True(preferences.FormulaRetention.Fill);

            // The preferences that the layout has no place for are as a new set has them, and they are made new each time.
            var fresh = new EssGridPreferences();

            Assert.Equal(fresh.MaxColumns, preferences.MaxColumns);
            Assert.Equal(fresh.SendBlanksAsMissing, preferences.SendBlanksAsMissing);
            Assert.Equal(fresh.SmartViewParity, preferences.SmartViewParity);
            Assert.Equal(fresh.TrackDataChanges, preferences.TrackDataChanges);
            Assert.Equal(fresh.LatestMemberName, preferences.LatestMemberName);
            Assert.NotSame(preferences, layout.Preferences);
            Assert.NotSame(layout.Dimensions, layout.Dimensions);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutAsync_ForPreferencesThatLeaveSomethingOut_KeepsTheTextsAndSetsOfANewSet_ReadsAFlagAsFalse_AndAnEmptyTextAsEmpty")]
        public async Task GetSavedLayoutAsync_ForPreferencesThatLeaveSomethingOut_KeepsTheTextsAndSetsOfANewSet_ReadsAFlagAsFalse_AndAnEmptyTextAsEmpty()
        {
            var preferences = new JObject { ["cellText"] = true, ["missingText"] = "" };

            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Held") ? (HttpStatusCode.OK, Layout("Held", saved: preferences)) : null);

            var layout = await (await GetCubeAsync(stub)).GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken);
            var fresh  = new EssGridPreferences();

            Assert.Equal(fresh.Indentation, layout.Preferences.Indentation);
            Assert.Equal(fresh.NoAccessText, layout.Preferences.NoAccessText);
            Assert.Equal(string.Empty, layout.Preferences.MissingText);
            Assert.Equal(fresh.ZoomIn.Ancestor, layout.Preferences.ZoomIn.Ancestor);
            Assert.Equal(fresh.ZoomIn.Mode, layout.Preferences.ZoomIn.Mode);
            Assert.True(fresh.RowSupression.Equals(layout.Preferences.RowSupression));
            Assert.True(fresh.FormulaRetention.Equals(layout.Preferences.FormulaRetention));
            Assert.True(layout.Preferences.CellText);

            // A flag that the server leaves out is false, though a new set of preferences has these as true.
            Assert.True(fresh.Navigate && fresh.IncludeSelection && fresh.RepeatMemberLabels);
            Assert.False(layout.Preferences.Navigate);
            Assert.False(layout.Preferences.IncludeSelection);
            Assert.False(layout.Preferences.RepeatMemberLabels);

            // Each of the other kinds of indentation, ancestor and mode is read as itself.
            foreach ( var (ancestor, mode, expectedAncestor, expectedMode) in new[] { ("top", "children", ZoomInAncestor.TOP, ZoomInMode.CHILDREN), ("bottom", "descendents", ZoomInAncestor.BOTTOM, ZoomInMode.DESCENDENTS), ("top", "base", ZoomInAncestor.TOP, ZoomInMode.BASE) } )
            {
                preferences["zoomIn"] = new JObject { ["ancestor"] = ancestor, ["mode"] = mode };

                var read = (await (await GetCubeAsync(stub)).GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken)).Preferences.ZoomIn;

                Assert.Equal(expectedAncestor, read.Ancestor);
                Assert.Equal(expectedMode, read.Mode);
            }

            foreach ( var (indentation, expected) in new[] { ("NONE", IndentationType.NONE), ("SUBITEMS", IndentationType.SUBITEMS), ("TOTALS", IndentationType.TOTALS) } )
            {
                preferences["indentation"] = indentation;

                Assert.Equal(expected, (await (await GetCubeAsync(stub)).GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken)).Preferences.Indentation);
            }
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutAsync_ForALayoutThatHasNoSpec_HasNothingThatTheSpecHolds")]
        public async Task GetSavedLayoutAsync_ForALayoutThatHasNoSpec_HasNothingThatTheSpecHolds()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Bare") ? (HttpStatusCode.OK, Layout("Bare", spec: false)) : null);

            var layout = await (await GetCubeAsync(stub)).GetSavedLayoutAsync("Bare", cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal("Bare", layout.Name);
            Assert.Null(layout.Description);
            Assert.Null(layout.Alias);
            Assert.Null(layout.Dimensions);
            Assert.Null(layout.Data);
            Assert.Null(layout.Preferences);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutAsync_GivenABlankName_Throws_AndAsksTheServerNothing")]
        public async Task GetSavedLayoutAsync_GivenABlankName_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            foreach ( var name in new[] { null, "", " " } )
                await Assert.ThrowsAsync<ArgumentException>(() => cube.GetSavedLayoutAsync(name, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage")]
        public async Task GetSavedLayoutAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No layout exists with this name""}") : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.GetSavedLayoutAsync("Nothing", cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get saved layout ""Nothing"" of cube ""Basic""", exception.Message);
            Assert.Contains("No layout exists with this name", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutsAsync_GivesTheLayoutsWithWhatTheServerListsAndNothingMore")]
        public async Task GetSavedLayoutsAsync_GivesTheLayoutsWithWhatTheServerListsAndNothingMore()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;
            var layouts  = await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"GET {_layouts} HTTP/1.1" }, stub.Requests.Skip(requests).Select(RequestLine));

            Assert.Equal(new[] { ("First", "admin", true, false), ("Second", "bob", false, true) }, layouts.Select(layout => (layout.Name, layout.User, layout.IsUserDefault, layout.IsCubeDefault)));
            Assert.All(layouts, layout =>
            {
                Assert.Equal(EssType.SavedLayout, layout.Type);
                Assert.Same(cube, layout.Cube);
                Assert.Null(layout.Description);
                Assert.Null(layout.Alias);
                Assert.Null(layout.Dimensions);
                Assert.Null(layout.Data);
                Assert.Null(layout.Preferences);
            });
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutsAsync_WithDetails_ReadsEachLayoutForItsOwnUser")]
        public async Task GetSavedLayoutsAsync_WithDetails_ReadsEachLayoutForItsOwnUser()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;
            var layouts  = await cube.GetSavedLayoutsAsync(getDetails: true, TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"GET {_layouts} HTTP/1.1", $"GET {_layouts}/First?user=admin HTTP/1.1", $"GET {_layouts}/Second?user=bob HTTP/1.1" }, stub.Requests.Skip(requests).Select(RequestLine));

            Assert.All(layouts, layout =>
            {
                Assert.Equal("The description", layout.Description);
                Assert.Equal(5, layout.Dimensions.Count);
                Assert.NotNull(layout.Preferences);
            });

            Assert.Equal(new[] { "admin", "bob" }, layouts.Select(layout => layout.User));
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutsAsync_WhenTheServerListsNothing_GivesNoLayouts")]
        public async Task GetSavedLayoutsAsync_WhenTheServerListsNothing_GivesNoLayouts()
        {
            foreach ( var body in new[] { "{}", @"{""items"":[]}", @"{""items"":null}", "null" } )
            {
                using var stub = Stub(refuse: line => line == $"GET {_layouts} HTTP/1.1" ? (HttpStatusCode.OK, body) : null);

                Assert.Empty(await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken));
            }
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutsAsync_WithDetails_WhenTheServerRefusesTheDetailsOfOne_ThrowsAnExceptionThatHoldsBothMessages")]
        public async Task GetSavedLayoutsAsync_WithDetails_WhenTheServerRefusesTheDetailsOfOne_ThrowsAnExceptionThatHoldsBothMessages()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Second") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No layout exists with this name""}") : null);

            var cube      = await GetCubeAsync(stub);
            var exception = await Assert.ThrowsAsync<Exception>(() => cube.GetSavedLayoutsAsync(getDetails: true, TestContext.Current.CancellationToken));

            Assert.StartsWith(@"Unable to get the saved layouts of cube ""Basic"".", exception.Message);
            Assert.Contains(@"Unable to get the details of saved layout ""Second"" of cube ""Basic"".", exception.Message);
            Assert.Contains("No layout exists with this name", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetDetailsAsync_ReadsTheLayoutForItsUser_AndReplacesWhatTheLayoutHolds")]
        public async Task GetDetailsAsync_ReadsTheLayoutForItsUser_AndReplacesWhatTheLayoutHolds()
        {
            using var stub = Stub();

            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();

            Assert.Null(layout.Description);
            Assert.True(layout.IsCubeDefault);

            await layout.GetDetailsAsync(TestContext.Current.CancellationToken);

            Assert.Equal($"GET {_layouts}/Second?user=bob HTTP/1.1", RequestLine(stub.Requests.Last()));
            Assert.Equal("The description", layout.Description);
            Assert.Equal("bob", layout.User);
            Assert.Equal(5, layout.Dimensions.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetDetailsAsync_WhenTheAnswerLeavesOutTheHeader_KeepsTheNameAndTheUserItWasAskedFor")]
        public async Task GetDetailsAsync_WhenTheAnswerLeavesOutTheHeader_KeepsTheNameAndTheUserItWasAskedFor()
        {
            using var stub = Stub();

            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.StartsWith($"GET {_layouts}/Second") ? (HttpStatusCode.OK, @"{""spec"":{""description"":""Only a spec""}}") : null);

            await layout.GetDetailsAsync(TestContext.Current.CancellationToken);

            Assert.Equal("Second", layout.Name);
            Assert.Equal("bob", layout.User);
            Assert.Equal("Only a spec", layout.Description);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetDetailsAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage")]
        public async Task GetDetailsAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage()
        {
            using var stub = Stub();

            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.StartsWith($"GET {_layouts}/First") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""User does not have permission to perform this operation""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(() => layout.GetDetailsAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to get the details of saved layout ""First"" of cube ""Basic""", exception.Message);
            Assert.Contains("User does not have permission", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        #endregion

        #region Change

        [Fact(DisplayName = "SavedLayoutTests - UpdateAsync_PutsTheHeaderNameAndTheNewGrid_ForTheLayoutOfItsUser_AndTakesTheLayoutTheServerAnswers")]
        public async Task UpdateAsync_PutsTheHeaderNameAndTheNewGrid_ForTheLayoutOfItsUser_AndTakesTheLayoutTheServerAnswers()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();

            Assert.True(layout.IsCubeDefault);

            var requests = stub.Requests.Count;

            await layout.UpdateAsync(Grid(cube), new EssSavedLayoutOptions { Description = "New" }, TestContext.Current.CancellationToken);

            var put = stub.Requests.Skip(requests).Single();

            Assert.Equal($"PUT {_layouts}/Second?user=bob HTTP/1.1", RequestLine(put));

            var body = JObject.Parse(Body(put));

            // The header is the name and nothing else: the server keeps the user, and clears the marks.
            Assert.Equal(new[] { "databaseDefault", "name", "session", "userDefault" }, ((JObject)body["header"]).Properties().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.Equal("Second", (string)body["header"]["name"]);
            Assert.Equal("New", (string)body["spec"]["description"]);
            Assert.Equal("Default", (string)body["spec"]["grid"]["alias"]);
            Assert.Equal(Compact(Rows(ValueCells, 4)), Compact(body["spec"]["grid"]["data"]["values"]));

            // No read back follows, as the server answered with the layout that it holds now, which has lost the marks.
            Assert.Equal("Second", layout.Name);
            Assert.Equal("bob", layout.User);
            Assert.Equal("changed", layout.Description);
            Assert.False(layout.IsCubeDefault);
            Assert.False(layout.IsUserDefault);
        }

        [Fact(DisplayName = "SavedLayoutTests - UpdateAsync_WhenTheAnswerLeavesOutTheHeaderAndTheSpec_KeepsTheNameAndTheUser_ClearsTheMarks_AndTakesTheGridItWasGiven")]
        public async Task UpdateAsync_WhenTheAnswerLeavesOutTheHeaderAndTheSpec_KeepsTheNameAndTheUser_ClearsTheMarks_AndTakesTheGridItWasGiven()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.StartsWith("PUT ") ? (HttpStatusCode.OK, "{}") : null);

            await layout.UpdateAsync(Grid(cube), new EssSavedLayoutOptions { Description = "Sent" }, TestContext.Current.CancellationToken);

            Assert.Equal("Second", layout.Name);
            Assert.Equal("bob", layout.User);
            Assert.Equal("Sent", layout.Description);
            Assert.False(layout.IsCubeDefault);
            Assert.Equal("Year", layout.Data.Values[2][0]);
        }

        [Fact(DisplayName = "SavedLayoutTests - UpdateAsync_GivenANullGridOrAGridWithNoCells_Throws_AndAsksTheServerNothing")]
        public async Task UpdateAsync_GivenANullGridOrAGridWithNoCells_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var layout   = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var requests = stub.Requests.Count;

            await Assert.ThrowsAsync<ArgumentNullException>(() => layout.UpdateAsync(null, cancellationToken: TestContext.Current.CancellationToken));
            await Assert.ThrowsAsync<ArgumentException>(() => layout.UpdateAsync(cube.GetGrid(), cancellationToken: TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - UpdateAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayout_AndLeavesTheLayoutAsItWas")]
        public async Task UpdateAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayout_AndLeavesTheLayoutAsItWas()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.StartsWith("PUT ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No layout exists with this name""}") : null);

            var exception = await Assert.ThrowsAsync<Exception>(() => layout.UpdateAsync(Grid(cube), cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to update saved layout ""Second"" of cube ""Basic""", exception.Message);
            Assert.Contains("No layout exists with this name", exception.Message);
            Assert.NotNull(exception.InnerException);
            Assert.True(layout.IsCubeDefault);
            Assert.Null(layout.Description);
        }

        [Fact(DisplayName = "SavedLayoutTests - DeleteAsync_DeletesTheLayoutForItsUser")]
        public async Task DeleteAsync_DeletesTheLayoutForItsUser()
        {
            using var stub = Stub();

            var layout   = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();
            var requests = stub.Requests.Count;

            await layout.DeleteAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"DELETE {_layouts}/Second?user=bob HTTP/1.1" }, stub.Requests.Skip(requests).Select(RequestLine));
        }

        [Fact(DisplayName = "SavedLayoutTests - DeleteAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage")]
        public async Task DeleteAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith("DELETE ") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""No layout exists with Second name and user bob""}") : null);

            var layout    = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();
            var exception = await Assert.ThrowsAsync<Exception>(() => layout.DeleteAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to delete saved layout ""Second"" of cube ""Basic""", exception.Message);
            Assert.Contains("No layout exists with Second name and user bob", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        #endregion

        #region Mark

        [Fact(DisplayName = "SavedLayoutTests - MarkAsUserDefaultAsync_AsksOnlyForTheUserDefault_OfTheLayoutOfTheUserWhoAsks_AndTakesTheLayoutTheServerAnswers")]
        public async Task MarkAsUserDefaultAsync_AsksOnlyForTheUserDefault_OfTheLayoutOfTheUserWhoAsks_AndTakesTheLayoutTheServerAnswers()
        {
            using var stub = Stub();

            var layout   = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();
            var layout2  = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var requests = stub.Requests.Count;

            // The other user's layout is not marked: the server has no user for the request.
            await Assert.ThrowsAsync<InvalidOperationException>(() => layout.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken));

            Assert.Equal(requests, stub.Requests.Count);

            layout2.GetDetails();

            await layout2.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken);

            var post = stub.Requests.Last();

            Assert.Equal($"POST {_layouts}/First/actions/markDefault HTTP/1.1", RequestLine(post));

            // The mark that was not asked for is sent as false, which the server takes for nothing at all.
            var body = JObject.Parse(Body(post));

            Assert.True((bool)body["userDefault"]);
            Assert.False((bool?)body["databaseDefault"] ?? false);
            Assert.True(layout2.IsUserDefault);
            Assert.Equal("The description", layout2.Description);
        }

        [Fact(DisplayName = "SavedLayoutTests - MarkAsCubeDefaultAsync_AsksOnlyForTheCubeDefault_AndTakesTheLayoutTheServerAnswers")]
        public async Task MarkAsCubeDefaultAsync_AsksOnlyForTheCubeDefault_AndTakesTheLayoutTheServerAnswers()
        {
            using var stub = Stub(refuse: line => line.Contains("/actions/markDefault") ? (HttpStatusCode.OK, Layout("First", userDefault: true, databaseDefault: true)) : null);

            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            Assert.False(layout.IsCubeDefault);

            await layout.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken);

            var body = JObject.Parse(Body(stub.Requests.Last()));

            Assert.True((bool)body["databaseDefault"]);
            Assert.False((bool?)body["userDefault"] ?? false);
            Assert.True(layout.IsCubeDefault);
            Assert.True(layout.IsUserDefault);
        }

        [Fact(DisplayName = "SavedLayoutTests - MarkAsUserDefaultAsync_WhenTheAnswerLeavesOutTheHeaderAndTheSpec_KeepsWhatTheLayoutHas_AndTakesTheMarkThatWasAskedFor")]
        public async Task MarkAsUserDefaultAsync_WhenTheAnswerLeavesOutTheHeaderAndTheSpec_KeepsWhatTheLayoutHas_AndTakesTheMarkThatWasAskedFor()
        {
            using var stub = Stub();

            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            layout.GetDetails();

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.Contains("/actions/markDefault") ? (HttpStatusCode.OK, "{}") : null);

            await layout.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken);

            // The details that were read say that the layout has no mark, so the layout has the mark that was asked for, and no other.
            Assert.Equal("First", layout.Name);
            Assert.Equal("admin", layout.User);
            Assert.False(layout.IsUserDefault);
            Assert.True(layout.IsCubeDefault);
            Assert.Equal("The description", layout.Description);
        }

        [Fact(DisplayName = "SavedLayoutTests - TheMarks_AreMadeForTheLayoutOfTheUserWhoAsksWhateverTheCaseOfTheUsersName_AndNotForTheLayoutOfAnother")]
        public async Task TheMarks_AreMadeForTheLayoutOfTheUserWhoAsksWhateverTheCaseOfTheUsersName_AndNotForTheLayoutOfAnother()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Upper") ? (HttpStatusCode.OK, Layout("Upper", user: "ADMIN")) : line.StartsWith($"GET {_layouts}/Other") ? (HttpStatusCode.OK, Layout("Other", user: "admin2")) : null);

            var cube  = await GetCubeAsync(stub);
            var upper = await cube.GetSavedLayoutAsync("Upper", cancellationToken: TestContext.Current.CancellationToken);
            var other = await cube.GetSavedLayoutAsync("Other", cancellationToken: TestContext.Current.CancellationToken);

            var requests = stub.Requests.Count;

            await upper.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => other.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"is the layout of user ""admin2""", exception.Message);
            Assert.Contains(@"who is ""admin""", exception.Message);

            await Assert.ThrowsAsync<InvalidOperationException>(() => other.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken));

            Assert.Equal(requests + 1, stub.Requests.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - EveryMark_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndWhatItWasMarkedAs")]
        public async Task EveryMark_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndWhatItWasMarkedAs()
        {
            using var stub = Stub();

            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.Contains("/actions/markDefault") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""User does not have permission to perform this operation""}") : null);

            var user   = await Assert.ThrowsAsync<Exception>(() => layout.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken));
            var ofCube = await Assert.ThrowsAsync<Exception>(() => layout.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to mark saved layout ""First"" of cube ""Basic"" as the default layout of its user.", user.Message);
            Assert.Contains(@"Unable to mark saved layout ""First"" of cube ""Basic"" as the default layout of the cube.", ofCube.Message);
            Assert.All(new[] { user, ofCube }, exception =>
            {
                Assert.Contains("User does not have permission", exception.Message);
                Assert.NotNull(exception.InnerException);
            });

            // A refusal leaves the layout as it was.
            Assert.True(layout.IsUserDefault);
            Assert.False(layout.IsCubeDefault);
        }

        #endregion

        #region Run

        [Fact(DisplayName = "SavedLayoutTests - GetGridAsync_RunsTheLayoutOfItsUser_AndGivesAGridOfTheCubeThatTheServerAnswered")]
        public async Task GetGridAsync_RunsTheLayoutOfItsUser_AndGivesAGridOfTheCubeThatTheServerAnswered()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var layout   = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Last();
            var requests = stub.Requests.Count;

            var grid = await layout.GetGridAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new[] { $"GET {_run}/Second?user=bob HTTP/1.1" }, stub.Requests.Skip(requests).Select(RequestLine));

            Assert.Same(cube, grid.Cube);
            Assert.Equal("Default", grid.Alias);
            Assert.Equal(ValueCells, grid.Slice.Data.Ranges[0].Values);
            Assert.Equal(new[] { "Year", "Measures", "Product", "Market", "Scenario" }, grid.Dimensions.Select(dimension => dimension.Name));
        }

        [Fact(DisplayName = "SavedLayoutTests - GetGridAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage")]
        public async Task GetGridAsync_WhenTheServerRefuses_ThrowsAnExceptionThatNamesTheLayoutAndHoldsTheServersMessage()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_run}/") ? (HttpStatusCode.BadRequest, @"{""errorMessage"":""Input Grid contains unknown Members : Nothing""}") : null);

            var layout    = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var exception = await Assert.ThrowsAsync<Exception>(() => layout.GetGridAsync(TestContext.Current.CancellationToken));

            Assert.Contains(@"Unable to run saved layout ""First"" of cube ""Basic""", exception.Message);
            Assert.Contains("Input Grid contains unknown Members : Nothing", exception.Message);
            Assert.NotNull(exception.InnerException);
        }

        #endregion

        #region Cancellation, Refusals And Synchronous Members

        [Fact(DisplayName = "SavedLayoutTests - EveryAsynchronousMember_GivenACancelledToken_ThrowsTheCancellation_NotAWrappedException_AndAsksTheServerNothing")]
        public async Task EveryAsynchronousMember_GivenACancelledToken_ThrowsTheCancellation_NotAWrappedException_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var layout   = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var grid     = Grid(cube);
            var requests = stub.Requests.Count;
            var ct       = new CancellationToken(canceled: true);

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: ct),
                () => cube.GetSavedLayoutAsync("First", cancellationToken: ct),
                () => cube.GetSavedLayoutsAsync(cancellationToken: ct),
                () => layout.GetDetailsAsync(ct),
                () => layout.UpdateAsync(grid, cancellationToken: ct),
                () => layout.DeleteAsync(ct),
                () => layout.MarkAsUserDefaultAsync(ct),
                () => layout.MarkAsCubeDefaultAsync(ct),
                () => layout.GetGridAsync(ct)
            } )
                await Assert.ThrowsAnyAsync<OperationCanceledException>(call);

            Assert.Equal(requests, stub.Requests.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - EveryAsynchronousMemberTheServerRefuses_ThrowsAnExceptionThatNamesWhatItWasAskedAndHoldsTheServersException")]
        public async Task EveryAsynchronousMemberTheServerRefuses_ThrowsAnExceptionThatNamesWhatItWasAskedAndHoldsTheServersException()
        {
            var refusing = false;

            using var stub = Stub(refuse: line => refusing && (line.Contains("/layouts") || line.Contains("/grid/layout/")) ? (HttpStatusCode.BadRequest, _refusal) : null);

            var cube   = await GetCubeAsync(stub);
            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var grid   = Grid(cube);

            refusing = true;

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken),
                () => cube.GetSavedLayoutAsync("First", cancellationToken: TestContext.Current.CancellationToken),
                () => cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken),
                () => layout.GetDetailsAsync(TestContext.Current.CancellationToken),
                () => layout.UpdateAsync(grid, cancellationToken: TestContext.Current.CancellationToken),
                () => layout.DeleteAsync(TestContext.Current.CancellationToken),
                () => layout.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken),
                () => layout.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken),
                () => layout.GetGridAsync(TestContext.Current.CancellationToken)
            } )
            {
                var exception = await Assert.ThrowsAsync<Exception>(call);

                Assert.StartsWith("Unable to ", exception.Message);
                Assert.Contains("nope", exception.Message);
                Assert.NotNull(exception.InnerException);
            }
        }

        [Fact(DisplayName = "SavedLayoutTests - WhenTheServerAnswersAMemberWithNothing_TheMemberThrows_AsItHasNoLayout")]
        public async Task WhenTheServerAnswersAMemberWithNothing_TheMemberThrows_AsItHasNoLayout()
        {
            var empty = false;

            using var stub = Stub(refuse: line => empty && (line.StartsWith("POST ") || line.StartsWith("PUT ") || line.StartsWith($"GET {_layouts}/") || line.StartsWith($"GET {_run}/")) ? (HttpStatusCode.OK, "null") : null);

            var cube   = await GetCubeAsync(stub);
            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var grid   = Grid(cube);

            empty = true;

            foreach ( var call in new Func<Task>[]
            {
                () => cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken),
                () => cube.GetSavedLayoutAsync("First", cancellationToken: TestContext.Current.CancellationToken),
                () => layout.GetDetailsAsync(TestContext.Current.CancellationToken),
                () => layout.UpdateAsync(grid, cancellationToken: TestContext.Current.CancellationToken),
                () => layout.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken),
                () => layout.GetGridAsync(TestContext.Current.CancellationToken)
            } )
                Assert.Contains("Received an empty or invalid response.", (await Assert.ThrowsAsync<Exception>(call)).Message);
        }

        [Fact(DisplayName = "SavedLayoutTests - TheNamesOfLayouts_AreSentAsTheyAre_WithTheSpacesAtTheirEnds")]
        public async Task TheNamesOfLayouts_AreSentAsTheyAre_WithTheSpacesAtTheirEnds()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            var requests = stub.Requests.Count;

            await cube.CreateSavedLayoutAsync(" padded ", Grid(cube), cancellationToken: TestContext.Current.CancellationToken);
            await cube.GetSavedLayoutAsync(" padded ", cancellationToken: TestContext.Current.CancellationToken);

            var sent = stub.Requests.Skip(requests).ToList();

            Assert.Equal(" padded ", (string)JObject.Parse(Body(sent[0]))["header"]["name"]);
            Assert.Equal($"GET {_layouts}/%20padded%20 HTTP/1.1", RawRequestLine(sent[1]));
        }

        [Fact(DisplayName = "SavedLayoutTests - TheSynchronousMembers_SendTheGridTheOptionsAndTheUserTheAsynchronousOnesSend")]
        public async Task TheSynchronousMembers_SendTheGridTheOptionsAndTheUserTheAsynchronousOnesSend()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();
            var grid   = Grid(cube);

            var requests = stub.Requests.Count;

            IEssSavedLayout made = null, got = null;
            List<IEssSavedLayout> listed = null;
            IEssGrid run = null;

            await BlockedContext.RunAsync(() =>
            {
                made   = cube.CreateSavedLayout("Made", grid, new EssSavedLayoutOptions { Description = "Sent" });
                got    = cube.GetSavedLayout("Second", "bob");
                listed = cube.GetSavedLayouts(getDetails: true);
                layout.GetDetails();
                layout.Update(grid, new EssSavedLayoutOptions { Description = "Changed" });
                layout.MarkAsUserDefault();
                layout.MarkAsCubeDefault();
                run    = layout.GetGrid();
                layout.Delete();
            });

            Assert.Equal("Made", made.Name);
            Assert.Equal("bob", got.User);
            Assert.Equal(2, listed.Count);
            Assert.Equal("Default", run.Alias);

            var sent = stub.Requests.Skip(requests).Select(RequestLine).ToList();

            Assert.Contains($"POST {_layouts} HTTP/1.1", sent);
            Assert.Contains($"GET {_layouts}/Second?user=bob HTTP/1.1", sent);
            Assert.Contains($"GET {_layouts}/First?user=admin HTTP/1.1", sent);
            Assert.Contains($"PUT {_layouts}/First?user=admin HTTP/1.1", sent);
            Assert.Contains($"POST {_layouts}/First/actions/markDefault HTTP/1.1", sent);
            Assert.Contains($"GET {_run}/First?user=admin HTTP/1.1", sent);
            Assert.Contains($"DELETE {_layouts}/First?user=admin HTTP/1.1", sent);

            Assert.Equal("Sent", (string)JObject.Parse(Body(stub.Requests.Skip(requests).First(request => request.StartsWith("POST ")))) ["spec"]["description"]);
            Assert.Equal("Changed", (string)JObject.Parse(Body(stub.Requests.Skip(requests).First(request => request.StartsWith("PUT ")))) ["spec"]["description"]);
        }

        #endregion

        #region Cells, Preferences And Defaults

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_KeepsEachKindOfCellInItsOwnList_AndAPartialLastRowOfAKindThatHasFewerCells")]
        public async Task CreateSavedLayoutAsync_KeepsEachKindOfCellInItsOwnList_AndAPartialLastRowOfAKindThatHasFewerCells()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);
            var grid = cube.GetGrid();

            List<string> Kind( string prefix, int count ) => Enumerable.Range(0, count).Select(index => $"{prefix}{index}").ToList();

            grid.Slice = new EssGridSlice { Columns = 2, Rows = 3 };
            grid.Slice.Data.Ranges.Add(new EssGridRange
            {
                Start       = 0,
                End         = 5,
                Values      = Kind("v", 6),
                Types       = Kind("t", 5),
                Texts       = Kind("x", 5),
                DataFormats = Kind("d", 6),
                Statuses    = Kind("s", 6),
                Filters     = Kind("f", 6),
                EnumIds     = Kind("e", 6)
            });

            await cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken);

            var data = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("POST "))))["spec"]["grid"]["data"];

            foreach ( var (name, prefix) in new[] { ("values", "v"), ("dataFormats", "d"), ("statuses", "s"), ("filters", "f"), ("enumIds", "e") } )
                Assert.Equal($@"[[""{prefix}0"",""{prefix}1""],[""{prefix}2"",""{prefix}3""],[""{prefix}4"",""{prefix}5""]]", Compact(data[name]));

            // A kind of cell that has fewer cells than the values has a last row that is not as wide as the others.
            Assert.Equal(@"[[""x0"",""x1""],[""x2"",""x3""],[""x4""]]", Compact(data["texts"]));

            // A type that is neither a member nor blank is kept, whatever it is, and the last cell, which has none, is typed from its value.
            Assert.Equal(@"[[""t0"",""t1""],[""t2"",""t3""],[""t4"",""0""]]", Compact(data["types"]));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_GivenACellListThatIsNotInWholeRows_OrNoValuesAtAll_Throws_AndAsksTheServerNothing")]
        public async Task CreateSavedLayoutAsync_GivenACellListThatIsNotInWholeRows_OrNoValuesAtAll_Throws_AndAsksTheServerNothing()
        {
            using var stub = Stub();

            var cube     = await GetCubeAsync(stub);
            var requests = stub.Requests.Count;

            IEssGrid GridOf( int columns, int rows, EssGridRange range )
            {
                var grid = cube.GetGrid();

                grid.Preferences = new EssGridPreferences();
                grid.Slice       = new EssGridSlice { Columns = columns, Rows = rows };
                grid.Slice.Data.Ranges.Add(range);

                return grid;
            }

            // A range with no values, or a slice that has no width, has no cells, and the server cannot run what it saves of it.
            foreach ( var grid in new[]
            {
                GridOf(2, 2, new EssGridRange()),
                GridOf(2, 2, new EssGridRange { Values = new List<string>() }),
                GridOf(0, 2, new EssGridRange { Values = new List<string> { "a", "b" } }),
                GridOf(2, 0, new EssGridRange { Values = new List<string> { "a", "b" } })
            } )
                Assert.Equal("grid", (await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken))).ParamName);

            // A last row of values that is not as wide as the others fails a run with no reason.
            var ragged = GridOf(4, 2, new EssGridRange { Values = new List<string> { "a", "b", "c", "d", "e", "f" } });

            var exception = await Assert.ThrowsAsync<ArgumentException>(() => cube.CreateSavedLayoutAsync("Made", ragged, cancellationToken: TestContext.Current.CancellationToken));

            Assert.Contains("whole rows of its 4 columns", exception.Message);

            var layout = (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            await Assert.ThrowsAsync<ArgumentException>(() => layout.UpdateAsync(ragged, cancellationToken: TestContext.Current.CancellationToken));

            // A grid of fewer rows than its slice says is a layout of the rows it has, which the server runs.
            await cube.CreateSavedLayoutAsync("Made", GridOf(2, 5, new EssGridRange { Values = new List<string> { "a", "b", "c", "d" } }), cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(requests + 2, stub.Requests.Count);
        }

        [Fact(DisplayName = "SavedLayoutTests - Preferences_EachFlagIsSentAndReadAsItself_NotAsAnother")]
        public async Task Preferences_EachFlagIsSentAndReadAsItself_NotAsAnother()
        {
            // Each flag of the preferences, by the name that the server has it by, with how to turn it on in preferences that have every flag off, and how to read it.
            var flags = new List<(string Path, Action<EssGridPreferences> Set, Func<EssGridPreferences, bool> Get)>
            {
                ("cellText",                p => p.CellText = true,                p => p.CellText),
                ("navigate",                p => p.Navigate = true,                p => p.Navigate),
                ("includeSelection",        p => p.IncludeSelection = true,        p => p.IncludeSelection),
                ("repeatMemberLabels",      p => p.RepeatMemberLabels = true,      p => p.RepeatMemberLabels),
                ("withinSelectedGroup",     p => p.WithinSelectedGroup = true,     p => p.WithinSelectedGroup),
                ("removeUnSelectedGroup",   p => p.RemoveUnSelectedGroup = true,   p => p.RemoveUnSelectedGroup),
                ("includeDescriptionLabel", p => p.IncludeDescriptionLabel = true, p => p.IncludeDescriptionLabel),
                ("formulaRetention.comments", p => p.FormulaRetention.Comments = true, p => p.FormulaRetention.Comments),
                ("formulaRetention.zoom",     p => p.FormulaRetention.Zoom = true,     p => p.FormulaRetention.Zoom),
                ("formulaRetention.focus",    p => p.FormulaRetention.Focus = true,    p => p.FormulaRetention.Focus),
                ("formulaRetention.retrive",  p => p.FormulaRetention.Retrieve = true, p => p.FormulaRetention.Retrieve),
                ("formulaRetention.fill",     p => p.FormulaRetention.Fill = true,     p => p.FormulaRetention.Fill)
            };

            void AddSuppression( string axis, Func<EssGridPreferences, EssGridPreferencesAxisSuppression> of )
            {
                flags.Add(($"{axis}.missing",     p => of(p).Missing = true,     p => of(p).Missing));
                flags.Add(($"{axis}.invalid",     p => of(p).Invalid = true,     p => of(p).Invalid));
                flags.Add(($"{axis}.derived",     p => of(p).Derived = true,     p => of(p).Derived));
                flags.Add(($"{axis}.zero",        p => of(p).Zero = true,        p => of(p).Zero));
                flags.Add(($"{axis}.underScore",  p => of(p).UnderScore = true,  p => of(p).UnderScore));
                flags.Add(($"{axis}.noAccess",    p => of(p).NoAccess = true,    p => of(p).NoAccess));
                flags.Add(($"{axis}.emptyBlocks", p => of(p).EmptyBlocks = true, p => of(p).EmptyBlocks));
                flags.Add(($"{axis}.error",       p => of(p).Error = true,       p => of(p).Error));
            }

            AddSuppression("rowSuppression",    p => p.RowSupression);
            AddSuppression("columnSuppression", p => p.ColumnSupression);

            EssGridPreferences Off() => new()
            {
                CellText = false, Navigate = false, IncludeSelection = false, RepeatMemberLabels = false, WithinSelectedGroup = false, RemoveUnSelectedGroup = false, IncludeDescriptionLabel = false,
                RowSupression    = new EssGridPreferencesAxisSuppression { Missing = false, Invalid = false, Derived = false, Zero = false, UnderScore = false, NoAccess = false, EmptyBlocks = false, Error = false },
                ColumnSupression = new EssGridPreferencesAxisSuppression { Missing = false, Invalid = false, Derived = false, Zero = false, UnderScore = false, NoAccess = false, EmptyBlocks = false, Error = false },
                FormulaRetention = new EssGridPreferencesFormulaRetention { Comments = false, Zoom = false, Focus = false, Retrieve = false, Fill = false }
            };

            // The names of the flags that are true in a JSON object of preferences, with those of the objects in it after the name of the object.
            List<string> TrueFlags( JObject preferences ) => preferences.Properties()
                .SelectMany(property => property.Value switch
                {
                    JObject inner when property.Name != "zoomIn" => inner.Properties().Where(flag => flag.Value.Type == JTokenType.Boolean && (bool)flag.Value).Select(flag => $"{property.Name}.{flag.Name}"),
                    JValue { Type: JTokenType.Boolean } value when (bool)value => new[] { property.Name },
                    _ => Enumerable.Empty<string>()
                })
                .ToList();

            JObject current = new();

            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Held") ? (HttpStatusCode.OK, Layout("Held", saved: current)) : null);

            var cube = await GetCubeAsync(stub);

            foreach ( var (path, set, _) in flags )
            {
                // Sent: with this flag on and no other, the server is sent this flag on and no other.
                var preferences = Off();

                set(preferences);

                var before = stub.Requests.Count;

                await cube.CreateSavedLayoutAsync("Made", Grid(cube), new EssSavedLayoutOptions { Preferences = preferences }, TestContext.Current.CancellationToken);

                var sent = (JObject)JObject.Parse(Body(stub.Requests.Skip(before).Single(request => request.StartsWith("POST "))))["spec"]["preferences"];

                Assert.Equal(new[] { path }, TrueFlags(sent));

                // Read: with this flag on and no other, the layout has this flag on and no other.
                current = new JObject();

                foreach ( var (other, _, _) in flags )
                {
                    var parts = other.Split('.');

                    if ( parts.Length == 1 )
                        current[parts[0]] = other == path;
                    else
                        ((JObject)(current[parts[0]] ??= new JObject()))[parts[1]] = other == path;
                }

                var read = (await cube.GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken)).Preferences;

                foreach ( var (other, _, get) in flags )
                    Assert.Equal(other == path, get(read));
            }
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_SendsMaxRowsWithinWhatTheServerTakes_AndNothingForAnUnknownIndentationAncestorOrMode")]
        public async Task CreateSavedLayoutAsync_SendsMaxRowsWithinWhatTheServerTakes_AndNothingForAnUnknownIndentationAncestorOrMode()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            async Task<JObject> SentAsync( EssGridPreferences preferences )
            {
                var before = stub.Requests.Count;

                await cube.CreateSavedLayoutAsync("Made", Grid(cube), new EssSavedLayoutOptions { Preferences = preferences }, TestContext.Current.CancellationToken);

                return (JObject)JObject.Parse(Body(stub.Requests.Skip(before).Single(request => request.StartsWith("POST "))))["spec"]["preferences"];
            }

            Assert.Equal(int.MaxValue, (int)(await SentAsync(new EssGridPreferences { MaxRows = long.MaxValue }))["maxRows"]);
            Assert.Equal(int.MaxValue, (int)(await SentAsync(new EssGridPreferences { MaxRows = (long)int.MaxValue + 5 }))["maxRows"]);
            Assert.Equal(int.MinValue, (int)(await SentAsync(new EssGridPreferences { MaxRows = long.MinValue }))["maxRows"]);
            Assert.Equal(-1, (int)(await SentAsync(new EssGridPreferences { MaxRows = -1 }))["maxRows"]);

            var unknown = await SentAsync(new EssGridPreferences { Indentation = IndentationType.UNKNOWN, ZoomIn = new EssGridPreferencesZoomIn { Ancestor = ZoomInAncestor.UNKNOWN, Mode = ZoomInMode.UNKNOWN } });

            Assert.True(unknown["indentation"] is null || unknown["indentation"].Type == JTokenType.Null);
            Assert.True(unknown["zoomIn"]?["ancestor"] is null || unknown["zoomIn"]["ancestor"].Type == JTokenType.Null);
            Assert.True(unknown["zoomIn"]?["mode"] is null || unknown["zoomIn"]["mode"].Type == JTokenType.Null);
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_SendsEachIndentationAncestorAndModeAsTheNameTheServerHasForIt")]
        public async Task CreateSavedLayoutAsync_SendsEachIndentationAncestorAndModeAsTheNameTheServerHasForIt()
        {
            using var stub = Stub();

            var cube = await GetCubeAsync(stub);

            async Task<JObject> SentAsync( EssGridPreferences preferences )
            {
                var before = stub.Requests.Count;

                await cube.CreateSavedLayoutAsync("Made", Grid(cube), new EssSavedLayoutOptions { Preferences = preferences }, TestContext.Current.CancellationToken);

                return (JObject)JObject.Parse(Body(stub.Requests.Skip(before).Single(request => request.StartsWith("POST "))))["spec"]["preferences"];
            }

            foreach ( var (indentation, expected) in new[] { (IndentationType.NONE, "NONE"), (IndentationType.SUBITEMS, "SUBITEMS"), (IndentationType.TOTALS, "TOTALS") } )
                Assert.Equal(expected, (string)(await SentAsync(new EssGridPreferences { Indentation = indentation }))["indentation"]);

            foreach ( var (ancestor, expected) in new[] { (ZoomInAncestor.TOP, "top"), (ZoomInAncestor.BOTTOM, "bottom") } )
                Assert.Equal(expected, (string)(await SentAsync(new EssGridPreferences { ZoomIn = new EssGridPreferencesZoomIn { Ancestor = ancestor, Mode = ZoomInMode.CHILDREN } }))["zoomIn"]["ancestor"]);

            foreach ( var (mode, expected) in new[] { (ZoomInMode.CHILDREN, "children"), (ZoomInMode.DESCENDENTS, "descendents"), (ZoomInMode.BASE, "base") } )
                Assert.Equal(expected, (string)(await SentAsync(new EssGridPreferences { ZoomIn = new EssGridPreferencesZoomIn { Ancestor = ZoomInAncestor.TOP, Mode = mode } }))["zoomIn"]["mode"]);
        }

        [Fact(DisplayName = "SavedLayoutTests - Data_IsMadeNewEachTime_SoAChangeToItIsNotAChangeToTheLayout")]
        public async Task Data_IsMadeNewEachTime_SoAChangeToItIsNotAChangeToTheLayout()
        {
            using var stub = Stub();

            var layout = await (await GetCubeAsync(stub)).GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken);

            var data = layout.Data;

            data.Values[0][0] = "changed";
            data.Types.Clear();

            Assert.NotSame(data, layout.Data);
            Assert.Equal(string.Empty, layout.Data.Values[0][0]);
            Assert.Equal(3, layout.Data.Types.Count);
            Assert.Equal(ValueCells, layout.Data.Values.SelectMany(row => row));
        }

        [Fact(DisplayName = "SavedLayoutTests - ALayoutOfNoUser_IsAskedForWithoutOne_AndMarkedForTheUserWhoAsks")]
        public async Task ALayoutOfNoUser_IsAskedForWithoutOne_AndMarkedForTheUserWhoAsks()
        {
            using var stub = Stub(refuse: line => line.StartsWith($"GET {_layouts}/Nobody") ? (HttpStatusCode.OK, Layout("Nobody", user: "")) : line.StartsWith($"GET {_layouts}/Blank") ? (HttpStatusCode.OK, Layout("Blank", user: "  ")) : null);

            var cube = await GetCubeAsync(stub);

            foreach ( var name in new[] { "Nobody", "Blank" } )
            {
                // Each member is asked of a layout as it was read, as an answer to the one before would give the layout the user that the server answers with.
                foreach ( var (expected, call) in new (string Line, Func<IEssSavedLayout, Task> Call)[]
                {
                    ($"GET {_layouts}/{name} HTTP/1.1",                         layout => layout.GetDetailsAsync(TestContext.Current.CancellationToken)),
                    ($"GET {_run}/{name} HTTP/1.1",                             layout => layout.GetGridAsync(TestContext.Current.CancellationToken)),
                    ($"PUT {_layouts}/{name} HTTP/1.1",                         layout => layout.UpdateAsync(Grid(cube), cancellationToken: TestContext.Current.CancellationToken)),
                    ($"DELETE {_layouts}/{name} HTTP/1.1",                      layout => layout.DeleteAsync(TestContext.Current.CancellationToken)),

                    // The layout has no user, so nothing says whose it is, and the mark is the server's to make for the user who asks.
                    ($"POST {_layouts}/{name}/actions/markDefault HTTP/1.1",    layout => layout.MarkAsUserDefaultAsync(TestContext.Current.CancellationToken))
                } )
                {
                    var layout = await cube.GetSavedLayoutAsync(name, cancellationToken: TestContext.Current.CancellationToken);

                    await call(layout);

                    Assert.Equal(expected, RequestLine(stub.Requests.Last()));
                }
            }
        }

        [Fact(DisplayName = "SavedLayoutTests - MarkAsCubeDefaultAsync_WhenTheAnswerLeavesOutTheHeader_KeepsTheMarkOfTheUserTheLayoutHad")]
        public async Task MarkAsCubeDefaultAsync_WhenTheAnswerLeavesOutTheHeader_KeepsTheMarkOfTheUserTheLayoutHad()
        {
            using var stub = Stub();

            // The layout was listed, as the default of its user, and has not been read since.
            var layout = (await (await GetCubeAsync(stub)).GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).First();

            Assert.True(layout.IsUserDefault);
            Assert.False(layout.IsCubeDefault);

            stub.ResponseProvider = Wrap(stub.ResponseProvider, line => line.Contains("/actions/markDefault") ? (HttpStatusCode.OK, "{}") : null);

            await layout.MarkAsCubeDefaultAsync(TestContext.Current.CancellationToken);

            Assert.True(layout.IsUserDefault);
            Assert.True(layout.IsCubeDefault);
        }

        [Fact(DisplayName = "SavedLayoutTests - GetSavedLayoutsAsync_AndTheDimensionsOfALayout_LeaveOutTheEntriesThatAreNull")]
        public async Task GetSavedLayoutsAsync_AndTheDimensionsOfALayout_LeaveOutTheEntriesThatAreNull()
        {
            var held = JObject.Parse(Layout("Held"));

            held["spec"]["grid"]["dimensions"] = new JArray(JValue.CreateNull(), ((JArray)held["spec"]["grid"]["dimensions"])[0]);

            using var stub = Stub(refuse: line =>
                line == $"GET {_layouts} HTTP/1.1" ? (HttpStatusCode.OK, @"{""items"":[null,{""name"":""First"",""user"":""admin"",""userDefault"":false,""dbDefault"":false}]}") :
                line.StartsWith($"GET {_layouts}/Held") ? (HttpStatusCode.OK, held.ToString()) : null);

            var cube = await GetCubeAsync(stub);

            Assert.Equal(new[] { "First" }, (await cube.GetSavedLayoutsAsync(cancellationToken: TestContext.Current.CancellationToken)).Select(layout => layout.Name));
            Assert.Equal(new[] { "Year" }, (await cube.GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken)).Dimensions.Select(dimension => dimension.Name));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_TypesTheCellsFromTheirValues_SoAMemberInABlankCell_AndARowWithoutTypes_AreNotLost")]
        public async Task CreateSavedLayoutAsync_TypesTheCellsFromTheirValues_SoAMemberInABlankCell_AndARowWithoutTypes_AreNotLost()
        {
            using var stub = Stub();

            // "Profit" was written into a cell that is typed as blank, and the last row was added without types: the server would pass over both.
            var sent = await SentCellsAsync(stub, 3, new EssGridPreferences(),
                values: new() { "", "Sales", "Profit", "East", "10", "", "West", "#Missing", "20" },
                types:  new() { "7", "0", "7", "0", "2", "7" });

            Assert.Equal(@"[["""",""Sales"",""Profit""],[""East"",""10"",""""],[""West"",""#Missing"",""20""]]", Compact(sent["values"]));
            Assert.Equal(@"[[""7"",""0"",""0""],[""0"",""2"",""7""],[""0"",""2"",""2""]]", Compact(sent["types"]));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_KeepsWhatTheGridsTypesSay_WhereAValueCannotSayIt")]
        public async Task CreateSavedLayoutAsync_KeepsWhatTheGridsTypesSay_WhereAValueCannotSayIt()
        {
            using var stub = Stub();

            // A number that the grid types as a member is the name of one, and an empty cell that it types as data is a missing value.
            var sent = await SentCellsAsync(stub, 2, new EssGridPreferences(),
                values: new() { "", "Sales", "100", "" },
                types:  new() { "7", "0", "0", "2" });

            Assert.Equal(@"[[""7"",""0""],[""0"",""2""]]", Compact(sent["types"]));
        }

        [Fact(DisplayName = "SavedLayoutTests - UpdateAsync_ForAGridWithNoTypes_AndValuesThatAreNull_SendsTypes_AndEmptyTextForTheNulls")]
        public async Task UpdateAsync_ForAGridWithNoTypes_AndValuesThatAreNull_SendsTypes_AndEmptyTextForTheNulls()
        {
            using var stub = Stub();

            var cube   = await GetCubeAsync(stub);
            var layout = await cube.GetSavedLayoutAsync("Held", cancellationToken: TestContext.Current.CancellationToken);
            var grid   = cube.GetGrid();

            grid.Preferences = new EssGridPreferences();
            grid.Slice       = new EssGridSlice { Columns = 2, Rows = 2 };
            grid.Slice.Data.Ranges.Add(new EssGridRange { Start = 0, End = 3, Values = new List<string> { null, "Sales", "East", null }, Types = null });

            await layout.UpdateAsync(grid, cancellationToken: TestContext.Current.CancellationToken);

            var data = (JObject)JObject.Parse(Body(stub.Requests.Single(request => request.StartsWith("PUT "))))["spec"]["grid"]["data"];

            Assert.Equal(@"[["""",""Sales""],[""East"",""""]]", Compact(data["values"]));
            Assert.Equal(@"[[""7"",""0""],[""0"",""7""]]", Compact(data["types"]));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_TypesTextInTheDataBlockAsDataOrAsAnEmptyCell_AndNeverAsAMemberOrAComment")]
        public async Task CreateSavedLayoutAsync_TypesTextInTheDataBlockAsDataOrAsAnEmptyCell_AndNeverAsAMemberOrAComment()
        {
            using var stub = Stub();

            var sent = await SentCellsAsync(stub, 5, new EssGridPreferences(),
                values: new() { "", "Sales", "Profit", "COGS", "Margin", "East", "1", "2", "3", "4", "West", "a note", "a note", "a note", "a note" },
                types:  new() { "7", "0", "0", "0", "0", "0", "2", "2", "2", "2", "0", "0", "3", "2", "7" });

            Assert.Equal(@"[""West"","""","""",""a note"",""""]", Compact(sent["values"][2]));
            Assert.Equal(@"[""0"",""7"",""7"",""2"",""7""]", Compact(sent["types"][2]));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_DoesNotTakeTheTextOfACellTypedAsDataForAMember_EvenInTheFirstDataCell")]
        public async Task CreateSavedLayoutAsync_DoesNotTakeTheTextOfACellTypedAsDataForAMember_EvenInTheFirstDataCell()
        {
            using var stub = Stub();

            // "Approved" is the text of a text measure, in the first cell of the data: taken for a member, it would push the data block past it, and the server would be asked for a member of that name.
            var sent = await SentCellsAsync(stub, 3, new EssGridPreferences(),
                values: new() { "", "Status", "Sales", "Jan", "Approved", "100", "Feb", "a note", "200" },
                types:  new() { "7", "0", "0", "0", "2", "2", "0", "7", "2" });

            Assert.Equal(@"[[""7"",""0"",""0""],[""0"",""2"",""2""],[""0"",""7"",""2""]]", Compact(sent["types"]));
            Assert.Equal(@"[""Jan"",""Approved"",""100""]", Compact(sent["values"][1]));
            Assert.Equal(@"[""Feb"","""",""200""]", Compact(sent["values"][2]));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_SendsAComment_WhereverItIs_AsAnEmptyCell_AndAnApostropheAsAMemberWhateverTheType")]
        public async Task CreateSavedLayoutAsync_SendsAComment_WhereverItIs_AsAnEmptyCell_AndAnApostropheAsAMemberWhateverTheType()
        {
            using var stub = Stub();

            // A title above the columns and a note in the first data cell, which the grid types as comments, and a member written with an apostrophe into a cell typed as data.
            var sent = await SentCellsAsync(stub, 3, new EssGridPreferences(),
                values: new() { "a title", "Sales", "Profit", "'100", "a note", "5", "East", null, "6" },
                types:  new() { "3", "0", "0", "2", "3", "2", "0", "2", "2" });

            Assert.Equal(@"[["""",""Sales"",""Profit""],[""'100"","""",""5""],[""East"","""",""6""]]", Compact(sent["values"]));
            Assert.Equal(@"[[""7"",""0"",""0""],[""0"",""7"",""2""],[""0"",""2"",""2""]]", Compact(sent["types"]));
        }

        [Fact(DisplayName = "SavedLayoutTests - CreateSavedLayoutAsync_TakesTheMissingLabelOfTheGridsPreferences_OrOfTheServersDefaults_ForData")]
        public async Task CreateSavedLayoutAsync_TakesTheMissingLabelOfTheGridsPreferences_OrOfTheServersDefaults_ForData()
        {
            using var stub = Stub();

            int Asked() => stub.Requests.Count(request => RequestLine(request) == $"GET {_base}/preferences/grid HTTP/1.1");

            // A grid that has preferences is typed with their label, and the server is not asked for its own.
            var own = await SentCellsAsync(stub, 2, new EssGridPreferences { MissingText = "n.a." },
                values: new() { "", "Sales", "East", "n.a." }, types: null);

            Assert.Equal(@"[[""7"",""0""],[""0"",""2""]]", Compact(own["types"]));
            Assert.Equal(0, Asked());

            // A grid that has none is typed with the label of the default preferences of the server, which the library asks for.
            var defaults = await SentCellsAsync(stub, 2, preferences: null,
                values: new() { "", "Sales", "East", "N/A" }, types: null);

            Assert.Equal(@"[[""7"",""0""],[""0"",""2""]]", Compact(defaults["types"]));
            Assert.Equal(1, Asked());
        }

        #endregion

        #region Helpers

        /// <summary>
        /// The values of the cells of the grid that these tests save and run, a row after another: the point of view across, the column dimension's member under it, and
        /// the row dimension's member beside the datum.
        /// </summary>
        private static readonly List<string> ValueCells  = new() { "", "Product", "Market", "Scenario", "", "Measures", "", "", "Year", "105522.0", "", "" };
        private static readonly List<string> TypeCells   = new() { "7", "0", "0", "0", "7", "0", "7", "7", "0", "2", "7", "7" };
        private static readonly List<string> StatusCells = new() { "0", "268435475", "402653203", "536870923", "0", "134217739", "0", "0", "135", "1", "0", "0" };
        private static readonly List<string> EnumCells   = Enumerable.Repeat(string.Empty, 12).ToList();
        private static readonly List<string> TextCells   = Enumerable.Repeat<string>(null, 12).ToList();

        /// <summary>
        /// Saves a layout from a grid of the given cells and preferences, and returns the cells that were sent.
        /// </summary>
        private static async Task<JObject> SentCellsAsync( LoopbackEssbaseStub stub, int columns, EssGridPreferences preferences, List<string> values, List<string> types )
        {
            var cube = await GetCubeAsync(stub);
            var grid = cube.GetGrid();

            grid.Preferences = preferences;
            grid.Slice       = new EssGridSlice { Columns = columns, Rows = values.Count / columns };
            grid.Slice.Data.Ranges.Add(new EssGridRange { Start = 0, End = values.Count - 1, Values = values, Types = types });

            await cube.CreateSavedLayoutAsync("Made", grid, cancellationToken: TestContext.Current.CancellationToken);

            return (JObject)JObject.Parse(Body(stub.Requests.Last(request => request.StartsWith("POST "))))["spec"]["grid"]["data"];
        }

        /// <summary>
        /// Cuts a list of cells into rows, as a layout holds them.
        /// </summary>
        private static JArray Rows( List<string> cells, int columns ) =>
            new JArray(cells.Select((cell, index) => (cell, row: index / columns)).GroupBy(pair => pair.row).Select(group => new JArray(group.Select(pair => pair.cell))));

        private static string Compact( JToken token ) => token.ToString(Newtonsoft.Json.Formatting.None);

        /// <summary>
        /// Gives a grid of the cube as the server answers a default grid, which a layout is saved from: Year down the side, Measures across the top, and a point of view of the others.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static IEssGrid Grid( IEssCube cube )
        {
            var grid = cube.GetGrid();

            // A grid that an operation was done on has preferences, so a save of it makes no request but its own.
            grid.Preferences = new EssGridPreferences();
            grid.Alias       = "Default";
            grid.Dimensions  = new List<EssGridDimension>
            {
                new() { Name = "Year",     Row = -1, Column = 0,  Pov = string.Empty },
                new() { Name = "Measures", Row = 1,  Column = -1, Pov = string.Empty },
                new() { Name = "Product",  Row = -1, Column = -1, Pov = "Product" },
                new() { Name = "Market",   Row = -1, Column = -1, Pov = "Market" },
                new() { Name = "Scenario", Row = -1, Column = -1, Pov = "Scenario" }
            };

            grid.Slice = new EssGridSlice { Columns = 4, Rows = 3 };
            grid.Slice.Data.Ranges.Add(new EssGridRange
            {
                Start       = 0,
                End         = 11,
                Values      = ValueCells.ToList(),
                Types       = TypeCells.ToList(),
                Texts       = TextCells.ToList(),
                DataFormats = new List<string>(),
                Statuses    = StatusCells.ToList(),
                Filters     = new List<string>(),
                EnumIds     = EnumCells.ToList()
            });

            return grid;
        }

        /// <summary>
        /// Gives a layout as the server answers it for the layout by its name, for a save, a change and a mark.
        /// </summary>
        /// <param name="name">The name of the layout.</param>
        /// <param name="user">The user whose layout it is.</param>
        /// <param name="description">The description, or null for none.</param>
        /// <param name="userDefault">Whether it is marked as the default of its user.</param>
        /// <param name="databaseDefault">Whether it is marked as the default of the cube.</param>
        /// <param name="spec">Whether the layout has a spec at all.</param>
        /// <param name="preferences">Whether the layout has the preferences, all of them different from a new set of grid preferences.</param>
        /// <param name="saved">The preferences that the layout holds, instead of those that <paramref name="preferences"/> asks for.</param>
        private static string Layout( string name, string user = "admin", string description = "The description", bool userDefault = false, bool databaseDefault = false, bool spec = true, bool preferences = true, JObject saved = null )
        {
            var layout = new JObject
            {
                ["header"] = new JObject { ["name"] = name, ["user"] = user, ["databaseDefault"] = databaseDefault, ["userDefault"] = userDefault, ["session"] = false }
            };

            if ( !spec )
                return layout.ToString();

            var grid = new JObject
            {
                ["alias"]      = "Default",
                ["dimensions"] = new JArray(
                    new JObject { ["name"] = "Year",     ["page"] = 0, ["hidden"] = false, ["expanded"] = false, ["axis"] = "Row",    ["position"] = 0 },
                    new JObject { ["name"] = "Measures", ["page"] = 0, ["hidden"] = false, ["expanded"] = false, ["axis"] = "Column", ["position"] = 0 },
                    new JObject { ["name"] = "Product",  ["page"] = 0, ["hidden"] = false, ["expanded"] = false, ["axis"] = "POV",    ["position"] = 0 },
                    new JObject { ["name"] = "Market",   ["page"] = 0, ["hidden"] = true,  ["expanded"] = false, ["axis"] = "POV",    ["position"] = 1 },
                    new JObject { ["name"] = "Scenario", ["displayName"] = "Scen", ["page"] = 2, ["hidden"] = false, ["expanded"] = true, ["axis"] = "POV", ["position"] = 2 }),
                ["data"]       = new JObject
                {
                    ["values"]      = Rows(ValueCells, 4),
                    ["types"]       = Rows(TypeCells, 4),
                    ["texts"]       = Rows(TextCells, 4),
                    ["dataFormats"] = new JArray(),
                    ["statuses"]    = Rows(StatusCells, 4),
                    ["filters"]     = new JArray(),
                    ["enumIds"]     = Rows(EnumCells, 4)
                }
            };

            var body = new JObject { ["grid"] = grid };

            if ( description is not null )
                body["description"] = description;

            if ( saved is not null )
                body["preferences"] = saved;
            else if ( preferences )
                body["preferences"] = new JObject
                {
                    ["indentation"]             = "TOTALS",
                    ["rowSuppression"]          = Suppression(missing: true, zero: true),
                    ["columnSuppression"]       = Suppression(missing: true, error: true),
                    ["cellText"]                = false,
                    ["zoomIn"]                  = new JObject { ["ancestor"] = "bottom", ["mode"] = "base" },
                    ["navigate"]                = false,
                    ["includeSelection"]        = false,
                    ["repeatMemberLabels"]      = false,
                    ["withinSelectedGroup"]     = true,
                    ["removeUnSelectedGroup"]   = true,
                    ["includeDescriptionLabel"] = true,
                    ["missingText"]             = "--",
                    ["noAccessText"]            = "NA",
                    ["maxRows"]                 = 7,
                    ["formulaRetention"]        = new JObject { ["comments"] = true, ["zoom"] = true, ["focus"] = true, ["retrive"] = true, ["fill"] = true }
                };

            layout["spec"] = body;

            return layout.ToString();
        }

        private static JObject Suppression( bool missing = false, bool zero = false, bool error = false ) => new JObject
        {
            ["missing"] = missing, ["invalid"] = false, ["derived"] = false, ["zero"] = zero, ["underScore"] = false, ["noAccess"] = false, ["emptyBlocks"] = false, ["error"] = error
        };

        /// <summary>
        /// Gives the grid that the server answers a run with.
        /// </summary>
        private static string RunAnswer() => new JObject
        {
            ["alias"]      = "Default",
            ["dimensions"] = new JArray(
                new JObject { ["name"] = "Year",     ["row"] = -1, ["column"] = 0,  ["pov"] = "" },
                new JObject { ["name"] = "Measures", ["row"] = 1,  ["column"] = -1, ["pov"] = "" },
                new JObject { ["name"] = "Product",  ["row"] = -1, ["column"] = -1, ["pov"] = "Product" },
                new JObject { ["name"] = "Market",   ["row"] = -1, ["column"] = -1, ["pov"] = "Market" },
                new JObject { ["name"] = "Scenario", ["row"] = -1, ["column"] = -1, ["pov"] = "Scenario" }),
            ["slice"]      = new JObject
            {
                ["columns"] = 4,
                ["rows"]    = 3,
                ["data"]    = new JObject { ["ranges"] = new JArray(new JObject { ["start"] = 0, ["end"] = 11, ["values"] = new JArray(ValueCells), ["types"] = new JArray(TypeCells), ["statuses"] = new JArray(StatusCells) }) }
            }
        }.ToString();

        /// <summary>
        /// Gets a server for the stub.
        /// </summary>
        private static IEssServer GetServer( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        /// <summary>
        /// Gets the cube Basic of the application Sample from the stub.
        /// </summary>
        private static async Task<IEssCube> GetCubeAsync( LoopbackEssbaseStub stub ) =>
            await (await GetServer(stub).GetApplicationAsync("Sample", TestContext.Current.CancellationToken)).GetCubeAsync("Basic", TestContext.Current.CancellationToken);

        /// <summary>
        /// Returns the request line of a request with the path as the server reads it, which is not as it was written to the wire.
        /// </summary>
        private static string RequestLine( string request ) => Uri.UnescapeDataString(RawRequestLine(request));

        /// <summary>
        /// Returns the request line of a request as it arrived.
        /// </summary>
        private static string RawRequestLine( string request ) => request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal));

        /// <summary>
        /// Returns the body of a request as it arrived.
        /// </summary>
        private static string Body( string request ) => request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

        /// <summary>
        /// Gives the value of a parameter of a request line's query, or null if it has none.
        /// </summary>
        private static string QueryOf( string requestLine, string name )
        {
            var query = requestLine.Split(' ')[1].Split('?').Skip(1).FirstOrDefault();

            return query?.Split('&').Select(pair => pair.Split('=')).Where(pair => pair[0] == name).Select(pair => Uri.UnescapeDataString(pair[1])).FirstOrDefault();
        }

        /// <summary>
        /// Gives a provider of answers that answers what the first one gives, and what the second one gives for the others.
        /// </summary>
        private static Func<string, (HttpStatusCode StatusCode, string Body)?> Wrap( Func<string, (HttpStatusCode StatusCode, string Body)?> inner, Func<string, (HttpStatusCode StatusCode, string Body)?> first ) =>
            line => first(line) ?? inner(line);

        /// <summary>
        /// Starts a stub that answers as the server does for the application Sample and its cube Basic, for the layouts of the cube, which are First (of admin, marked as the
        /// default of its user) and Second (of bob, marked as the default of the cube) in the order that the server lists them, and for the layout of any name that it is asked
        /// for, and answers what the function gives it a different answer for.
        /// </summary>
        /// <param name="refuse">Gives the status and the body to answer a request line with, or null to answer as the stub does.</param>
        private static LoopbackEssbaseStub Stub( Func<string, (HttpStatusCode StatusCode, string Body)?> refuse = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                if ( refuse?.Invoke(requestLine) is { } answer )
                    return answer;

                var parts = requestLine.Split(' ');
                var path  = parts[1].Split('?')[0];
                var user  = QueryOf(requestLine, "user");

                switch ( parts[0] )
                {
                    case "GET":
                        if ( path == _root || path == _base + "/applications/SAMPLE" )
                            return (HttpStatusCode.OK, new JObject { ["name"] = path.Substring(path.LastIndexOf('/') + 1), ["status"] = "started" }.ToString());

                        // The default grid preferences, which have a missing label of the server's own.
                        if ( path == _base + "/preferences/grid" )
                            return (HttpStatusCode.OK, @"{""indentation"":""SUBITEMS"",""missingText"":""N/A"",""noAccessText"":""#No Access"",""rowSupression"":{},""columnSupression"":{},""formulaRetention"":{},""zoomIn"":{""ancestor"":""top"",""mode"":""children""}}");

                        if ( path == _root + "/databases/Basic" )
                            return (HttpStatusCode.OK, @"{""name"":""Basic"",""type"":""BSO"",""status"":""started""}");

                        // The layouts as the server lists them, which is without their descriptions, their grids and their preferences.
                        if ( path == _layouts )
                            return (HttpStatusCode.OK, new JObject
                            {
                                ["items"] = new JArray(
                                    new JObject { ["name"] = "First",  ["user"] = "admin", ["userDefault"] = true,  ["dbDefault"] = false },
                                    new JObject { ["name"] = "Second", ["user"] = "bob",   ["userDefault"] = false, ["dbDefault"] = true }),
                                ["count"] = 2, ["totalResults"] = 2
                            }.ToString());

                        // A layout by the name and the user it is asked for.
                        if ( path.StartsWith(_layouts + "/") )
                            return (HttpStatusCode.OK, Layout(Uri.UnescapeDataString(path.Substring(_layouts.Length + 1)), user: user ?? "admin"));

                        if ( path.StartsWith(_run + "/") )
                            return (HttpStatusCode.OK, RunAnswer());

                        break;

                    // The server answers a save with the layout that it saved, and a mark with the layout as it is marked.
                    case "POST":
                        return path.EndsWith("/actions/markDefault")
                            ? (HttpStatusCode.OK, Layout(Uri.UnescapeDataString(path.Substring(_layouts.Length + 1).Split('/')[0]), userDefault: true))
                            : (HttpStatusCode.OK, Layout("Made"));

                    // A change clears the marks of the layout.
                    case "PUT":
                        return (HttpStatusCode.OK, Layout(Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1)), user: user ?? "admin", description: "changed"));

                    case "DELETE":
                        return (HttpStatusCode.NoContent, string.Empty);
                }

                return null;
            }
        };

        #endregion
    }
}
