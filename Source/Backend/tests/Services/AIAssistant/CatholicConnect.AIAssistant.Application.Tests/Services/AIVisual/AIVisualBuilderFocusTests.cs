namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIVisual
{
    /// <summary>
    /// Tests for the focused card of <see cref="AIVisualBuilder"/> and for <see cref="AIVisualObservations"/>: a question that names figures shows only those (no chart), a question that asks for the whole picture or a chart
    /// keeps the full card, every card carries its source, and observations (the largest, the empty ones) are written only for three or more figures, from the numbers alone.
    /// </summary>
    public class AIVisualBuilderFocusTests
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
            return Overview(Figure("Parishes", 222), Figure("Mission parishes", 12), Figure("Vicariates", 0), Figure("Pastors", 55), Figure("Staff", 20), Figure("Religious men", 30), Figure("Religious women", 80), Figure("Seminarians", 9), Figure("Institutes", 0), Figure("Ministry bodies", 7), Figure("Programs", 3), Figure("Families in the parishes", 5200), Figure("Members in the parishes", 18000));
        }

        /// <summary>"How many parishes are in the diocese?" shows only the Parishes figure: one card, no chart, no observation.</summary>
        [Fact]
        public void Build_QuestionNamesOneFigure_ShowsOnlyThatFigure()
        {
            var card = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en", "How many parishes are in the diocese?");

            Assert.NotNull(card);
            Assert.Equal([("Parishes", 222)], card.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Empty(card.Charts);
            Assert.Empty(card.Observations);
            Assert.Equal("Diocese Dashboard", card.Source);
        }

        /// <summary>Several named figures are shown in the order of the question, in the language of the chat.</summary>
        [Fact]
        public void Build_QuestionNamesSeveralFigures_ShowsThoseOnly()
        {
            var english = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en", "How many pastors and parishes do we have?");
            var spanish = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "es", "¿Cuántos párrocos y parroquias hay?");

            Assert.Equal([("Pastors", 55), ("Parishes", 222)], english!.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Equal([("Párrocos", 55), ("Parroquias", 222)], spanish!.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Equal("Tablero De La Diócesis", spanish.Source);
        }

        /// <summary>A figure the question names but the tool did not return (the role may not read it) is not shown; when none of the named figures was returned the full card is shown.</summary>
        [Fact]
        public void Build_NamedFigureNotReturned_IsNotShown()
        {
            var partial = AIVisualBuilder.Build("GetDioceseOverview", Overview(Figure("Parishes", 40), Figure("Staff", 3)), "en", "How many parishes and pastors?");
            var none = AIVisualBuilder.Build("GetDioceseOverview", Overview(Figure("Parishes", 40), Figure("Staff", 3)), "en", "How many pastors?");

            Assert.Equal(["Parishes"], partial!.Kpis.Select(item => item.Label));
            Assert.Equal(["Parishes"], none!.Kpis.Select(item => item.Label));
        }

        /// <summary>A question that asks for an overview, a summary or a chart, or that names no figure, keeps the full card with its charts.</summary>
        /// <param name="question">The question.</param>
        [Theory]
        [InlineData("Give me an overview of the diocese")]
        [InlineData("Show the diocese dashboard")]
        [InlineData("summary of the parishes")]
        [InlineData("show a chart of the parishes")]
        [InlineData("Dame un resumen de las parroquias")]
        [InlineData("tell me about the diocese")]
        [InlineData(null)]
        public void Build_WholePictureOrNoFigure_ShowsTheFullCard(string? question)
        {
            var card = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en", question);

            Assert.NotNull(card);
            Assert.Equal(["Parishes", "Pastors", "Families In The Parishes", "Members In The Parishes"], card.Kpis.Select(item => item.Label));
            Assert.Equal(["People", "Organizations"], card.Charts.Select(chart => chart.Title));
        }

        /// <summary>The Parish overview is focused the same way, and "families" names the Families figure the tool returned.</summary>
        [Fact]
        public void Build_ParishOverview_IsFocused()
        {
            var rows = Overview(Figure("Families", 310), Figure("Members", 900), Figure("Councils", 4), Figure("Associations", 6), Figure("Communities", 2), Figure("Institutions", 1));

            var card = AIVisualBuilder.Build("GetParishOverview", rows, "en", "How many families are in the parish?");

            Assert.Equal([("Families", 310)], card!.Kpis.Select(item => (item.Label, item.Value)));
            Assert.Empty(card.Charts);
            Assert.Equal("Parish Dashboard", card.Source);
        }

        /// <summary>The birthdays and events cards carry their source and no observations.</summary>
        [Fact]
        public void Build_BirthdaysAndEvents_CarryTheirSource()
        {
            var header = new AIDataToolHeaderResult { Outcome = AIDataToolProcedureOutcome.Ok, TotalCount = 5, WithheldCount = 2 };
            var result = new AIDataToolResult { Header = header };

            var birthdays = AIVisualBuilder.Build("GetBirthdays", result, "en");
            var events = AIVisualBuilder.Build("GetUpcomingEvents", result, "es");

            Assert.Equal("Birthdays", birthdays!.Source);
            Assert.Equal("Eventos", events!.Source);
            Assert.Empty(birthdays.Observations);
            Assert.Empty(events.Observations);
        }

        /// <summary>The full diocese card carries the largest figure of each chart and the figures with no records, from the numbers alone.</summary>
        [Fact]
        public void Build_FullCard_HasObservations()
        {
            var card = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en");

            Assert.NotNull(card);
            Assert.Equal(["Largest in People: Religious Women (80).", "Largest in Organizations: Parishes (222).", "Vicariates and Institutes have no records."], card.Observations);
            Assert.True(card.Observations.Count <= AIVisualLimits.MaxObservations);
        }

        /// <summary>The observations are written in Spanish for a Spanish chat.</summary>
        [Fact]
        public void Build_FullCard_SpanishObservations()
        {
            var card = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "es");

            Assert.NotNull(card);
            Assert.Equal("Mayor en Personas: Religiosas (80).", card.Observations[0]);
            Assert.Equal("Vicariatos y Institutos no tienen registros.", card.Observations[2]);
        }

        /// <summary>A card with one or two figures has no observation; a focused card with three figures does, and a single empty figure is "has no records".</summary>
        [Fact]
        public void Observations_NeedThreeFigures()
        {
            var one = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en", "How many vicariates?");
            var two = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en", "How many vicariates and pastors?");
            var three = AIVisualBuilder.Build("GetDioceseOverview", DioceseRows(), "en", "How many vicariates, pastors and parishes?");

            Assert.Empty(one!.Observations);
            Assert.Empty(two!.Observations);
            Assert.Equal(["Largest figure: Parishes (222).", "Vicariates has no records."], three!.Observations);
        }

        /// <summary>A tie for the largest figure and a chart of zeros give no "largest" sentence (nothing is claimed that the numbers do not show).</summary>
        [Fact]
        public void Observations_TieOrZeros_ClaimNothing()
        {
            var card = new AIVisualCardResult { Kpis = [new() { Label = "A", Value = 5 }, new() { Label = "B", Value = 5 }, new() { Label = "C", Value = 0 }, new() { Label = "D", Value = 0 }] };

            Assert.Equal(["C and D have no records."], AIVisualObservations.Build(card, "en"));
            Assert.Equal(["C y D no tienen registros."], AIVisualObservations.Build(card, "es"));
            Assert.Empty(AIVisualObservations.Build(new AIVisualCardResult(), "en"));
        }
    }
}
