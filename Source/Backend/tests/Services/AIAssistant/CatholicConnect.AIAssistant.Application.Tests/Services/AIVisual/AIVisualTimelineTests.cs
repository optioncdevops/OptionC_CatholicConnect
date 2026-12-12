namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIVisual
{
    /// <summary>
    /// Tests for <see cref="AIVisualBuilder.BuildTimeline"/>: the chart asked for by the user counts the rows of an events or birthdays run per day (a period of up to a week) or per week, in date order with empty days as 0, and
    /// is drawn only when the rows are complete, so it is never wrong.
    /// </summary>
    public class AIVisualTimelineTests
    {
        private static readonly DateTime _monday = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Unspecified);

        private static AIDataToolResult Run(int days, int total, int withheld, params int[] dayOffsets)
        {
            return new AIDataToolResult
            {
                Header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = total, WithheldCount = withheld, PeriodStart = _monday, PeriodEnd = _monday.AddDays(days - 1) },
                Rows = [.. dayOffsets.Select(offset => new AIDataToolRowResult { Label = "row", OnDate = _monday.AddDays(offset) })]
            };
        }

        /// <summary>A week of events is counted per day in date order, and a day with none is a bar of 0.</summary>
        [Fact]
        public void BuildTimeline_EventsInAWeek_CountsPerDay()
        {
            var chart = AIVisualBuilder.BuildTimeline("GetUpcomingEvents", Run(7, 4, 0, 0, 0, 2, 6), "en");

            Assert.NotNull(chart);
            Assert.Equal("Events By Day", chart.Title);
            Assert.Equal(7, chart.Bars.Count);
            Assert.Equal([("2026-12-07", 2), ("2026-12-08", 0), ("2026-12-09", 1), ("2026-12-10", 0), ("2026-12-11", 0), ("2026-12-12", 0), ("2026-12-13", 1)], chart.Bars.Select(bar => (bar.Label, bar.Value)));
        }

        /// <summary>A longer period is counted per week, each bar named by the first day of its week, and the last week may be shorter.</summary>
        [Fact]
        public void BuildTimeline_EventsInAMonth_CountsPerWeekAndSpanish()
        {
            var chart = AIVisualBuilder.BuildTimeline("GetUpcomingEvents", Run(30, 5, 0, 0, 3, 7, 20, 29), "es");

            Assert.NotNull(chart);
            Assert.Equal("Eventos Por Semana Desde", chart.Title);
            Assert.Equal([("2026-12-07", 2), ("2026-12-14", 1), ("2026-12-21", 1), ("2026-12-28", 0), ("2027-01-04", 1)], chart.Bars.Select(bar => (bar.Label, bar.Value)));
        }

        /// <summary>Birthdays with no one withheld are titled Birthdays; with some withheld the chart says Named, because the withheld ones have no date to count.</summary>
        [Fact]
        public void BuildTimeline_Birthdays_NamesTheTitleByWhoIsCounted()
        {
            var all = AIVisualBuilder.BuildTimeline("GetMemberBirthdays", Run(7, 2, 0, 1, 1), "en");
            var named = AIVisualBuilder.BuildTimeline("GetBirthdays", Run(7, 5, 3, 1, 4), "en");

            Assert.Equal("Birthdays By Day", all!.Title);
            Assert.Equal("Named Birthdays By Day", named!.Title);
            Assert.Equal(2, named.Bars.Sum(bar => bar.Value));
        }

        /// <summary>Rows that are not complete give no chart: the row limit cut the list, a row lies outside the period, or a row has no date.</summary>
        [Fact]
        public void BuildTimeline_IncompleteRows_ReturnsNull()
        {
            Assert.Null(AIVisualBuilder.BuildTimeline("GetUpcomingEvents", Run(7, 9, 0, 0, 1, 2), "en"));
            Assert.Null(AIVisualBuilder.BuildTimeline("GetUpcomingEvents", Run(7, 2, 0, 1, 9), "en"));
            var noDate = Run(7, 2, 0, 1, 2);
            noDate.Rows[0].OnDate = null;
            Assert.Null(AIVisualBuilder.BuildTimeline("GetUpcomingEvents", noDate, "en"));
        }

        /// <summary>A tool with no timeline, a one-day period, no period and no rows give no chart.</summary>
        [Fact]
        public void BuildTimeline_NotApplicable_ReturnsNull()
        {
            Assert.Null(AIVisualBuilder.BuildTimeline("GetDioceseOverview", Run(7, 1, 0, 1), "en"));
            Assert.Null(AIVisualBuilder.BuildTimeline("GetUpcomingEvents", Run(1, 1, 0, 0), "en"));
            Assert.Null(AIVisualBuilder.BuildTimeline("GetUpcomingEvents", new AIDataToolResult { Header = new AIDataToolHeaderResult { TotalCount = 1 }, Rows = [new AIDataToolRowResult { OnDate = _monday }] }, "en"));
            Assert.Null(AIVisualBuilder.BuildTimeline("GetUpcomingEvents", Run(7, 0, 0), "en"));
        }
    }
}
