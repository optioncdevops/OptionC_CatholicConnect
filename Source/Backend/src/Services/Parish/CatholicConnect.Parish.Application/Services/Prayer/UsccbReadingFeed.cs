namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Implementation of IUsccbReadingFeed that reads the public daily readings page of the USCCB website (bible.usccb.org).
    /// Service Responsibility:
    /// - Downloads the page of a date (MMddyy.cfm) and extracts the liturgical day and the readings, the psalm response and the acclamation.
    /// - Never throws for a website problem: an unreachable website or an unexpected page gives null and a warning in the log.
    /// </summary>
    public partial class UsccbReadingFeed(HttpClient httpClient, IOptions<ReadingFeedSetting> options, ILogger<UsccbReadingFeed> logger): IUsccbReadingFeed
    {
        /// <summary>Matches the liturgical day title of the page.</summary>
        [GeneratedRegex(@"b-lectionary.*?<h2>(?<title>.*?)</h2>", RegexOptions.Singleline)]
        private static partial Regex TitlePattern { get; }

        /// <summary>Matches one reading block: its heading, its scripture address and its body.</summary>
        [GeneratedRegex(@"<h3 class=""name"">(?<name>.*?)</h3>\s*<div class=""address"">(?<address>.*?)</div>\s*</div>\s*<div class=""content-body"">(?<body>.*?)</div>", RegexOptions.Singleline)]
        private static partial Regex BlockPattern { get; }

        /// <summary>Matches the line and paragraph breaks of a body.</summary>
        [GeneratedRegex(@"<br\s*/?>|</p>", RegexOptions.IgnoreCase)]
        private static partial Regex LineBreakPattern { get; }

        /// <summary>Matches an HTML tag.</summary>
        [GeneratedRegex(@"<(?:""[^""]*""|'[^']*'|[^>""'])+>")]
        private static partial Regex TagPattern { get; }

        /// <summary>Matches the "R." marker that starts a psalm response or an acclamation line.</summary>
        [GeneratedRegex(@"^R\.\s*(\([^)]*\)\s*)?")]
        private static partial Regex ResponsePattern { get; }

        /// <summary>Matches a run of white space.</summary>
        [GeneratedRegex(@"\s+")]
        private static partial Regex SpacePattern { get; }

        #region GET Methods

        /// <summary>
        /// Gets the readings of one date from the USCCB page.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the reading sync the full text of a day.
        /// Request Flow: ReadingService.SyncAsync() -> UsccbReadingFeed.FetchAsync() -> USCCB website.
        /// Validation Details: The date must be yyyy-MM-dd; the page must hold a title, a first reading and a Gospel.
        /// Business Logic: Downloads the date page with the configured timeout, cuts the title and every reading block out of it, turns paragraphs and line breaks into one verse per line, takes the psalm response and the acclamation text out of the body, and keeps the first block of each kind.
        /// Repository Interaction: None.
        /// Response Details: The day, or null when the website is unreachable, times out or the page cannot be read. A cancellation requested by the caller is thrown, not turned into null.
        /// </remarks>
        /// <param name="date">The reading date as yyyy-MM-dd.</param>
        /// <param name="cancellationToken">Stops the download when the caller is cancelled.</param>
        /// <returns>The day, or null.</returns>
        public async Task<ReadingFeedDTO?> FetchAsync(string date, CancellationToken cancellationToken = default)
        {
            try
            {
                var setting = options.Value;
                if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                {
                    return null;
                }

                string sourceUrl = $"{setting.BaseUrl.TrimEnd('/')}/{day.ToString("MMddyy", CultureInfo.InvariantCulture)}.cfm";
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cancellation.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(setting.TimeoutSeconds, 1, ReadingFeedSetting.MaxTimeoutSeconds)));
                string html = await httpClient.GetStringAsync(sourceUrl, cancellation.Token);

                var titleMatch = TitlePattern.Match(html);
                string title = titleMatch.Success ? SpacePattern.Replace(WebUtility.HtmlDecode(TagPattern.Replace(titleMatch.Groups["title"].Value, string.Empty)), " ").Trim() : string.Empty;
                var sections = new List<ReadingFeedSectionDTO>();
                foreach (Match block in BlockPattern.Matches(html))
                {
                    string heading = SpacePattern.Replace(WebUtility.HtmlDecode(TagPattern.Replace(block.Groups["name"].Value, string.Empty)), " ").Trim().ToLowerInvariant();
                    ReadingKind? kind = heading switch
                    {
                        "reading 1" or "reading i" or "first reading" => ReadingKind.First,
                        "responsorial psalm" => ReadingKind.Psalm,
                        "reading 2" or "reading ii" or "second reading" => ReadingKind.Second,
                        "gospel" => ReadingKind.Gospel,
                        _ when heading.Contains("alleluia", StringComparison.Ordinal) || heading.Contains("verse before the gospel", StringComparison.Ordinal) || heading.Contains("gospel acclamation", StringComparison.Ordinal) => ReadingKind.Acclamation,
                        _ => null
                    };
                    if (kind is null || sections.Any(section => section.Kind == (int)kind))
                    {
                        continue;
                    }

                    string reference = SpacePattern.Replace(WebUtility.HtmlDecode(TagPattern.Replace(block.Groups["address"].Value.Replace("</a>", "; ", StringComparison.OrdinalIgnoreCase), string.Empty)), " ").Trim(' ', ';');
                    string body = WebUtility.HtmlDecode(TagPattern.Replace(LineBreakPattern.Replace(block.Groups["body"].Value, "\n"), string.Empty)).Replace(' ', ' ');
                    var lines = body.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
                    string summary = string.Empty;
                    if (kind == ReadingKind.Psalm)
                    {
                        summary = lines.Where(line => line.StartsWith("R.", StringComparison.Ordinal)).Select(line => ResponsePattern.Replace(line, string.Empty).Trim()).FirstOrDefault(line => line.Length > 0) ?? string.Empty;
                        lines = [.. lines.Where(line => !line.StartsWith("R.", StringComparison.Ordinal))];
                    }
                    else if (kind == ReadingKind.Acclamation)
                    {
                        lines = [.. lines.Select(line => ResponsePattern.Replace(line, string.Empty).Trim())];
                    }

                    sections.Add(new ReadingFeedSectionDTO { Kind = (int)kind, Reference = reference.Length <= 100 ? reference : reference[..100], Summary = summary.Length <= 300 ? summary : summary[..300], Text = string.Join('\n', lines) });
                }

                if (title.Length == 0 || !sections.Any(section => section.Kind == (int)ReadingKind.First) || !sections.Any(section => section.Kind == (int)ReadingKind.Gospel))
                {
                    AppLogger.LogWarning(logger, null, ParishLogMessages.ReadingFeedPageUnexpected, date);
                    return null;
                }

                return new ReadingFeedDTO { Date = date, Title = title.Length <= 255 ? title : title[..255], Translation = setting.Translation, SourceUrl = sourceUrl, Sections = [.. sections.OrderBy(section => section.Kind)] };
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                AppLogger.LogWarning(logger, ex, ParishLogMessages.ReadingFeedFetchFailed, date);
                return null;
            }
        }

        #endregion GET Methods
    }
}
