namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIVisual
{
    /// <summary>
    /// Tests for the figure cards of the two Parish statistics tools (<c>GetFamilyStatistics</c>, <c>GetMemberStatistics</c>): headline figures, one chart for each group, the wording of both languages and the focus on the
    /// figure a question names.
    /// </summary>
    public class AIVisualStatisticsTests
    {
        private static AIDataToolResult Rows(params (string Label, int Number)[] figures)
        {
            return new AIDataToolResult
            {
                Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = figures.Length },
                Rows = [.. figures.Select(figure => new AIDataToolRowResult { Label = figure.Label, Number = figure.Number })]
            };
        }

        private static AIDataToolResult MemberRows()
        {
            return Rows(("Members", 900), ("Active members", 850), ("Inactive members", 50), ("Men", 420), ("Women", 480), ("Children under 18", 210), ("Adults 18 to 64", 560), ("Seniors 65 and over", 130), ("New members this year", 40), ("New members in the last 30 days", 6));
        }

        private static AIDataToolResult FamilyRows()
        {
            return Rows(("Active families", 300), ("Inactive families", 20), ("New families this year", 25), ("New families in the last 30 days", 3), ("Families made inactive this year", 4), ("Families transferred out this year", 2), ("Families deleted this year", 1));
        }

        /// <summary>The family statistics card shows the four headline figures and a chart for the state now and one for the changes of the year.</summary>
        [Fact]
        public void Build_FamilyStatistics_HasHeadlineFiguresAndTwoCharts()
        {
            var card = AIVisualBuilder.Build("GetFamilyStatistics", FamilyRows(), "en");

            Assert.NotNull(card);
            Assert.Equal("Family Statistics", card.Title);
            Assert.Equal([("Active Families", 300), ("Inactive Families", 20), ("New Families This Year", 25), ("New Families In The Last 30 Days", 3)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Equal(["Families Now", "Changes This Year"], card.Charts.Select(chart => chart.Title));
            Assert.Equal(4, card.Charts[1].Bars.Count);
        }

        /// <summary>The member statistics card has a gender chart and an age chart, worded in Spanish for a Spanish chat.</summary>
        [Fact]
        public void Build_MemberStatisticsSpanish_UsesSpanishWording()
        {
            var card = AIVisualBuilder.Build("GetMemberStatistics", MemberRows(), "es");

            Assert.NotNull(card);
            Assert.Equal("Estadísticas De Miembros", card.Title);
            Assert.Equal(["Por Género", "Por Edad"], card.Charts.Select(chart => chart.Title));
            Assert.Contains("Mujeres", card.Charts[0].Bars.Select(bar => bar.Label));
            Assert.Equal(3, card.Charts[1].Bars.Count);
        }

        /// <summary>A question that names one figure shows only that figure and no chart.</summary>
        [Fact]
        public void Build_QuestionNamesOneFigure_ShowsOnlyIt()
        {
            var card = AIVisualBuilder.Build("GetMemberStatistics", MemberRows(), "en", "How many women are in the parish?");

            Assert.NotNull(card);
            Assert.Equal([("Women", 480)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Empty(card.Charts);
        }

        /// <summary>A tool that returned no known figure draws no card.</summary>
        [Fact]
        public void Build_NoKnownFigure_GivesNoCard()
        {
            Assert.Null(AIVisualBuilder.Build("GetFamilyStatistics", Rows(("Something else", 5)), "en"));
        }
    }
}
