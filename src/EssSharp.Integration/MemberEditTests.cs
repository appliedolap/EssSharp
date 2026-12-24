using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;

using EssSharp.Integration.Setup;

using Xunit;

namespace EssSharp.Integration
{
    /// <summary>
    /// Tests collection definition with <see cref="CollectionPriorityAttribute" /> for <see cref="TestCollectionOrderer" />
    /// </summary>
    [CollectionDefinition(nameof(MemberEditTests), DisableParallelization = true), CollectionPriority(13)]
    public class MemberEditTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Adding members to a cube's outline, updating them, and deleting them, against Essbase: members added to Demo.Basic's Market dimension are
    /// found in the outline with the position and properties they were given, a batch can add a member under one it adds before,
    /// and the server's refusals are told from its warnings and from its refusal of a whole batch. Each test removes the members it
    /// added, even when it fails, so the outline is left as it was found.
    /// </summary>
    [Collection(nameof(MemberEditTests)), Trait("type", "execute")]
    public class MemberEditTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public MemberEditTests( ITestOutputHelper output ) : base(output) { }

        private const string ApplicationName = @"Demo";
        private const string CubeName        = @"Basic";
        private const string Dimension       = @"Market";
        private const string DenseDimension  = @"Scenario";

        private const string Atlantis = @"EssSharp Atlantis";
        private const string Lemuria  = @"EssSharp Lemuria";
        private const string Branch   = @"EssSharp Branch";
        private const string Leaf     = @"EssSharp Leaf & Co";
        private const string Stored   = @"EssSharp Stored";
        private const string Calc     = @"EssSharp Calc";

        // Every member the tests add, descendants before ancestors, so that deleting those found leaves nothing behind.
        private static readonly string[] AddedMembers = { Leaf, Calc, Stored, Branch, Lemuria, Atlantis };

