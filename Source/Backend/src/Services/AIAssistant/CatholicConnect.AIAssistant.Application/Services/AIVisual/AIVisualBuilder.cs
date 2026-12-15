namespace CatholicConnect.AIAssistant.Application.Services.AIVisual
{
    /// <summary>
    /// Builds the figure cards and charts of a data answer from the rows of a tool run. Pure functions, no state, no model: every number is one the portal's own procedure counted for the signed-in user's role, and every label comes
    /// from <see cref="AIVisualCatalog"/>, so what is drawn is exactly what the user may read and nothing the model wrote.
    /// </summary>
    public static class AIVisualBuilder
    {
        /// <summary>
        /// Builds the card of one tool run.
        /// </summary>
        /// <param name="toolCode">The code of the tool that ran.</param>
        /// <param name="result">The header and rows the tool returned.</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <param name="question">The user's message the tool ran for; an overview card then shows only the figures it names (see <see cref="AIVisualFocus"/>). Null shows the full card.</param>
        /// <returns>The card; null when the tool has no card or gave no figures.</returns>
        public static AIVisualCardResult? Build(string toolCode, AIDataToolResult result, string language, string? question = null)
        {
            ArgumentNullException.ThrowIfNull(toolCode);
            ArgumentNullException.ThrowIfNull(result);
            return toolCode switch
            {
                AIVisualCatalog.DioceseOverviewTool => BuildOverview(result, AIVisualCatalog.DioceseOverview, language, question),
                AIVisualCatalog.ParishOverviewTool => BuildOverview(result, AIVisualCatalog.ParishOverview, language, question),
                AIVisualCatalog.FamilyStatisticsTool => BuildOverview(result, AIVisualCatalog.FamilyStatistics, language, question),
                AIVisualCatalog.MemberStatisticsTool => BuildOverview(result, AIVisualCatalog.MemberStatistics, language, question),
                AIVisualCatalog.DioceseBirthdaysTool or AIVisualCatalog.ParishBirthdaysTool => BuildBirthdays(result, language),
                AIVisualCatalog.UpcomingEventsTool => BuildEvents(result, language),
                _ => null
            };
        }

        /// <summary>
        /// Builds the card of an overview tool. By default it shows the headline figures the role may read and a bar chart for each group of figures that share a scale. When the user's question names one or more figures
        /// ("How many parishes are in the diocese?"), the card shows ONLY those figures (the ones the role may read), as cards with no chart; a question that asks for the whole picture (an overview, a summary, a chart ...)
        /// or names no figure keeps the full card.
        /// </summary>
        /// <param name="result">The rows of the tool: Label = the figure, Number = the count.</param>
        /// <param name="plan">How the overview is shown.</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <param name="question">The user's message, or null for the full card.</param>
        /// <returns>The card, with its source and (for three or more figures) its observations; null when no figure is known.</returns>
        public static AIVisualCardResult? BuildOverview(AIDataToolResult result, AIVisualOverviewPlan plan, string language, string? question = null)
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentNullException.ThrowIfNull(plan);
            bool spanish = AIChatMessages.Spanish.Equals(language, StringComparison.OrdinalIgnoreCase);
            var values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in result.Rows.Where(row => row.Label is not null && row.Number is >= 0 && AIVisualCatalog.Figures.ContainsKey(row.Label)))
            {
                values[row.Label!] = row.Number!.Value;
            }

            // The figures the card can show: the plan's own, and only the ones the tool returned (a figure the role may not read is simply not there)
            var shown = plan.Headline.Concat(plan.Groups.SelectMany(group => group.Figures)).Distinct(StringComparer.OrdinalIgnoreCase).Where(values.ContainsKey).ToList();
            var focus = AIVisualFocus.FindFigures(question, shown);
            var card = new AIVisualCardResult
            {
                Title = spanish ? plan.Spanish : plan.English,
                Source = spanish ? plan.SourceSpanish : plan.SourceEnglish,
                Kpis = [.. (focus.Count > 0 ? focus : plan.Headline.Where(values.ContainsKey)).Select(label => new AIVisualKpiResult { Label = spanish ? AIVisualCatalog.Figures[label].Spanish : AIVisualCatalog.Figures[label].English, Value = values[label] })]
            };
            foreach (var group in plan.Groups.Where(_ => focus.Count == 0))
            {
                var bars = group.Figures.Where(values.ContainsKey).Select(label => new AIVisualBarResult { Label = spanish ? AIVisualCatalog.Figures[label].Spanish : AIVisualCatalog.Figures[label].English, Value = values[label] }).OrderByDescending(bar => bar.Value).ToList();
                if (bars.Count >= AIVisualLimits.MinBars && bars.Any(bar => bar.Value > 0))
                {
                    card.Charts.Add(new AIVisualChartResult { Title = spanish ? group.Spanish : group.English, Bars = bars });
                }
            }

            if (card.Kpis.Count == 0 && card.Charts.Count == 0)
            {
                return null;
            }

            card.Observations = [.. AIVisualObservations.Build(card, language)];
            return card;
        }

        /// <summary>
        /// Builds the card of a birthdays tool: how many birthdays the period has and how many of them are named in the answer. The totals are the header's exact counts, not the rows (the rows may be fewer than the total).
        /// </summary>
        /// <param name="result">The header of the tool: TotalCount, WithheldCount and the period.</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <returns>The card; null when the period has no birthday.</returns>
        public static AIVisualCardResult? BuildBirthdays(AIDataToolResult result, string language)
        {
            ArgumentNullException.ThrowIfNull(result);
            var header = result.Header;
            if (header.TotalCount <= 0)
            {
                return null;
            }

            int withheld = Math.Clamp(header.WithheldCount, 0, header.TotalCount);
            var card = new AIVisualCardResult
            {
                Title = AIVisualTexts.Get(AIVisualText.BirthdaysTitle, language),
                Source = AIVisualTexts.Get(AIVisualText.Birthdays, language),
                Kpis = [new AIVisualKpiResult { Label = AIVisualTexts.Get(AIVisualText.Birthdays, language), Value = header.TotalCount, Hint = BuildPeriod(header, language) }]
            };
            if (withheld > 0)
            {
                card.Kpis.Add(new AIVisualKpiResult { Label = AIVisualTexts.Get(AIVisualText.Named, language), Value = header.TotalCount - withheld });
                card.Kpis.Add(new AIVisualKpiResult { Label = AIVisualTexts.Get(AIVisualText.NotNamed, language), Value = withheld });
            }

            return card;
        }

        /// <summary>
        /// Builds the card of the upcoming events tool: how many events fall in the period (the header's exact count).
        /// </summary>
        /// <param name="result">The header of the tool: TotalCount and the period.</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <returns>The card; null when no event falls in the period.</returns>
        public static AIVisualCardResult? BuildEvents(AIDataToolResult result, string language)
        {
            ArgumentNullException.ThrowIfNull(result);
            if (result.Header.TotalCount <= 0)
            {
                return null;
            }

            return new AIVisualCardResult
            {
                Title = AIVisualTexts.Get(AIVisualText.EventsTitle, language),
                Source = AIVisualTexts.Get(AIVisualText.Events, language),
                Kpis = [new AIVisualKpiResult { Label = AIVisualTexts.Get(AIVisualText.Events, language), Value = result.Header.TotalCount, Hint = BuildPeriod(result.Header, language) }]
            };
        }

        /// <summary>
        /// Builds the timeline chart of an events or birthdays run, drawn only when the user asked for a chart: how many events start, or birthdays fall, on each day of a period of up to a week (<see cref="AIVisualLimits.MaxDayBars"/> days),
        /// or in each week of a longer one. The bars are in date order and a day with none is a bar of 0. It is built only from the rows when they are complete: every row the header counts as named is there and lies in the
        /// period. A partial list (the row limit cut it, or an event began before the period) gives no chart, never a wrong one.
        /// </summary>
        /// <param name="toolCode">The code of the tool that ran.</param>
        /// <param name="result">The header and rows the tool returned.</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <returns>The chart; null when the tool has no timeline, the period is one day or has no dates, or the rows are not complete.</returns>
        public static AIVisualChartResult? BuildTimeline(string toolCode, AIDataToolResult result, string language)
        {
            ArgumentNullException.ThrowIfNull(toolCode);
            ArgumentNullException.ThrowIfNull(result);
            var header = result.Header;
            bool events = AIVisualCatalog.UpcomingEventsTool.Equals(toolCode, StringComparison.Ordinal);
            bool birthdays = AIVisualCatalog.DioceseBirthdaysTool.Equals(toolCode, StringComparison.Ordinal) || AIVisualCatalog.ParishBirthdaysTool.Equals(toolCode, StringComparison.Ordinal);
            if ((!events && !birthdays) || header.PeriodStart is null || header.PeriodEnd is null)
            {
                return null;
            }

            var start = header.PeriodStart.Value.Date;
            int days = (header.PeriodEnd.Value.Date - start).Days + 1;
            int withheld = birthdays ? Math.Clamp(header.WithheldCount, 0, header.TotalCount) : 0;
            int expected = header.TotalCount - withheld;
            var dated = result.Rows.Where(row => row.OnDate is not null && row.OnDate.Value.Date >= start && row.OnDate.Value.Date < start.AddDays(days)).ToList();
            if (days < AIVisualLimits.MinBars || expected <= 0 || dated.Count != expected || result.Rows.Count != expected)
            {
                return null;
            }

            bool perDay = days <= AIVisualLimits.MaxDayBars;
            int step = perDay ? 1 : AIVisualLimits.WeekDays;
            int buckets = (days + step - 1) / step;
            int[] counts = new int[buckets];
            foreach (var row in dated)
            {
                counts[(row.OnDate!.Value.Date - start).Days / step]++;
            }

            var bars = Enumerable.Range(0, buckets).Select(index => new AIVisualBarResult { Label = ConversionHelper.FormatIsoDate(start.AddDays(index * step)), Value = counts[index] }).ToList();
            string subject = events ? AIVisualTexts.Get(AIVisualText.Events, language) : AIVisualTexts.Get(withheld > 0 ? AIVisualText.NamedBirthdays : AIVisualText.Birthdays, language);
            return new AIVisualChartResult { Title = $"{subject} {AIVisualTexts.Get(perDay ? AIVisualText.ByDay : AIVisualText.ByWeek, language)}", Bars = bars };
        }

        /// <summary>
        /// Writes the period of a tool as one short note: the first day, a word and the last day, in ISO form.
        /// </summary>
        /// <param name="header">The header of the tool.</param>
        /// <param name="language">The language of the chat: en or es.</param>
        /// <returns>The note; empty when the tool has no period.</returns>
        public static string BuildPeriod(AIDataToolHeaderResult header, string language)
        {
            ArgumentNullException.ThrowIfNull(header);
            return header.PeriodStart is null || header.PeriodEnd is null ? string.Empty : $"{ConversionHelper.FormatIsoDate(header.PeriodStart.Value)} {AIVisualTexts.Get(AIVisualText.PeriodTo, language)} {ConversionHelper.FormatIsoDate(header.PeriodEnd.Value)}";
        }
    }
}
