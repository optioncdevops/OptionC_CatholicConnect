namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIVisual
{
    /// <summary>
    /// Tests for <see cref="AIVisualBuilder"/>: the figure cards and charts are built only from the rows a tool returned, with labels from the closed catalog (nothing the database returns as free text is drawn), exact
    /// header counts, no chart for figures that share no scale, and the wording in the language of the chat.
    /// </summary>
    public class AIVisualBuilderTests
    {
        private static AIDataToolRowResult Figure(string label, int? number)
        {
            return new AIDataToolRowResult { Label = label, Number = number };
        }

        private static AIDataToolResult Overview(params AIDataToolRowResult[] rows)
        {
            return new AIDataToolResult { Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = rows.Length }, Rows = [.. rows] };
        }

        private static AIDataToolResult DioceseRows()
        {
            return Overview(Figure("Parishes", 40), Figure("Mission parishes", 12), Figure("Vicariates", 5), Figure("Pastors", 55), Figure("Staff", 20), Figure("Religious men", 30), Figure("Religious women", 80), Figure("Seminarians", 9), Figure("Institutes", 4), Figure("Ministry bodies", 7), Figure("Programs", 3), Figure("Families in the parishes", 5200), Figure("Members in the parishes", 18000), Figure("Congregations present", 6));
        }

        /// <summary>The Diocese overview gives the headline figures in the order of the plan and a chart for people and one for organizations, each largest first, in English Title Case.</summary>
        [Fact]
        public void Build_DioceseOverview_HasHeadlineFiguresAndTwoCharts()
        {
            var card = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en");

            Assert.NotNull(card);
            Assert.Equal("Diocese Overview", card.Title);
            Assert.Equal([("Parishes", 40), ("Pastors", 55), ("Families In The Parishes", 5200), ("Members In The Parishes", 18000)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Equal(["People", "Organizations"], card.Charts.Select(chart => chart.Title));
            Assert.Equal([("Religious Women", 80), ("Pastors", 55), ("Religious Men", 30), ("Staff", 20), ("Seminarians", 9)], card.Charts[0].Bars.Select(bar => (bar.Label, bar.Value)));
            Assert.Equal(["Parishes", "Mission Parishes", "Ministry Bodies", "Vicariates", "Institutes", "Programs"], card.Charts[1].Bars.Select(bar => bar.Label));
        }

        /// <summary>The same figures are worded in Spanish when the chat is in Spanish.</summary>
        [Fact]
        public void Build_SpanishChat_UsesSpanishWording()
        {
            var card = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "es");

            Assert.NotNull(card);
            Assert.Equal("Resumen De La Diócesis", card.Title);
            Assert.Contains("Párrocos", card.Kpis.Select(item => item.Label));
            Assert.Equal("Personas", card.Charts[0].Title);
        }

        /// <summary>A role that may read only some figures gets only those: a headline figure that is not in the rows is not drawn, and a group with a single figure has no chart.</summary>
        [Fact]
        public void Build_PartialRights_DrawsOnlyWhatWasRead()
        {
            var card = AIVisualBuilder.Build("GetParishOverview", Overview(Figure("Families", 310), Figure("Councils", 4)), "en");

            Assert.NotNull(card);
            Assert.Equal(["Families", "Councils"], card.Kpis.Select(item => item.Label));
            Assert.Empty(card.Charts);
        }

        /// <summary>A chart of figures that are all zero is not drawn (the cards still show the zeros).</summary>
        [Fact]
        public void Build_AllZeroGroup_HasNoChart()
        {
            var card = AIVisualBuilder.Build("GetParishOverview", Overview(Figure("Councils", 0), Figure("Associations", 0), Figure("Communities", 0)), "en");

            Assert.NotNull(card);
            Assert.Empty(card.Charts);
            Assert.Equal(["Councils", "Associations"], card.Kpis.Select(item => item.Label));
        }

        /// <summary>A row whose label is not in the catalog, with no number, or with a negative number is never drawn: free text from the database cannot reach a card.</summary>
        [Fact]
        public void Build_UnknownOrBadRows_AreDropped()
        {
            var rows = Overview(Figure("Parishes", 40), Figure("<script>alert(1)</script>", 7), Figure("Pastors", null), Figure("Staff", -3), new AIDataToolRowResult { Label = null, Number = 4 });

            var card = AIVisualBuilder.Build("GetDioceseOverview", rows, "en");

            Assert.NotNull(card);
            Assert.Equal([("Parishes", 40)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Empty(card.Charts);
        }

        /// <summary>A result with no known figure gives no card.</summary>
        [Fact]
        public void Build_NoKnownFigure_IsNull()
        {
            Assert.Null(AIVisualBuilder.Build("GetParishOverview", Overview(Figure("Something else", 3)), "en"));
            Assert.Null(AIVisualBuilder.Build("GetParishOverview", new AIDataToolResult(), "en"));
        }

        /// <summary>A tool with no card (announcements, a name search, the Bishop's message) gives none.</summary>
        [Theory]
        [InlineData("GetRecentAnnouncements")]
        [InlineData("FindParish")]
        [InlineData("GetBishopMessage")]
        [InlineData("GetStaffList")]
        [InlineData("GetMassSchedule")]
        [InlineData("")]
        public void Build_ToolWithNoCard_IsNull(string tool)
        {
            Assert.Null(AIVisualBuilder.Build(tool, new AIDataToolResult { Header = new AIDataToolHeaderResult { TotalCount = 9 }, Rows = [Figure("Parishes", 3)] }, "en"));
        }

        /// <summary>The birthdays card uses the exact totals of the header (not the rows), the period as a note, and shows the named and counted-only split only when somebody is withheld.</summary>
        [Fact]
        public void Build_Birthdays_UsesTheHeaderTotals()
        {
            var result = new AIDataToolResult
            {
                Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 25, WithheldCount = 4, PeriodStart = new DateTime(2026, 12, 1), PeriodEnd = new DateTime(2026, 12, 31) },
                Rows = [new AIDataToolRowResult { Label = "A Person", OnDate = new DateTime(2026, 12, 3) }]
            };

            var card = AIVisualBuilder.Build("GetMemberBirthdays", result, "en");

            Assert.NotNull(card);
            Assert.Equal("Birthdays", card.Title);
            Assert.Equal([("Birthdays", 25), ("Named", 21), ("Counted Only", 4)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Equal("2026-12-01 to 2026-12-31", card.Kpis[0].Hint);
            Assert.DoesNotContain(card.Kpis, item => item.Label.Contains("Person", StringComparison.Ordinal));

            result.Header.WithheldCount = 0;
            Assert.Single(AIVisualBuilder.Build("GetBirthdays", result, "es")!.Kpis);
        }

        /// <summary>A period with no birthday and one with no event give no card.</summary>
        [Fact]
        public void Build_EmptyPeriod_IsNull()
        {
            var empty = new AIDataToolResult { Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 0 } };

            Assert.Null(AIVisualBuilder.Build("GetBirthdays", empty, "en"));
            Assert.Null(AIVisualBuilder.Build("GetUpcomingEvents", empty, "en"));
        }

        /// <summary>The upcoming events card shows the exact count and the period, in the language of the chat.</summary>
        [Fact]
        public void Build_UpcomingEvents_ShowsTheCountAndThePeriod()
        {
            var result = new AIDataToolResult { Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 8, PeriodStart = new DateTime(2026, 12, 10), PeriodEnd = new DateTime(2027, 1, 9) } };

            var card = AIVisualBuilder.Build("GetUpcomingEvents", result, "es");

            Assert.NotNull(card);
            Assert.Equal("Próximos Eventos", card.Title);
            var kpi = Assert.Single(card.Kpis);
            Assert.Equal(("Eventos", 8, "2026-12-10 al 2027-01-09"), (kpi.Label, kpi.Value, kpi.Hint));
        }

        /// <summary>A tool with no period gives an empty note.</summary>
        [Fact]
        public void BuildPeriod_NoPeriod_IsEmpty()
        {
            Assert.Equal(string.Empty, AIVisualBuilder.BuildPeriod(new AIDataToolHeaderResult(), "en"));
        }

        /// <summary>Every label of the catalog is Title Case in both languages and every plan names only known figures.</summary>
        [Fact]
        public void Catalog_IsConsistent()
        {
            AIVisualOverviewPlan[] plans = [AIVisualCatalog.DioceseOverview, AIVisualCatalog.ParishOverview];
            foreach (var plan in plans)
            {
                Assert.All(plan.Headline.Concat(plan.Groups.SelectMany(group => group.Figures)), label => Assert.True(AIVisualCatalog.Figures.ContainsKey(label), label));
            }

            Assert.All(AIVisualCatalog.Figures.Values, wording => Assert.All((string[])[wording.English, wording.Spanish], text => Assert.Equal(char.ToUpperInvariant(text[0]), text[0])));
        }
    }
}
