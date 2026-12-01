using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Integration.Setup
{
    /// <summary>
    /// The relational drill-through report of Sample.Basic, <c>drillthrough_samplebasic</c>, as the scoop essbase stack
    /// defines it (<c>Scripts/Essbase/json/create-drillthrough-*.json</c>): a connection to the <c>SampleBasic</c> database
    /// beside the repository database, a datasource over its transactions, and the report on Sample.Basic over Actual.
    /// Also the cells the tests drill through on, and the transactions behind them.
    /// </summary>
    /// <remarks>
    /// The cells are the Sales of 100-10 in Jan, in New York and in California, within Actual: 678 in each. Every stack has
    /// those transactions: one that loads the whole <c>SampleBasic</c> database, and one the harness starts, which loads
    /// those two cells' transactions alone (<c>Scripts/MsSql/create.samplebasic.cell.sqlserver.sql</c>, made from the whole
    /// database's script). So a test that drills on these cells knows the rows it gets, whichever stack it runs against.
    /// </remarks>
    internal static class SampleBasicDrillthrough
    {
        /// <summary>The report's name.</summary>
        public const string ReportName = @"drillthrough_samplebasic";

        /// <summary>The month of the cells, a level-0 member of Year.</summary>
        public const string Month = @"Jan";

        /// <summary>The product of the cells, a level-0 member of Product (Cola).</summary>
        public const string Product = @"100-10";

        /// <summary>The markets of the cells, one cell each.</summary>
        public static readonly string[] Markets = { @"New York", @"California" };

        /// <summary>Why a test that needs the report skips when the server does not have it.</summary>
        public const string ReportUnavailableMessage = @"Sample.Basic has no " + ReportName + @" report: CreateServerObjectTests defines it when the server can reach a SampleBasic database, and says why when it cannot.";

        private const string ApplicationName = @"Sample";
        private const string CubeName        = @"Basic";

        /// <summary>How long the database container may take to load its <c>SampleBasic</c> database once it is up.</summary>
        private static readonly TimeSpan DatabaseTimeout = TimeSpan.FromMinutes(3);

        /// <summary>
        /// The transactions behind the cells, by state, day of January, and amount. The year of a transaction is the one the
        /// database's script dates its transactions in, which moves, so it is not part of what a test knows.
        /// </summary>
        private static readonly (string State, int Day, double Amount)[] Transactions =
        {
            (@"California", 9, 501.72),
            (@"California", 23, 176.28),
            (@"New York", 9, 644.1),
            (@"New York", 15, 33.9),
        };

        /// <summary>
        /// The two cells: the Sales of 100-10 in Jan within Actual, in each of the markets.
        /// </summary>
        public static EssDrillthroughRange Cells => new EssDrillthroughRange(dimensionMemberSets: new()
        {
            ["Year"]     = new() { Month, Month },
            ["Product"]  = new() { Product, Product },
            ["Measures"] = new() { "Sales", "Sales" },
            ["Market"]   = Markets.ToList(),
            ["Scenario"] = new() { "Actual", "Actual" }
        });

        /// <summary>
        /// Asserts that an executed report's rows are the transactions behind the cells, in any order, each of 100-10 in Jan.
        /// </summary>
        /// <param name="report">The report as executed with typed values: its header row, then a row for each transaction.</param>
        public static void AssertTheTransactions( object[,] report )
        {
            int date = ColumnOf(report, @"TRANSDATE"), state = ColumnOf(report, @"STATE"), sku = ColumnOf(report, @"SKU"), amount = ColumnOf(report, @"AMOUNT"), month = ColumnOf(report, @"MONTH");

            var rows = Enumerable.Range(1, report.GetLength(0) - 1).ToList();

            Assert.Equal(Transactions, rows
                .Select(row => (State: Text(report[row, state]), Assert.IsType<DateTime>(report[row, date]).Day, Amount: Math.Round(Assert.IsType<double>(report[row, amount]), 2)))
                .OrderBy(transaction => transaction.State, StringComparer.Ordinal)
                .ThenBy(transaction => transaction.Day));

            Assert.All(rows, row =>
            {
                Assert.Equal(1, ((DateTime)report[row, date]).Month);
                Assert.Equal(Product, Text(report[row, sku]));
                Assert.Equal(Month, Text(report[row, month]));
            });
        }

        /// <summary>
        /// Defines the report on Sample.Basic unless it is there, with the connection and the datasource it reads unless
        /// they are, through the Essbase REST API as the service administrator: EssSharp reads drill-through definitions
        /// but does not write them. Returns why the report cannot be defined, or <see langword="null" /> when it is there.
        /// </summary>
        /// <remarks>
        /// A connection the server already has is left as it is, since the stack that defined it knows where its database
        /// is. Otherwise the connection is to the <c>SampleBasic</c> database in the run's database container, by the
        /// container's name on the stack's network, as the database's administrator.
        /// </remarks>
        /// <param name="cancellationToken" />
        public static async Task<string> EnsureReportAsync( CancellationToken cancellationToken = default )
        {
            var connection = IntegrationTestFactory.GetEssConnection();
            var reports    = $@"applications/{ApplicationName}/databases/{CubeName}/reports";

            using var client = new HttpClient() { BaseAddress = new Uri($@"{connection.Server.TrimEnd('/')}/rest/v1/") };

            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(@"application/json"));
            client.DefaultRequestHeaders.Authorization = connection.AccessToken is { Length: > 0 } token
                ? new AuthenticationHeaderValue(@"Bearer", token)
                : new AuthenticationHeaderValue(@"Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($@"{connection.Username}:{connection.Password}")));

            if (await ExistsAsync(client, $@"{reports}/{ReportName}", cancellationToken))
                return null;

            var connectionDefinition = ReadDefinition(@"create-drillthrough-connection.json");
            var datasourceDefinition = ReadDefinition(@"create-drillthrough-datasource.json");

            if (!await ExistsAsync(client, $@"connections/{(string)connectionDefinition["name"]}", cancellationToken))
            {
                if (!IntegrationTestFactory.HasDatabaseContainer)
                    return $@"The server has no {(string)connectionDefinition["name"]} connection, and the run has no database container with a {(string)connectionDefinition["service"]} database to define one to.";

                var profile  = IntegrationTestFactory.EssbaseProfile;
                var deadline = DateTime.UtcNow.Add(DatabaseTimeout);

                // The database container loads the database in the background once SQL Server is up.
                while (!await IntegrationTestFactory.HasSampleBasicDatabaseAsync(cancellationToken))
                {
                    if (DateTime.UtcNow > deadline)
                        return $@"The database container {profile.DatabaseContainerName} has no {(string)connectionDefinition["service"]} database with transactions, which its Scripts/MsSql/configure-db.sh loads when it starts.";

                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                }

                // The definition names the database as the scoop essbase stack's network does.
                connectionDefinition["host"]     = profile.DatabaseContainerName;
                connectionDefinition["port"]     = profile.DatabasePort;
                connectionDefinition["user"]     = profile.DatabaseAdminUsername;
                connectionDefinition["password"] = profile.DatabaseAdminPassword;

                await PostAsync(client, @"connections", connectionDefinition, cancellationToken);
            }

            if (!await ExistsAsync(client, $@"datasources/{(string)datasourceDefinition["name"]}", cancellationToken))
                await PostAsync(client, @"datasources", datasourceDefinition, cancellationToken);

            await PostAsync(client, reports, ReadDefinition(@"create-drillthrough-definition.json"), cancellationToken);

            return null;
        }

        #region Private Methods

        /// <summary>The column of the report with the given header.</summary>
        private static int ColumnOf( object[,] report, string header )
        {
            for (var column = 0; column < report.GetLength(1); column++)
                if (string.Equals(report[0, column] as string, header, StringComparison.OrdinalIgnoreCase))
                    return column;

            Assert.Fail($@"The report has no {header} column.");
            return -1;
        }

        /// <summary>A string value of the report, without the apostrophe that marks it as text for Excel.</summary>
        private static string Text( object value ) => Assert.IsType<string>(value).TrimStart('\'');

        private static JsonNode ReadDefinition( string file ) =>
            JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Scripts", "Essbase", "json", file)));

        private static async Task<bool> ExistsAsync( HttpClient client, string path, CancellationToken cancellationToken )
        {
            using var answer = await client.GetAsync(path, cancellationToken);

            return answer.StatusCode is HttpStatusCode.OK;
        }

        private static async Task PostAsync( HttpClient client, string path, JsonNode definition, CancellationToken cancellationToken )
        {
            using var answer = await client.PostAsync(path, new StringContent(definition.ToJsonString(), Encoding.UTF8, @"application/json"), cancellationToken);

            Assert.True(answer.IsSuccessStatusCode, $@"Essbase did not save {(string)definition["name"]} at {path}: HTTP {(int)answer.StatusCode} {await answer.Content.ReadAsStringAsync(cancellationToken)}");
        }

        #endregion
    }
}