        [Fact(DisplayName = @"MemberEditTests - 01 - Essbase_Member_IsAddedUnderItsParentAndDeleted"), Priority(01)]
        public async Task Essbase_Member_IsAddedUnderItsParentAndDeleted()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                var result = await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension) }, EssRestructureOption.PRESERVE_ALL_DATA, TestContext.Current.CancellationToken);

                Assert.Empty(result.Warnings);

                var member = await cube.GetMemberAsync(Atlantis, EssMemberFields.name | EssMemberFields.parentName | EssMemberFields.dimensionName | EssMemberFields.generationNumber, TestContext.Current.CancellationToken);

                Assert.Equal(Atlantis, member.Name);
                Assert.Equal(Dimension, member.ParentName);
                Assert.Equal(Dimension, member.DimensionName);
                Assert.Equal(2, member.GenerationNumber);

                // The outline XML holds it too, as a child of the dimension's top member.
                var element = MemberElement(await OutlineAsync(cube), Atlantis);

                Assert.Equal(Dimension, (string)element.Parent.Attribute(@"name"));

                var deleted = await cube.DeleteMembersAsync(new[] { Atlantis }, EssRestructureOption.PRESERVE_ALL_DATA, TestContext.Current.CancellationToken);

                Assert.Empty(deleted.Warnings);

                var (found, _) = await cube.TryGetMemberAsync(Atlantis, cancellationToken: TestContext.Current.CancellationToken);

                Assert.False(found);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 02 - Essbase_Member_IsAddedFirstOrAfterItsPreviousSibling"), Priority(02)]
        public async Task Essbase_Member_IsAddedFirstOrAfterItsPreviousSibling()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                var original = await ChildrenAsync(cube, Dimension);

                // A member given no previous sibling is the parent's first child.
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension) }, cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(original.Prepend(Atlantis), await ChildrenAsync(cube, Dimension));

                // One given a previous sibling follows it.
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Lemuria, Dimension, previousSibling: original[0]) }, cancellationToken: TestContext.Current.CancellationToken);

                Assert.Equal(original.Take(1).Append(Lemuria).Concat(original.Skip(1)).Prepend(Atlantis), await ChildrenAsync(cube, Dimension));
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 03 - Essbase_Members_AreAddedWithTheirPropertiesAndUnderMembersTheSameBatchAdds"), Priority(03)]
        public async Task Essbase_Members_AreAddedWithTheirPropertiesAndUnderMembersTheSameBatchAdds()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                // A label-only member, and one that calculates and stores its value, need children, so the batch adds them under it. One member's name needs escaping in XML.
                await cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Branch, Dimension)
                    {
                        Aliases     = new Dictionary<string, string> { [@"Default"] = @"Test Branch" },
                        Comment     = @"Added by a test",
                        DataStorage = EssMemberDataStorage.LabelOnly,
                        Udas        = { @"EssSharpUda" }
                    },
                    new EssMemberCreationOptions(Leaf, Branch) { Consolidation = @"-", DataStorage = EssMemberDataStorage.NeverShare },
                    new EssMemberCreationOptions(Stored, Branch) { DataStorage = EssMemberDataStorage.DynamicCalcAndStore },
                    new EssMemberCreationOptions(Calc, Stored) { DataStorage = EssMemberDataStorage.DynamicCalc, Formula = @"1+1;" }
                }, cancellationToken: TestContext.Current.CancellationToken);

                var fields = EssMemberFields.name | EssMemberFields.parentName | EssMemberFields.consolidation | EssMemberFields.dataStorageType | EssMemberFields.formula | EssMemberFields.aliases | EssMemberFields.uda;

                var branch = await cube.GetMemberAsync(Branch, fields, TestContext.Current.CancellationToken);
                var stored = await cube.GetMemberAsync(Stored, fields, TestContext.Current.CancellationToken);
                var calc   = await cube.GetMemberAsync(Calc,   fields, TestContext.Current.CancellationToken);
                var leaf   = await cube.GetMemberAsync(Leaf,   fields, TestContext.Current.CancellationToken);

                Assert.Equal(@"LABELONLY", branch.DataStorageType);
                Assert.Equal(@"Test Branch", branch.Aliases[@"Default"]);
                Assert.Equal(new[] { @"EssSharpUda" }, branch.Uda);
                Assert.Equal(Branch, stored.ParentName);
                Assert.Equal(@"DYNAMICCALCANDSTORE", stored.DataStorageType);
                Assert.Equal(Stored, calc.ParentName);
                Assert.Equal(@"DYNAMICCALC", calc.DataStorageType);
                Assert.Equal(@"1+1;", calc.Formula);
                Assert.Equal(Branch, leaf.ParentName);
                Assert.Equal(@"-", leaf.Consolidation);
                Assert.Equal(@"NEVERSHARE", leaf.DataStorageType);

                // A member's comment is not a property of the member object, so it is read from the outline XML, with its other properties.
                var outline = await OutlineAsync(cube);

                Assert.Equal(@"Added by a test", (string)MemberElement(outline, Branch).Attribute(@"comment"));
                Assert.Equal(Branch, (string)MemberElement(outline, Leaf).Parent.Attribute(@"name"));
                Assert.Equal(@"-", (string)MemberElement(outline, Leaf).Attribute(@"Consolidation"));
                Assert.Equal(@"Test Branch", (string)MemberElement(outline, Branch).Element(@"Alias"));
                Assert.Equal(@"EssSharpUda", (string)MemberElement(outline, Branch).Element(@"UDA"));

                // Deleting the top of the branch deletes the branch.
                await cube.DeleteMembersAsync(new[] { Branch }, cancellationToken: TestContext.Current.CancellationToken);

                foreach (var name in new[] { Branch, Leaf, Stored, Calc })
                    Assert.False((await cube.TryGetMemberAsync(name, cancellationToken: TestContext.Current.CancellationToken)).result, $@"The outline still has ""{name}"".");
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 04 - Essbase_AddMembers_ThrowsForAnEditTheServerRefusesAndKeepsTheEditsBeforeIt"), Priority(04)]
        public async Task Essbase_AddMembers_ThrowsForAnEditTheServerRefusesAndKeepsTheEditsBeforeIt()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                var refused = await Assert.ThrowsAsync<EssOutlineEditException>(() => cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Atlantis, Dimension),
                    new EssMemberCreationOptions(Lemuria, @"NoSuchParent")
                }, cancellationToken: TestContext.Current.CancellationToken));

                TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                // The server names the parent it did not find, and the member it could not add under it.
                Assert.Contains(@"NoSuchParent", refused.Message);
                Assert.Contains(Lemuria, refused.Message);

                // The exception carries what the server said, and that one member was added before it refused the other.
                Assert.NotEmpty(refused.Result.Errors);
                Assert.Equal(1, refused.Result.MembersAdded);

                // It stops at the edit it refused: the one before it was made, which the server does not undo.
                Assert.True((await cube.TryGetMemberAsync(Atlantis, cancellationToken: TestContext.Current.CancellationToken)).result);
                Assert.False((await cube.TryGetMemberAsync(Lemuria, cancellationToken: TestContext.Current.CancellationToken)).result);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 05 - Essbase_AddMembers_WarnsForAMemberTheOutlineHasAndLeavesItAsItIs"), Priority(05)]
        public async Task Essbase_AddMembers_WarnsForAMemberTheOutlineHasAndLeavesItAsItIs()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension) { Consolidation = @"-" } }, cancellationToken: TestContext.Current.CancellationToken);

                // Adding it again, with other properties, is not an error: the server skips it, says so, and still adds the rest.
                var result = await cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Atlantis, Dimension) { Consolidation = @"+" },
                    new EssMemberCreationOptions(Lemuria, Dimension)
                }, cancellationToken: TestContext.Current.CancellationToken);

                TestContext.Current.TestOutputHelper?.WriteLine($@"Warned: {string.Join(" ", result.Warnings)}");

                // Two members went up and one was added: the other is the one the warning explains.
                Assert.Equal(1, result.MembersAdded);

                var warning = Assert.Single(result.Warnings);

                Assert.Equal(EssOutlineEditSeverity.Warning, warning.Severity);
                Assert.Contains(@"already exist", warning.Text);
                Assert.Contains(Atlantis, warning.Text);

                Assert.Equal(@"-", (string)MemberElement(await OutlineAsync(cube), Atlantis).Attribute(@"Consolidation"));
                Assert.True((await cube.TryGetMemberAsync(Lemuria, cancellationToken: TestContext.Current.CancellationToken)).result);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 06 - Essbase_AddMembers_ThrowsForABatchTheOutlineCannotHoldAndAddsNoneOfIt"), Priority(06)]
        public async Task Essbase_AddMembers_ThrowsForABatchTheOutlineCannotHoldAndAddsNoneOfIt()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                // A label-only member with no children cannot be in an outline, and the server finds that only when it has made every edit.
                var refused = await Assert.ThrowsAsync<EssOutlineEditException>(() => cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Atlantis, Dimension),
                    new EssMemberCreationOptions(Lemuria, Dimension) { DataStorage = EssMemberDataStorage.LabelOnly }
                }, cancellationToken: TestContext.Current.CancellationToken));

                TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                Assert.StartsWith(@"Unable to add members to cube", refused.Message);

                // The result says that nothing was applied.
                Assert.Equal((0, 0), (refused.Result.MembersAdded, refused.Result.MembersDeleted));
                Assert.NotEmpty(refused.Result.Errors);

                // None of the batch was applied, not even the member that was fine.
                Assert.False((await cube.TryGetMemberAsync(Atlantis, cancellationToken: TestContext.Current.CancellationToken)).result);
                Assert.False((await cube.TryGetMemberAsync(Lemuria, cancellationToken: TestContext.Current.CancellationToken)).result);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 07 - Essbase_DeleteMembers_ThrowsForAMemberTheOutlineLacksAndKeepsTheDeletionsBeforeIt"), Priority(07)]
        public async Task Essbase_DeleteMembers_ThrowsForAMemberTheOutlineLacksAndKeepsTheDeletionsBeforeIt()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension), new EssMemberCreationOptions(Lemuria, Dimension) }, cancellationToken: TestContext.Current.CancellationToken);

                var refused = await Assert.ThrowsAsync<EssOutlineEditException>(() => cube.DeleteMembersAsync(new[] { Atlantis, @"NoSuchMember", Lemuria }, cancellationToken: TestContext.Current.CancellationToken));

                TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                Assert.StartsWith(@"Unable to delete members from cube", refused.Message);
                Assert.Contains(@"NoSuchMember", refused.Message);
                Assert.True(refused.Result.MembersDeleted >= 1, @"The result does not count the member deleted before the refusal.");

                // The member before the one the outline lacks was deleted. The server went on to the one after it, which this does not rely on.
                Assert.False((await cube.TryGetMemberAsync(Atlantis, cancellationToken: TestContext.Current.CancellationToken)).result);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 08 - Essbase_DeleteMembers_ThrowsForAMemberNamedAfterItsAncestorAndKeepsTheDeletionBeforeIt"), Priority(08)]
        public async Task Essbase_DeleteMembers_ThrowsForAMemberNamedAfterItsAncestorAndKeepsTheDeletionBeforeIt()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Branch, Dimension) { DataStorage = EssMemberDataStorage.LabelOnly },
                    new EssMemberCreationOptions(Leaf, Branch)
                }, cancellationToken: TestContext.Current.CancellationToken);

                // Deleting the branch deletes its member, which the batch then reaches and the server refuses as missing.
                var refused = await Assert.ThrowsAsync<EssOutlineEditException>(() => cube.DeleteMembersAsync(new[] { Branch, Leaf }, cancellationToken: TestContext.Current.CancellationToken));

                TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                Assert.Contains(Leaf, refused.Message);
                Assert.Equal(1, refused.Result.MembersDeleted);

                foreach (var name in new[] { Branch, Leaf })
                    Assert.False((await cube.TryGetMemberAsync(name, cancellationToken: TestContext.Current.CancellationToken)).result, $@"The outline still has ""{name}"".");
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 09 - Essbase_AddMembers_KeepsTheDataTheCubeHolds"), Priority(09)]
        public async Task Essbase_AddMembers_KeepsTheDataTheCubeHolds()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                var before = await DataAsync(cube);

                // The cube holds data, or this would show nothing.
                Assert.DoesNotContain(@"#Missing", before);

                // Adding a member to a sparse dimension and to a dense one restructure the cube differently, and the data is read again after
                // each add and each delete, with no restructure option and with the one that names keeping all the data.
                foreach (var parent in new[] { Dimension, DenseDimension })
                {
                    foreach (var option in new EssRestructureOption?[] { null, EssRestructureOption.PRESERVE_ALL_DATA })
                    {
                        await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, parent) }, option, TestContext.Current.CancellationToken);

                        Assert.True(before.SequenceEqual(await DataAsync(cube)), $@"The data changed after adding a member to {parent} with {option?.ToString() ?? "no restructure option"}.");

                        await cube.DeleteMembersAsync(new[] { Atlantis }, option, TestContext.Current.CancellationToken);

                        Assert.True(before.SequenceEqual(await DataAsync(cube)), $@"The data changed after deleting a member from {parent} with {option?.ToString() ?? "no restructure option"}.");
                    }
                }
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 10 - Essbase_DeleteMembers_RefusesTheNameOfADimensionAndChangesNothing"), Priority(10)]
        public async Task Essbase_DeleteMembers_RefusesTheNameOfADimensionAndChangesNothing()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension) }, cancellationToken: TestContext.Current.CancellationToken);

                var children = await ChildrenAsync(cube, Dimension);

                // A name in another case is the dimension only on an outline whose members are not case-sensitive, as Demo.Basic's are not.
                Assert.False((await cube.GetOutlineSettingsAsync(TestContext.Current.CancellationToken)).CaseSensitiveMembers);

                // The server would delete the whole dimension, and the member named with it, without a word, and it resolves the name in
                // brackets and qualified too. None of these forms is sent.
                foreach (var name in new[] { Dimension, Dimension.ToLowerInvariant(), $@"[{Dimension}]", $@"[{Dimension}].[{Dimension}]" })
                {
                    var refused = await Assert.ThrowsAsync<ArgumentException>(() => cube.DeleteMembersAsync(new[] { Atlantis, name }, cancellationToken: TestContext.Current.CancellationToken));

                    TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                    Assert.Equal(@"memberNames", refused.ParamName);
                    Assert.Contains(@"is a dimension", refused.Message);
                }

                // The dimension and its members are as they were, and so is the member named with it.
                Assert.Equal(children, await ChildrenAsync(cube, Dimension));
                Assert.True((await cube.TryGetMemberAsync(Atlantis, cancellationToken: TestContext.Current.CancellationToken)).result);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 11 - Essbase_MemberDelete_DeletesEachMemberOfASetAndRefusesADimension"), Priority(11)]
        public async Task Essbase_MemberDelete_DeletesEachMemberOfASetAndRefusesADimension()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                var original = await ChildrenAsync(cube, Dimension);

                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension), new EssMemberCreationOptions(Lemuria, Dimension) }, cancellationToken: TestContext.Current.CancellationToken);

                // A caller can loop a set of members and delete each, with no list of names to build.
                var dimension = await cube.GetMemberAsync(Dimension, cancellationToken: TestContext.Current.CancellationToken);

                foreach (var member in (await dimension.GetChildrenAsync(cancellationToken: TestContext.Current.CancellationToken)).Where(member => member.Name == Atlantis || member.Name == Lemuria))
                {
                    var result = await member.DeleteAsync(cancellationToken: TestContext.Current.CancellationToken);

                    Assert.Equal(1, result.MembersDeleted);
                }

                Assert.Equal(original, await ChildrenAsync(cube, Dimension));

                // The dimension's top member is refused, as DeleteMembers refuses it, and the dimension is left as it is.
                var refused = await Assert.ThrowsAsync<ArgumentException>(() => dimension.DeleteAsync(cancellationToken: TestContext.Current.CancellationToken));

                Assert.Contains(@"is a dimension", refused.Message);
                Assert.Equal(original, await ChildrenAsync(cube, Dimension));
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 12 - Essbase_UpdateMembers_ChangesTheGivenPropertiesAndLeavesTheRest"), Priority(12)]
        public async Task Essbase_UpdateMembers_ChangesTheGivenPropertiesAndLeavesTheRest()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Atlantis, Dimension)
                    {
                        Aliases       = new Dictionary<string, string> { [@"Default"] = @"Original alias" },
                        Comment       = @"Original comment",
                        Consolidation = @"+",
                        DataStorage   = EssMemberDataStorage.NeverShare,
                        Udas          = { @"EssSharpUda" }
                    },
                    new EssMemberCreationOptions(Lemuria, Dimension) { Consolidation = @"~", Comment = @"Original comment" }
                }, cancellationToken: TestContext.Current.CancellationToken);

                // The first update gives every property but the storage, and the second only a formula, so what it leaves out shows the properties are left alone.
                var result = await cube.UpdateMembersAsync(new[]
                {
                    new EssMemberUpdateOptions(Atlantis)
                    {
                        Aliases       = new Dictionary<string, string> { [@"Default"] = @"Updated alias" },
                        Comment       = @"Updated comment",
                        Consolidation = @"-",
                        Udas          = { @"EssSharpUdaTwo" }
                    },
                    new EssMemberUpdateOptions(Lemuria) { Formula = @"1+1;" }
                }, EssRestructureOption.PRESERVE_ALL_DATA, TestContext.Current.CancellationToken);

                Assert.Empty(result.Errors);

                var fields = EssMemberFields.name | EssMemberFields.consolidation | EssMemberFields.dataStorageType | EssMemberFields.formula | EssMemberFields.aliases | EssMemberFields.uda;

                var atlantis = await cube.GetMemberAsync(Atlantis, fields, TestContext.Current.CancellationToken);
                var lemuria  = await cube.GetMemberAsync(Lemuria,  fields, TestContext.Current.CancellationToken);

                Assert.Equal(@"-", atlantis.Consolidation);
                Assert.Equal(@"Updated alias", atlantis.Aliases[@"Default"]);
                Assert.Equal(@"NEVERSHARE", atlantis.DataStorageType);

                // The UDAs of an update are added to the member's, and the server removes none.
                Assert.Equal(new[] { @"EssSharpUda", @"EssSharpUdaTwo" }, atlantis.Uda.OrderBy(uda => uda, StringComparer.Ordinal));

                Assert.Equal(@"1+1;", lemuria.Formula);
                Assert.Equal(@"~", lemuria.Consolidation);

                // A member's comment is not a property of the member object, so it is read from the outline XML.
                var outline = await OutlineAsync(cube);

                Assert.Equal(@"Updated comment", (string)MemberElement(outline, Atlantis).Attribute(@"comment"));
                Assert.Equal(@"Original comment", (string)MemberElement(outline, Lemuria).Attribute(@"comment"));
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 13 - Essbase_UpdateMembers_ThrowsForAMemberTheOutlineLacksAndKeepsTheUpdatesBeforeIt"), Priority(13)]
        public async Task Essbase_UpdateMembers_ThrowsForAMemberTheOutlineLacksAndKeepsTheUpdatesBeforeIt()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[] { new EssMemberCreationOptions(Atlantis, Dimension) { Comment = @"Original comment" } }, cancellationToken: TestContext.Current.CancellationToken);

                var refused = await Assert.ThrowsAsync<EssOutlineEditException>(() => cube.UpdateMembersAsync(new[]
                {
                    new EssMemberUpdateOptions(Atlantis) { Comment = @"Updated comment" },
                    new EssMemberUpdateOptions(Lemuria) { Comment = @"Never made" }
                }, cancellationToken: TestContext.Current.CancellationToken));

                TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                // The server names the member it did not find, and its refusal is an edit's: the entries have numbers.
                Assert.Contains(Lemuria, refused.Message);
                Assert.NotEmpty(refused.Result.Errors);
                Assert.All(refused.Result.Errors, error => Assert.True(error.Number.HasValue));

                // It stops at the edit it refused: the one before it was made, which the server does not undo.
                Assert.Equal(@"Updated comment", (string)MemberElement(await OutlineAsync(cube), Atlantis).Attribute(@"comment"));
                Assert.False((await cube.TryGetMemberAsync(Lemuria, cancellationToken: TestContext.Current.CancellationToken)).result);
            });
        }

        [Fact(DisplayName = @"MemberEditTests - 14 - Essbase_UpdateMembers_ThrowsForABatchTheOutlineCannotHoldAndUpdatesNoneOfIt"), Priority(14)]
        public async Task Essbase_UpdateMembers_ThrowsForABatchTheOutlineCannotHoldAndUpdatesNoneOfIt()
        {
            await WithCleanOutlineAsync(async cube =>
            {
                await cube.AddMembersAsync(new[]
                {
                    new EssMemberCreationOptions(Atlantis, Dimension) { Comment = @"Original comment" },
                    new EssMemberCreationOptions(Lemuria, Dimension)
                }, cancellationToken: TestContext.Current.CancellationToken);

                // Dynamic calc on a member with no children leaves the outline invalid, so the server refuses the whole batch.
                var refused = await Assert.ThrowsAsync<EssOutlineEditException>(() => cube.UpdateMembersAsync(new[]
                {
                    new EssMemberUpdateOptions(Atlantis) { Comment = @"Never made" },
                    new EssMemberUpdateOptions(Lemuria) { DataStorage = EssMemberDataStorage.DynamicCalc }
                }, cancellationToken: TestContext.Current.CancellationToken));

                TestContext.Current.TestOutputHelper?.WriteLine($@"Refused: {refused.Message}");

                // The entry is the refusal of the whole batch, and has no number.
                Assert.NotEmpty(refused.Result.Errors);
                Assert.DoesNotContain(refused.Result.Entries, entry => entry.Number.HasValue);

                Assert.Equal(@"Original comment", (string)MemberElement(await OutlineAsync(cube), Atlantis).Attribute(@"comment"));
            });
        }

        #region Private Methods

        /// <summary>
        /// Returns the values of cells of Demo.Basic that hold data, so that they can be compared before and after an edit.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<List<string>> DataAsync( IEssCube cube )
        {
            var values = new List<string>();

            foreach (var query in new[]
            {
                @"SELECT {[Sales],[COGS]} ON COLUMNS, {[Year]} ON ROWS FROM Demo.Basic",
                @"SELECT {[Sales]} ON COLUMNS, {[Jan],[Feb]} ON ROWS FROM Demo.Basic WHERE ([Actual],[New_York])"
            })
            {
                var data = (await cube.ExecuteMdxQueryAsync(query, cancellationToken: TestContext.Current.CancellationToken)).Data;

                for (var row = 0; row < data.GetLength(0); row++)
                    for (var column = 0; column < data.GetLength(1); column++)
                        values.Add(Convert.ToString(data[row, column], System.Globalization.CultureInfo.InvariantCulture));
            }

            return values;
        }

        /// <summary>
        /// Runs a test on Demo.Basic with none of the members the tests add in its outline, and removes whichever the test left there.
        /// </summary>
        /// <param name="test">The test.</param>
        private async Task WithCleanOutlineAsync( Func<IEssCube, Task> test )
        {
            var cube = await GetEssServer().GetApplicationAsync(ApplicationName, TestContext.Current.CancellationToken).GetCubeAsync(CubeName, TestContext.Current.CancellationToken);

            await DeleteAddedMembersAsync(cube);

            try
            {
                await test(cube);
            }
            finally
            {
                await DeleteAddedMembersAsync(cube);
            }
        }

        /// <summary>
        /// Deletes the members the tests add that the outline has.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task DeleteAddedMembersAsync( IEssCube cube )
        {
            var present = new List<string>();

            foreach (var name in AddedMembers)
            {
                if ((await cube.TryGetMemberAsync(name, cancellationToken: TestContext.Current.CancellationToken)).result)
                    present.Add(name);
            }

            if (present.Count > 0)
                await cube.DeleteMembersAsync(present, cancellationToken: TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// Returns the names of the children of the given member, in the order of the outline.
        /// </summary>
        /// <param name="cube">The cube.</param>
        /// <param name="parent">The name of the member.</param>
        private static async Task<List<string>> ChildrenAsync( IEssCube cube, string parent ) =>
            (await cube.GetMembersAsync(parent, cancellationToken: TestContext.Current.CancellationToken)).Select(member => member.Name).ToList();

        /// <summary>
        /// Returns the outline XML of the dimension the tests add members to.
        /// </summary>
        /// <param name="cube">The cube.</param>
        private static async Task<XElement> OutlineAsync( IEssCube cube )
        {
            using var outlineXml = await cube.ExportOutlineToXmlAsync(new EssOutlineXmlExportOptions(new[] { Dimension }), TestContext.Current.CancellationToken);

            return XDocument.Load(outlineXml).Root;
        }

        /// <summary>
        /// Returns the element of the member of the given name in the outline XML.
        /// </summary>
        /// <param name="outline">The outline XML.</param>
        /// <param name="name">The name of the member.</param>
        private static XElement MemberElement( XElement outline, string name ) =>
            Assert.Single(outline.Descendants(@"Member"), member => (string)member.Attribute(@"name") == name);

        #endregion
    }
}
