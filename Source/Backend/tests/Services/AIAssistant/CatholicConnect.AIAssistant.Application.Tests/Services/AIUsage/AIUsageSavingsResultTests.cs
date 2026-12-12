using System.Data;

namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIUsage
{
    /// <summary>
    /// Tests for the savings columns of the usage report (script 036): the result classes carry them with the names and types the procedure returns (Dapper maps a result set with exactly those column
    /// names), the summary row and the totals row share them through the base class, a NULL ratio maps to null, and the JSON the API sends has them in camel case, appended to the old fields.
    /// </summary>
    public class AIUsageSavingsResultTests
    {
        private static DataTable TotalsTable(bool withIdentity)
        {
            var table = new DataTable();
            if (withIdentity)
            {
                table.Columns.Add("AccountId", typeof(int));
                table.Columns.Add("TenantType", typeof(byte));
                table.Columns.Add("AccountName", typeof(string));
            }

            foreach (string name in new[] { "Requests", "WeightedTokens", "InputTokens", "OutputTokens" })
            {
                table.Columns.Add(name, typeof(long));
            }

            foreach (string name in new[] { "FaqAnswerCount", "SavedTokens", "CacheReadTokens", "CacheWriteTokens" })
            {
                table.Columns.Add(name, typeof(long));
            }

            table.Columns.Add("CacheHitRatio", typeof(decimal));
            return table;
        }

        private static T Map<T>(DataTable table)
        {
            using var reader = table.CreateDataReader();
            return Dapper.SqlMapper.Parse<T>(reader).Single();
        }

        /// <summary>
        /// A summary row of the procedure maps to the summary result: the old columns and the five appended columns, with the ratio as a decimal between 0 and 1.
        /// </summary>
        [Fact]
        public void SummaryRow_MapsTheSavingsColumns()
        {
            var table = TotalsTable(true);
            table.Rows.Add(5, (byte)2, "St Anne", 6L, 1234L, 1500L, 150L, 2L, 1400L, 4000L, 500L, 0.6667m);

            var row = Map<AIUsageSummaryResult>(table);

            Assert.Equal((5, 2, "St Anne"), (row.AccountId, row.TenantType, row.AccountName));
            Assert.Equal((6L, 1234L, 1500L, 150L), (row.Requests, row.WeightedTokens, row.InputTokens, row.OutputTokens));
            Assert.Equal((2L, 1400L, 4000L, 500L, 0.6667m), (row.FaqAnswerCount, row.SavedTokens, row.CacheReadTokens, row.CacheWriteTokens, row.CacheHitRatio));
        }

        /// <summary>
        /// The totals row maps to the totals result; a NULL ratio (no input was sent) maps to null, not to zero.
        /// </summary>
        [Fact]
        public void TotalsRow_NullRatio_MapsToNull()
        {
            var table = TotalsTable(false);
            table.Rows.Add(1L, 0L, 0L, 0L, 1L, 700L, 0L, 0L, DBNull.Value);

            var totals = Map<AIUsageTotalsResult>(table);

            Assert.Null(totals.CacheHitRatio);
            Assert.Equal((1L, 1L, 700L), (totals.Requests, totals.FaqAnswerCount, totals.SavedTokens));
        }

        /// <summary>
        /// A usage list row maps Source and SavedTokens (a FAQ answer has no provider, model, key or tokens, and the columns after the old ones are the new ones).
        /// </summary>
        [Fact]
        public void ListRow_MapsSourceAndSavedTokens()
        {
            var table = new DataTable();
            table.Columns.Add("Id", typeof(long));
            table.Columns.Add("AccountId", typeof(int));
            table.Columns.Add("ProviderName", typeof(string));
            table.Columns.Add("ModelCode", typeof(string));
            table.Columns.Add("InputTokens", typeof(long));
            table.Columns.Add("Outcome", typeof(byte));
            table.Columns.Add("CreatedAt", typeof(DateTime));
            table.Columns.Add("Source", typeof(byte));
            table.Columns.Add("SavedTokens", typeof(long));
            table.Rows.Add(9L, 5, DBNull.Value, DBNull.Value, 0L, (byte)1, new DateTime(2026, 12, 8, 1, 2, 3, DateTimeKind.Utc), (byte)2, 600L);

            var row = Map<AIUsageResult>(table);

            Assert.Equal((2, 600L), (row.Source, row.SavedTokens));
            Assert.Null(row.ProviderName);
            Assert.Null(row.ModelCode);
        }

        /// <summary>
        /// The summary row inherits the savings fields from the totals class (the account row and the totals row share them, rule 0.26), and the old totals fields keep their types.
        /// </summary>
        [Fact]
        public void SummaryResult_InheritsTheSavingsFieldsFromTheTotals()
        {
            Assert.Same(typeof(AIUsageTotalsResult), typeof(AIUsageSummaryResult).BaseType);
            foreach (string name in new[] { "FaqAnswerCount", "SavedTokens", "CacheReadTokens", "CacheWriteTokens" })
            {
                Assert.Equal(typeof(long), typeof(AIUsageTotalsResult).GetProperty(name)!.PropertyType);
            }

            Assert.Equal(typeof(decimal?), typeof(AIUsageTotalsResult).GetProperty("CacheHitRatio")!.PropertyType);
            Assert.Null(typeof(AIUsageSummaryResult).GetProperty("CacheHitRatio", BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance));
        }

        /// <summary>
        /// The JSON of the totals has the new fields in camel case after the old ones, the ratio as a number or null.
        /// </summary>
        [Fact]
        public void Totals_Json_HasTheNewFieldsAppended()
        {
            string json = System.Text.Json.JsonSerializer.Serialize(new AIUsageTotalsResult { Requests = 6, FaqAnswerCount = 3, SavedTokens = 2100, CacheReadTokens = 4000, CacheWriteTokens = 500, CacheHitRatio = 0.6667m }, System.Text.Json.JsonSerializerOptions.Web);

            Assert.Contains("\"faqAnswerCount\":3", json, StringComparison.Ordinal);
            Assert.Contains("\"savedTokens\":2100", json, StringComparison.Ordinal);
            Assert.Contains("\"cacheReadTokens\":4000", json, StringComparison.Ordinal);
            Assert.Contains("\"cacheWriteTokens\":500", json, StringComparison.Ordinal);
            Assert.Contains("\"cacheHitRatio\":0.6667", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"cost\"", json, StringComparison.Ordinal);
            Assert.Contains("\"cacheHitRatio\":null", System.Text.Json.JsonSerializer.Serialize(new AIUsageTotalsResult(), System.Text.Json.JsonSerializerOptions.Web), StringComparison.Ordinal);
        }
    }
}
