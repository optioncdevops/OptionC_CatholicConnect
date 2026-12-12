namespace CatholicConnect.AIAssistant.Application.Services.AIDataTool
{
    /// <summary>
    /// Builds the text the model receives from a tool run: the result as clearly delimited UNTRUSTED DATA. Everything that comes from the database is cleaned first (rich text turned into plain text, control and
    /// invisible characters removed, the markers removed, web and e-mail addresses removed, every text clipped) and the block is closed by a marker that carries a random token the data cannot guess, so the data cannot
    /// end its own block and pass for an instruction. Pure functions, no state.
    /// </summary>
    public static partial class AIDataToolText
    {
        /// <summary>The time a pattern match may take, in milliseconds.</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>The number of random bytes of the marker token (16 hexadecimal characters).</summary>
        public const int TokenBytes = 8;

        /// <summary>A web address (with a scheme, or starting with www).</summary>
        [GeneratedRegex(@"\b(?:https?|ftps?|wss?)://\S+|(?<![\w./:@\-])www\.\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex UrlRegex { get; }

        /// <summary>An e-mail address.</summary>
        [GeneratedRegex(@"[\w.+\-]+@[\w\-]+(?:\.[\w\-]+)+", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex EmailRegex { get; }

        /// <summary>A run of white space.</summary>
        [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex WhiteSpaceRegex { get; }

        /// <summary>
        /// Creates the random token of the markers of one data block (unpredictable, so the data inside cannot write the closing marker).
        /// </summary>
        /// <returns>The token: 16 hexadecimal characters.</returns>
        public static string NewToken()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenBytes));
        }

        /// <summary>
        /// Cleans a text that comes from the database before it is shown to the model: rich text becomes plain text, control, line and invisible characters become a space, the marker characters are removed, web and e-mail
        /// addresses are replaced by a mark, white space is collapsed and the text is clipped at a word boundary.
        /// </summary>
        /// <param name="value">The text, or null.</param>
        /// <param name="maxLength">The longest result, the clipping mark included.</param>
        /// <returns>The clean text; empty when there is none.</returns>
        public static string Clean(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string text = value.Contains('<', StringComparison.Ordinal) ? ConversionHelper.RichTextToText(value) : value;
            text = new string([.. text.Select(character => char.IsControl(character) || char.GetUnicodeCategory(character) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? ' ' : character)
                .Where(character => char.GetUnicodeCategory(character) != UnicodeCategory.Format)]);
            text = text.Replace("<<<", " ", StringComparison.Ordinal).Replace(">>>", " ", StringComparison.Ordinal);
            text = UrlRegex.Replace(text, AIDataToolPrompt.LinkRemoved);
            text = EmailRegex.Replace(text, AIDataToolPrompt.EmailRemoved);
            text = WhiteSpaceRegex.Replace(text, " ").Trim();
            return ConversionHelper.ToClippedText(text, maxLength);
        }

        /// <summary>
        /// Builds the user turn that carries the result of one tool run: the opening line, the begin marker, the status, the period, the totals, the rows, the end marker and the closing instruction. A denied or failed run
        /// carries a status and no rows. The header says the real total, how many people are not named, and how many rows exist beyond those shown.
        /// </summary>
        /// <param name="token">The random token of the markers (<see cref="NewToken"/>).</param>
        /// <param name="tool">The tool that ran.</param>
        /// <param name="run">How the run ended and what it returned.</param>
        /// <returns>The text of the turn.</returns>
        public static string BuildResultBlock(string token, AIDataToolDefinition tool, AIDataToolRunResult run)
        {
            ArgumentNullException.ThrowIfNull(tool);
            ArgumentNullException.ThrowIfNull(run);
            var lines = new List<string>();
            if (run.Status == AIDataToolRunStatus.Denied)
            {
                lines.Add(AIDataToolPrompt.StatusDenied);
            }
            else if (run.Status == AIDataToolRunStatus.Error)
            {
                lines.Add(AIDataToolPrompt.StatusError);
            }
            else
            {
                lines.AddRange(BuildDataLines(run.Result ?? new AIDataToolResult()));
            }

            var body = new List<string> { $"{AIDataToolPrompt.ResultLead}{tool.Code}{AIDataToolPrompt.ResultMid}", $"{AIDataToolPrompt.BeginMarker}{token}{AIDataToolPrompt.MarkerTail}" };
            body.AddRange(lines);
            body.Add($"{AIDataToolPrompt.EndMarker}{token}{AIDataToolPrompt.MarkerTail}");
            body.Add(AIDataToolPrompt.ResultClosing);
            return string.Join('\n', body);
        }

        /// <summary>
        /// Builds the lines of a successful run: the status, the period, the totals and the cleaned rows, within the size budget of one block.
        /// </summary>
        /// <param name="result">The header and rows of the tool.</param>
        /// <returns>The lines, without the markers.</returns>
        public static IReadOnlyList<string> BuildDataLines(AIDataToolResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            var header = result.Header;
            var lines = new List<string> { AIDataToolPrompt.StatusOk };
            if (header.PeriodStart is not null && header.PeriodEnd is not null)
            {
                string zone = string.IsNullOrWhiteSpace(header.TimeZoneId) ? string.Empty : $"{AIDataToolPrompt.PeriodZone}{Clean(header.TimeZoneId, AIDataToolRequestLimits.LabelMaxChars)})";
                lines.Add($"{AIDataToolPrompt.PeriodLine}{ConversionHelper.FormatIsoDate(header.PeriodStart.Value)}{AIDataToolPrompt.PeriodTo}{ConversionHelper.FormatIsoDate(header.PeriodEnd.Value)}{zone}");
            }

            lines.Add($"{AIDataToolPrompt.TotalLine}{header.TotalCount.ToString(CultureInfo.InvariantCulture)}");
            if (header.WithheldCount > 0)
            {
                lines.Add($"{AIDataToolPrompt.WithheldLine}{header.WithheldCount.ToString(CultureInfo.InvariantCulture)}{AIDataToolPrompt.WithheldTail}");
            }

            int more = header.TotalCount - header.WithheldCount - result.Rows.Count;
            if (more > 0)
            {
                lines.Add($"{AIDataToolPrompt.MoreLine}{more.ToString(CultureInfo.InvariantCulture)}{AIDataToolPrompt.MoreTail}");
            }

            lines.Add(result.Rows.Count == 0 ? AIDataToolPrompt.NoRows : AIDataToolPrompt.RowsLine);
            int size = lines.Sum(line => line.Length);
            foreach (var row in result.Rows)
            {
                string line = BuildRowLine(row);
                if (size + line.Length > AIDataToolRequestLimits.BlockMaxChars)
                {
                    lines.Add(AIDataToolPrompt.Truncated);
                    break;
                }

                lines.Add(line);
                size += line.Length;
            }

            return lines;
        }

        /// <summary>
        /// Builds the line of one row: the label, then the detail, the date, the last day and the number when the row has them, each cleaned and clipped.
        /// </summary>
        /// <param name="row">The row of the tool.</param>
        /// <returns>The line, starting with a dash.</returns>
        public static string BuildRowLine(AIDataToolRowResult row)
        {
            ArgumentNullException.ThrowIfNull(row);
            string label = Clean(row.Label, AIDataToolRequestLimits.LabelMaxChars);
            bool isMessage = label.EndsWith(AIDataToolRequestLimits.MessageLabelSuffix, StringComparison.OrdinalIgnoreCase);
            string detail = Clean(row.Detail, isMessage ? AIDataToolRequestLimits.MessageMaxChars : AIDataToolRequestLimits.DetailMaxChars);
            var parts = new List<string> { label };
            if (detail.Length > 0)
            {
                parts.Add(detail);
            }

            if (row.OnDate is not null)
            {
                parts.Add($"date {ConversionHelper.FormatIsoDate(row.OnDate.Value)}");
            }

            if (row.EndDate is not null)
            {
                parts.Add($"until {ConversionHelper.FormatIsoDate(row.EndDate.Value)}");
            }

            if (row.Number is not null)
            {
                parts.Add($"number {row.Number.Value.ToString(CultureInfo.InvariantCulture)}");
            }

            return "- " + string.Join(" | ", parts);
        }
    }
}
