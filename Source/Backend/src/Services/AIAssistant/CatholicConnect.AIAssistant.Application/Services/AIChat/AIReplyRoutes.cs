namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Makes the reply of the model fit for an office user: the portal routes the model writes (so the server can build the navigation card and screen the pages) are taken out of the text the user reads. A route that has a title in
    /// the Published catalog becomes the page name in bold; a route that cannot be named is removed with the words that only introduced it. Pure and deterministic: no state, no setting, no model call.
    /// </summary>
    public static partial class AIReplyRoutes
    {
        /// <summary>The time limit of one pattern match, in milliseconds (a hostile text cannot stall the service).</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>How many characters before a route are searched for the title of the page, so a title already written is not repeated.</summary>
        public const int TitleLookBackCharacters = 60;

        private const string Start = @"(?<![\w/:.@%\-])";
        private const string Route = @"(?<r>/[A-Za-z][A-Za-z0-9_\-]*(?:/(?::[A-Za-z0-9_]+\??|[A-Za-z0-9_\-{}]+))*)";
        private const string Wrapped = @"(?:\*\*)?`?" + Start + Route + @"`?(?:\*\*)?";
        private const string RootSlash = Start + @"/(?![\w/:@%\-]|\.\w)";
        private const string WrappedOrRoot = @"(?:\*\*)?`?(?:" + Start + Route + "|" + RootSlash + @")`?(?:\*\*)?";
        private const string Separator = @"(?:[ \t]*[,;][ \t]*|[ \t]+)";

        // The closing line may name the root route "/" (the Dashboard) beside, or instead of, the named routes: "Pages: /" and "Pages: /, /parishes".
        [GeneratedRegex(@"^[ \t]*(?:\*\*)?(?:pages?|routes?|p[áa]ginas?|rutas?)(?:\*\*)?[ \t]*:(?:\*\*)?[ \t]*" + WrappedOrRoot + "(?:" + Separator + WrappedOrRoot + @")*[ \t]*\.?[ \t]*$\r?\n?", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex PagesLineRegex { get; }

        // The root route written on its own inside backticks (`/`): it can only be the Dashboard, so it is replaced like any route that has a title. A slash in plain text ("and/or", "1/2") is never matched.
        [GeneratedRegex(@"(?<lead>[ \t]*[:–—][ \t]*|[ \t]+-[ \t]+)?`(?<r>/)`", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex RootRouteRegex { get; }

        [GeneratedRegex(@"[ \t]*\([ \t]*`/`[ \t]*\)", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ParenRootRegex { get; }

        [GeneratedRegex(@"[ \t]*\([ \t]*" + Wrapped + @"(?:[ \t]*[,;][ \t]*" + Wrapped + @")*[ \t]*\)", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ParenRoutesRegex { get; }

        [GeneratedRegex(@"\([ \t]*" + Wrapped + @"[ \t]*[,;:\u2013\u2014\-][ \t]*", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ParenLeadRegex { get; }

        [GeneratedRegex(@"(?<=\b(?:page|screen|p[áa]gina|pantalla))[ \t]+(?:at|on|via|under|en)[ \t]+(?:the[ \t]+)?(?:(?:route|path|ruta)[ \t]+)?" + Wrapped, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex AfterPageWordRegex { get; }

        [GeneratedRegex(@"(?<lead>[ \t]*[:\u2013\u2014][ \t]*|[ \t]+-[ \t]+)?(?:\b(?:the[ \t]+)?(?:route|path|url|link|ruta|enlace)[ \t]+)?" + Wrapped, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex AnyRouteRegex { get; }

        [GeneratedRegex(@"(?<=\S)[ \t]{2,}(?=\S)", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex InnerSpacesRegex { get; }

        [GeneratedRegex(@"[ \t]+(?=[,.;!?)](?:\s|$))", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex SpaceBeforePunctuationRegex { get; }

        [GeneratedRegex(@"\([ \t]+", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex SpaceAfterOpenRegex { get; }

        [GeneratedRegex(@"[ \t]*\([ \t]*\)", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex EmptyParenRegex { get; }

        [GeneratedRegex(@"^[ \t]*(?:[-*\u2022]|\d+[.)])[ \t]*$\r?\n?", RegexOptions.Multiline | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex EmptyBulletRegex { get; }

        [GeneratedRegex(@"[ \t]+$", RegexOptions.Multiline | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex TrailingSpacesRegex { get; }

        [GeneratedRegex(@"(?:\r?\n){3,}", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex BlankLinesRegex { get; }

        /// <summary>
        /// Takes the portal routes out of a reply: the closing "Pages:" line is removed (also when it names only the root route "/" of the Dashboard), a route in parentheses is removed, and any other route (the root route
        /// when written as `/`) becomes the page name in bold (or is removed when the page has no title or its title
        /// is already written just before). A reply with no route comes back unchanged. Call it AFTER the navigation card was built from the raw reply.
        /// </summary>
        /// <param name="text">The reply text.</param>
        /// <param name="titleOf">Gives the title of a page by its route (lower case), or null when the route has no title.</param>
        /// <returns>The text with no route; the original text when removing the routes would leave nothing or the text cannot be processed in time.</returns>
        public static string Humanize(string? text, Func<string, string?> titleOf)
        {
            ArgumentNullException.ThrowIfNull(titleOf);
            if (string.IsNullOrWhiteSpace(text))
            {
                return text ?? string.Empty;
            }

            try
            {
                string result = PagesLineRegex.Replace(text, string.Empty);
                if (result.Length == text.Length && AIChatRuleEngine.FindRoutes(text).Count == 0 && !RootRouteRegex.IsMatch(text))
                {
                    return text;
                }

                result = ParenRootRegex.Replace(result, string.Empty);
                string rootSource = result;
                result = RootRouteRegex.Replace(rootSource, match => Replacement(match, rootSource, titleOf));
                result = ParenRoutesRegex.Replace(result, string.Empty);
                result = ParenLeadRegex.Replace(result, "(");
                result = AfterPageWordRegex.Replace(result, string.Empty);
                string source = result;
                result = AnyRouteRegex.Replace(source, match => Replacement(match, source, titleOf));
                result = EmptyParenRegex.Replace(result, string.Empty);
                result = SpaceAfterOpenRegex.Replace(result, "(");
                result = InnerSpacesRegex.Replace(result, " ");
                result = SpaceBeforePunctuationRegex.Replace(result, string.Empty);
                result = EmptyBulletRegex.Replace(result, string.Empty);
                result = TrailingSpacesRegex.Replace(result, string.Empty);
                result = BlankLinesRegex.Replace(result, "\n\n").Trim();
                return result.Length == 0 ? text : result;
            }
            catch (RegexMatchTimeoutException)
            {
                return text;
            }
        }

        /// <summary>
        /// The text that takes the place of one route: the page title in bold (after the colon or dash that led to it), nothing when the page has no title or the title was just written before the route.
        /// </summary>
        /// <param name="match">The match of a route with its wrapping and introducing words.</param>
        /// <param name="source">The text the match was found in.</param>
        /// <param name="titleOf">Gives the title of a page by its route.</param>
        /// <returns>The replacement text.</returns>
        private static string Replacement(Match match, string source, Func<string, string?> titleOf)
        {
            string route = match.Groups["r"].Value.TrimEnd('-', '_').ToLowerInvariant();
            string? title = titleOf(route);
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }

            int from = Math.Max(0, match.Index - TitleLookBackCharacters);
            bool alreadyWritten = source.AsSpan(from, match.Index - from).Contains(title.AsSpan(), StringComparison.OrdinalIgnoreCase);
            return alreadyWritten ? string.Empty : $"{match.Groups["lead"].Value}**{title.Trim()}**";
        }
    }
}
