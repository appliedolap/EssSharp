using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
    [CollectionDefinition(nameof(DataLoadingTests), DisableParallelization = true), CollectionPriority(40)]
    public class DataLoadingTestsCollection : ICollectionFixture<CollectionFixture> { }

    /// <summary>
    /// Streaming data loads and dimension builds, rules files, and the load buffers of an aggregate storage cube, against Essbase. Each test
    /// works in an application of its own, a copy of Sample or of ASOSamp, and deletes it at the end.
    /// </summary>
    [Collection(nameof(DataLoadingTests)), Trait("type", "execute")]
    public class DataLoadingTests : IntegrationTestBase
    {
        /// <summary />
        /// <param name="output" />
        public DataLoadingTests( ITestOutputHelper output ) : base(output) { }

        private const string CubeName          = @"Basic";
        private const string StreamApplication = @"esssharp_c11_stream";
        private const string BuildApplication  = @"esssharp_c11_build";
        private const string RulesApplication  = @"esssharp_c11_rules";
        private const string BufferApplication = @"esssharp_c11_buffers";

        // A rules file that adds the members of the Market dimension that records of a parent and a child name.
        private const string MarketRules = @"{""dimensions"":[{""name"":""Market"",""addMemberOption"":""PARENT_CHILD"",""added"":true,""allowPropertyChanges"":true}],"
            + @"""fields"":[{""name"":""PARENT"",""trim"":true,""dimensionBuildOptions"":{""generationType"":""PARENT"",""dimension"":""Market"",""attributeDimension"":""""}},"
            + @"{""name"":""CHILD"",""trim"":true,""dimensionBuildOptions"":{""parent"":0,""generationType"":""CHILD"",""refer"":0,""dimension"":""Market"",""attributeDimension"":""""}}],"
            + @"""dataSource"":{""fileProperties"":{""delimiter"":"",""}},""editorOptions"":{""viewMode"":""DIMBUILD""},""studio"":true}";

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact(DisplayName = @"DataLoadingTests - 01 - Essbase_DataLoadStream_LoadsWhenItEnds_AndNothingWhenItIsAborted"), Priority(01)]
        public async Task Essbase_DataLoadStream_LoadsWhenItEnds_AndNothingWhenItIsAborted() => await WithCopyAsync(StreamApplication, async ( server, cube ) =>
        {
            var before = await SalesAsync(cube, "100-10");

            var stream = await cube.StartDataLoadStreamAsync("Data", cancellationToken: Token);

            await stream.SendAsync("100-10,New York,Jan,Actual,333,1,1,1,1,1,1\n", Token);
            await stream.SendAsync("100-20,New York,Jan,Actual,444,1,1,1,1,1,1", Token);

            // Nothing is loaded before the end, and the cube takes other requests meanwhile.
            Assert.Equal(before, await SalesAsync(cube, "100-10"));

            Assert.Equal("Data load completed successfully", await stream.EndAsync(Token));
            Assert.True(stream.IsEnded);
            Assert.Equal("333.0", await SalesAsync(cube, "100-10"));
            Assert.Equal("444.0", await SalesAsync(cube, "100-20"));

            // An aborted stream loads nothing. The server still holds its load, so the application takes about two minutes to stop at the end.
            var aborted = await cube.StartDataLoadStreamAsync("Data", cancellationToken: Token);
            await aborted.SendAsync("100-10,New York,Jan,Actual,555,1,1,1,1,1,1\n", Token);
            await aborted.AbortAsync(Token);

            Assert.True(aborted.IsEnded);
            Assert.Equal("333.0", await SalesAsync(cube, "100-10"));

            // Records that the server rejects are reported by the end, and an end that fails ends the stream all the same.
            var rejected = await cube.StartDataLoadStreamAsync("Data", cancellationToken: Token);
            await rejected.SendAsync("100-10,New York,Jan,NoSuchScenario,1,1,1,1,1,1,1\n", Token);

            Assert.Contains("completed with warnings", await rejected.EndAsync(Token));

            var failed = await cube.StartDataLoadStreamAsync(cancellationToken: Token);
            await failed.SendAsync("\"Jan\" \"Sales\" \"NoSuchMember\" 1", Token);

            var error = await Assert.ThrowsAsync<Exception>(() => failed.EndAsync(Token));

            Assert.Contains("Unknown item", error.Message);
            Assert.True(failed.IsEnded);

            var missing = await Assert.ThrowsAsync<Exception>(() => cube.StartDataLoadStreamAsync("NoSuchRules", cancellationToken: Token));

            Assert.Contains("does not exist", missing.Message);
        });

        [Fact(DisplayName = @"DataLoadingTests - 02 - Essbase_DimensionBuildStream_ChangesTheOutlineWhenItEnds"), Priority(02)]
        public async Task Essbase_DimensionBuildStream_ChangesTheOutlineWhenItEnds() => await WithCopyAsync(BuildApplication, async ( server, cube ) =>
        {
            await server.SaveRulesAsync($"/applications/{BuildApplication}/{CubeName}/c11_market.rul", MarketRules, cancellationToken: Token);

            var stream = await StartDimensionBuildAsync(cube);

            await stream.StartRuleBuildAsync("c11_market", Token);
            await stream.SendAsync("East,Zz_One", Token);
            await stream.SendAsync("East,Zz_Two\n", Token);

            // Neither another build nor the end of the stream is taken while a rules file is being built.
            await Assert.ThrowsAsync<Exception>(() => stream.StartRuleBuildAsync("c11_market", Token));
            await Assert.ThrowsAsync<Exception>(() => stream.EndAsync(Token));
            Assert.False(stream.IsEnded);
            Assert.Equal("c11_market", stream.RuleFileName);

            Assert.Equal("Dimension build completed successfully", await stream.EndRuleBuildAsync(Token));
            Assert.DoesNotContain("Zz_One", await ChildrenAsync(cube, "East"));

            Assert.Equal("Cube restructure completed successfully", await stream.EndAsync(Token));

            var children = await ChildrenAsync(cube, "East");

            Assert.Contains("Zz_One", children);
            Assert.Contains("Zz_Two", children);
            Assert.Equal("678.0", await SalesAsync(cube, "100-10"));

            // Ending a stream restructures the cube even when nothing was built. With all data kept, nothing is lost.
            var empty = await StartDimensionBuildAsync(cube, EssRestructureOption.PRESERVE_ALL_DATA);

            await empty.EndAsync(Token);

            Assert.Equal("678.0", await SalesAsync(cube, "100-10"));

            // The restructure can be told to keep no data, and then even a stream with nothing built empties the cube.
            var clearing = await StartDimensionBuildAsync(cube, EssRestructureOption.PRESERVE_NO_DATA);

            await clearing.EndAsync(Token);

            Assert.Equal("#Missing", await SalesAsync(cube, "100-10"));

            var missing = await StartDimensionBuildAsync(cube);

            await Assert.ThrowsAsync<Exception>(() => missing.StartRuleBuildAsync("NoSuchRules", Token));
            Assert.Null(missing.RuleFileName);
            await missing.EndAsync(Token);
        });

        [Fact(DisplayName = @"DataLoadingTests - 03 - Essbase_Rules_AreSavedImportedPreviewedAndVerified"), Priority(03)]
        public async Task Essbase_Rules_AreSavedImportedPreviewedAndVerified() => await WithCopyAsync(RulesApplication, async ( server, cube ) =>
        {
            var folder = $"/applications/{RulesApplication}/{CubeName}";
            var rules  = await server.GetRulesAsync($"{folder}/Data.rul", Token);

            await server.SaveRulesAsync($"{folder}/c11_copy.rul", rules, cancellationToken: Token);

            Assert.True(JToken.DeepEquals(JObject.Parse(rules), JObject.Parse(await server.GetRulesAsync($"{folder}/c11_copy.rul", Token))));

            var exists = await Assert.ThrowsAsync<Exception>(() => server.SaveRulesAsync($"{folder}/c11_copy.rul", rules, cancellationToken: Token));

            Assert.Contains("already exists", exists.Message);
            await server.SaveRulesAsync($"{folder}/c11_copy.rul", rules, overwrite: true, Token);

            // Import a rules file from a JSON file of the catalog.
            using (var json = new MemoryStream(Encoding.UTF8.GetBytes(rules)))
                await (await cube.GetFolderAsync(Token)).UploadFileAsync(json, "c11_import.json", cancellationToken: Token);

            await server.ImportRulesAsync($"{folder}/c11_import.json", $"{folder}/c11_imported.rul", cancellationToken: Token);
            await server.ImportRulesAsync($"{folder}/c11_import.json", $"{folder}/c11_imported.rul", overwrite: true, Token);
            await Assert.ThrowsAsync<Exception>(() => server.ImportRulesAsync($"{folder}/c11_import.json", $"{folder}/c11_imported.rul", cancellationToken: Token));

            Assert.Equal(((JArray)JObject.Parse(rules)["fields"]).Count, ((JArray)JObject.Parse(await server.GetRulesAsync($"{folder}/c11_imported.rul", Token))["fields"]).Count);

            // Preview what a prefix on the first field makes of a row.
            var changed = JObject.Parse(rules);
            changed["fields"][0]["prefix"] = "P-";

            var preview = await server.PreviewRulesAsync(changed.ToString(), new[] { new[] { "100-10", "New York", "Jan", "Actual", "1", "2", "3", "4", "5", "6", "7" } }, Token);

            Assert.Equal("P-100-10", preview[0][0]);
            Assert.Equal("New York", preview[0][1]);

            // Verify a rules file with nothing wrong, and one that lacks the field of the children.
            Assert.Empty(await cube.VerifyRulesAsync(MarketRules, Token));

            var broken = JObject.Parse(MarketRules);
            ((JArray)broken["fields"]).RemoveAt(1);

            var errors = await cube.VerifyRulesAsync(broken.ToString(), Token);

            Assert.NotEmpty(errors);
            Assert.All(errors, error => Assert.False(string.IsNullOrEmpty(error.Error)));
            Assert.All(errors, error => Assert.False(string.IsNullOrEmpty(error.Field)));

            // The older check reports nothing for the same file.
            Assert.Empty(await server.VerifyRulesAsync(broken.ToString(), Token));
            await Assert.ThrowsAsync<Exception>(() => server.VerifyRulesAsync("not rules", Token));
        });

        [Fact(DisplayName = @"DataLoadingTests - 04 - Essbase_LoadBuffers_AreCreatedAndDestroyed_AndSlicesAreMerged"), Priority(04)]
        public async Task Essbase_LoadBuffers_AreCreatedAndDestroyed_AndSlicesAreMerged()
        {
            var server = GetEssServer();

            try
            {
                await DeleteApplicationIfPresentAsync(server, BufferApplication);
                await (await server.GetApplicationAsync("ASOSamp", Token)).CopyAsync(BufferApplication, Token);

                // The server starts a copy by itself some seconds after it makes it, which would drop the buffers made before.
                await Task.Delay(TimeSpan.FromSeconds(12), Token);

                var application = await server.GetApplicationAsync(BufferApplication, Token);
                await application.StartAsync(Token);

                var cube = await application.GetCubeAsync(CubeName, Token);
                await cube.StartAsync(Token);

                Assert.Empty(await cube.GetLoadBuffersAsync(Token));

                await cube.CreateLoadBufferAsync(1, EssLoadBufferDuplicates.AssumeEqual, EssLoadBufferIgnore.MissingAndZeroValues, 40, Token);
                await cube.CreateLoadBufferAsync(2, EssLoadBufferDuplicates.UseLast, EssLoadBufferIgnore.ZeroValues, 40, Token);

                var buffers = (await cube.GetLoadBuffersAsync(Token)).OrderBy(buffer => buffer.BufferId).ToList();

                Assert.Equal(new long[] { 1, 2 }, buffers.Select(buffer => buffer.BufferId));
                Assert.Equal(EssLoadBufferDuplicates.AssumeEqual, buffers[0].Duplicates);
                Assert.Equal(EssLoadBufferIgnore.MissingAndZeroValues, buffers[0].Ignore);
                Assert.Equal(40, buffers[0].ResourceUsage);
                Assert.Equal(EssLoadBufferDuplicates.UseLast, buffers[1].Duplicates);
                Assert.Equal(EssLoadBufferIgnore.ZeroValues, buffers[1].Ignore);

                var taken = await Assert.ThrowsAsync<Exception>(() => cube.CreateLoadBufferAsync(1, resourceUsage: 10, cancellationToken: Token));
                var full  = await Assert.ThrowsAsync<Exception>(() => cube.CreateLoadBufferAsync(3, resourceUsage: 40, cancellationToken: Token));
                var merge = await Assert.ThrowsAsync<Exception>(() => cube.MergeDataSlicesAsync(EssSliceMergeOption.All, Token));

                Assert.Contains("already exists", taken.Message);
                Assert.Contains("resource usage", full.Message);
                Assert.Contains("load buffers exist", merge.Message);

                // The buffers that are there are destroyed, though the server refuses the request for the one that is not.
                await Assert.ThrowsAsync<Exception>(() => cube.DestroyLoadBuffersAsync(new long[] { 2, 9 }, Token));
                Assert.Equal(1, Assert.Single(await cube.GetLoadBuffersAsync(Token)).BufferId);
                await cube.DestroyLoadBuffersAsync(new long[] { 1 }, Token);
                Assert.Empty(await cube.GetLoadBuffersAsync(Token));

                // A buffer does not outlast the application.
                await cube.CreateLoadBufferAsync(3, cancellationToken: Token);
                await application.StopAsync(Token);
                await application.StartAsync(Token);
                Assert.Empty(await cube.GetLoadBuffersAsync(Token));

                // Each submit of a grid makes an incremental slice.
                await SubmitAsync(cube, "11");
                await SubmitAsync(cube, "12");
                await cube.MergeDataSlicesAsync(EssSliceMergeOption.Incremental, Token);
                await cube.MergeDataSlicesAsync(EssSliceMergeOption.All, Token);

                var merged = await Assert.ThrowsAsync<Exception>(() => cube.MergeDataSlicesAsync(EssSliceMergeOption.All, Token));

                Assert.Contains("no incremental data", merged.Message);

                var blockStorage = await (await server.GetApplicationAsync("Sample", Token)).GetCubeAsync(CubeName, Token);
                var refused      = await Assert.ThrowsAsync<Exception>(() => blockStorage.GetLoadBuffersAsync(Token));

                Assert.Contains("Aggregate Storage", refused.Message);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server, BufferApplication);
            }
        }

        #region Helpers

        /// <summary>
        /// Runs a test on a copy of Sample.Basic in an application of its own, which is deleted afterwards.
        /// </summary>
        private async Task WithCopyAsync( string applicationName, Func<IEssServer, IEssCube, Task> test )
        {
            var server = GetEssServer();

            try
            {
                await DeleteApplicationIfPresentAsync(server, applicationName);

                var application = await server.CreateApplicationAsync(applicationName, "Scratch", cancellationToken: Token);
                var sample      = await (await server.GetApplicationAsync("Sample", Token)).GetCubeAsync(CubeName, Token);

                await sample.CopyAsync(CubeName, applicationName, Token);

                var cube = await application.GetCubeAsync(CubeName, Token);
                await cube.StartAsync(Token);

                await test(server, cube);
            }
            finally
            {
                await DeleteApplicationIfPresentAsync(server, applicationName);
            }
        }

        private static async Task DeleteApplicationIfPresentAsync( IEssServer server, string name )
        {
            var existing = (await server.GetApplicationsAsync(Token)).FirstOrDefault(candidate => candidate.Name == name);

            if (existing is null)
                return;

            // Stopping the application releases a stream that a failed test left open.
            await existing.StopAsync(Token);
            await existing.DeleteAsync(Token);
        }

        /// <summary>
        /// Starts a dimension build stream, again while the server still counts an earlier query as an active user of the cube.
        /// </summary>
        private static async Task<IEssDimensionBuildStream> StartDimensionBuildAsync( IEssCube cube, EssRestructureOption? restructureOption = null )
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await cube.StartDimensionBuildStreamAsync(restructureOption, Token);
                }
                catch (Exception e) when (attempt < 20 && e.Message.Contains("other active users"))
                {
                    await Task.Delay(TimeSpan.FromSeconds(3), Token);
                }
            }
        }

        private static async Task<string> SalesAsync( IEssCube cube, string product )
        {
            var query = $@"SELECT {{[Sales]}} ON COLUMNS, {{[Jan]}} ON ROWS FROM {cube.Application.Name}.{cube.Name} WHERE ([{product}],[New York],[Actual])";
            var data  = (await cube.ExecuteMdxQueryAsync(query, cancellationToken: Token)).Data;

            // The page's members make the first row, the column's the second, and the value is beside the row's member.
            return Convert.ToString(data[data.GetLength(0) - 1, 1], CultureInfo.InvariantCulture);
        }

        private static async Task<List<string>> ChildrenAsync( IEssCube cube, string parent ) =>
            (await cube.GetMembersAsync(parent, cancellationToken: Token)).Select(member => member.Name).ToList();

        /// <summary>
        /// Submits a value for one cell of the lowest level of ASOSamp.
        /// </summary>
        private static async Task SubmitAsync( IEssCube cube, string value )
        {
            var grid = await cube.GetDefaultGridAsync(cancellationToken: Token);

            // The places of the default grid, each given a member of the lowest level.
            foreach (var (index, member) in new[] { (1, "Jan"), (2, "Sale"), (3, "Cash"), (4, "No Promotion"), (5, "1 to 13 Years"), (6, "Under 20,000"),
                (7, "Digital Cameras"), (8, "004118"), (9, "80101"), (11, "Curr Year"), (20, "Original Price") })
                grid.Slice.Data.Ranges[0].Values[index] = member;

            grid = await grid.RefreshAsync(Token);

            grid.Slice.Data.Ranges[0].Values[21] = value;
            grid.Slice.DirtyCells = new List<int> { 21 };

            await grid.SubmitAsync(Token);
        }

        #endregion
    }
}
