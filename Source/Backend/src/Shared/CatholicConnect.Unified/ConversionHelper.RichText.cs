namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions of the rich text written with the shared editor of the apps (owner decision P67: announcements, the pastor message, blog and forum posts,
    /// connect cards): the HTML is reduced to an allow-list before it is stored, and its text is read for the required rules.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// The tags the stored rich text may keep: the formatting of the editor's tools (paragraphs, headings, bold, italic, underline, lists, quotes, links,
        /// line breaks). Every other tag is removed with its attributes; script, style and their content go entirely.
        /// </summary>
        public static readonly IReadOnlyCollection<string> RichTextTags = ["p", "br", "h1", "h2", "h3", "strong", "b", "em", "i", "u", "ul", "ol", "li", "blockquote", "a"];

        /// <summary>
        /// The attributes the stored rich text may keep: the address of a link only (no style, class or event attribute).
        /// </summary>
        public static readonly IReadOnlyCollection<string> RichTextAttributes = ["href"];

        /// <summary>
        /// The address schemes a link may use (no javascript: or data:).
        /// </summary>
        public static readonly IReadOnlyCollection<string> RichTextSchemes = ["http", "https", "mailto"];

        /// <summary>
        /// The tags removed together with their content (their text is code, a style sheet or a form control, never text of the page).
        /// </summary>
        public static readonly IReadOnlyCollection<string> RichTextDroppedWithContent = new HashSet<string>(["script", "style", "noscript", "template", "iframe", "object", "embed", "svg", "math", "textarea", "select", "button"], StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The sanitizer of the rich text, built once with the allow-lists above (a configured HtmlSanitizer is safe to share between threads).
        /// </summary>
        public static readonly HtmlSanitizer RichTextSanitizer = CreateRichTextSanitizer();

        /// <summary>
        /// Builds the sanitizer of the rich text: only the tags, attributes and schemes of the allow-lists; the CSS properties, at-rules and classes stay empty (none is kept).
        /// </summary>
        /// <returns>The configured sanitizer.</returns>
        public static HtmlSanitizer CreateRichTextSanitizer()
        {
            var options = new HtmlSanitizerOptions
            {
                AllowedTags = new HashSet<string>(RichTextTags, StringComparer.OrdinalIgnoreCase),
                AllowedAttributes = new HashSet<string>(RichTextAttributes, StringComparer.OrdinalIgnoreCase),
                AllowedSchemes = new HashSet<string>(RichTextSchemes, StringComparer.OrdinalIgnoreCase),
                UriAttributes = new HashSet<string>(RichTextAttributes, StringComparer.OrdinalIgnoreCase),
            };

            // A tag outside the allow-list (a pasted div or span) keeps its text; a tag whose content is code or a control (script, style, ...) goes with it.
            var sanitizer = new HtmlSanitizer(options) { KeepChildNodes = true };
            sanitizer.RemovingTag += (sender, e) =>
            {
                if (RichTextDroppedWithContent.Contains(e.Tag.LocalName))
                {
                    e.Tag.InnerHtml = string.Empty;
                }
            };
            return sanitizer;
        }

        /// <summary>
        /// Converts rich text from the browser to the HTML that may be stored: everything outside the allow-lists is removed (a script, an event attribute, a
        /// javascript: link, a style), and text without any tag is kept as text with its characters encoded.
        /// </summary>
        /// <param name="html">The HTML of the editor, or null.</param>
        /// <returns>The safe HTML; null when the input is null or holds no text after sanitising.</returns>
        public static string? ToSafeRichText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return null;
            }

            string safe = RichTextSanitizer.Sanitize(html).Trim();
            return RichTextHasText(safe) ? safe : null;
        }

        /// <summary>
        /// Tells whether a plain-text value (a title, a name) carries HTML markup: an opening, closing or self-closing tag such as &lt;b&gt;, &lt;/p&gt; or
        /// &lt;img src=x&gt;, or an HTML comment. A lone "&lt;" or "&gt;" as in "a &lt; b" is not markup. Used by the rule that refuses markup in a plain-text field.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>True when the text holds a tag or a comment; false for null, empty or plain text.</returns>
        public static bool HasMarkup(string? text)
        {
            return !string.IsNullOrEmpty(text) && Regex.IsMatch(text, @"<\s*/?\s*[a-zA-Z][^<>]*>|<!--", RegexOptions.None, TimeSpan.FromSeconds(1));
        }

        /// <summary>
        /// Tells whether rich text holds any text once its tags are removed (an emptied editor leaves "&lt;p&gt;&lt;br&gt;&lt;/p&gt;"): the required rule of a
        /// rich-text field.
        /// </summary>
        /// <param name="html">The HTML, or null.</param>
        /// <returns>True when some visible text is left.</returns>
        public static bool RichTextHasText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return false;
            }

            string text = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", " ", RegexOptions.None, TimeSpan.FromSeconds(1)));
            return !string.IsNullOrWhiteSpace(text);
        }

        /// <summary>
        /// Counts the characters of text in rich text, the way the editor's counter in the browser counts them: the tags are not counted and a character
        /// reference (&amp;lt;, &amp;nbsp;) counts as the one character it stands for. Used by the length rule of a rich-text field (1,000 characters).
        /// </summary>
        /// <param name="html">The HTML, or null.</param>
        /// <returns>The number of characters of text; 0 when the input is null or empty.</returns>
        public static int RichTextLength(string? html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return 0;
            }

            return WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", string.Empty, RegexOptions.None, TimeSpan.FromSeconds(1))).Length;
        }

        /// <summary>
        /// Turns plain text into rich text for a rich-text field: every non-blank line becomes one paragraph (&lt;p&gt;) with its characters HTML-encoded, so text typed or proposed as plain text can never carry markup.
        /// </summary>
        /// <param name="text">The plain text, with line breaks between paragraphs, or null.</param>
        /// <returns>The HTML; an empty string when the text is null or blank.</returns>
        public static string PlainTextToRichText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            return string.Concat(text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).Select(line => $"<p>{WebUtility.HtmlEncode(line)}</p>"));
        }

        /// <summary>
        /// Returns the visible text of rich text: the tags are replaced by a space, entities are decoded and runs of white space become one space. Used to compare two
        /// versions of a message by words.
        /// </summary>
        /// <param name="html">The HTML or plain text, or null.</param>
        /// <returns>The text, or an empty string when there is none.</returns>
        public static string RichTextToText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            string text = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", " ", RegexOptions.None, TimeSpan.FromSeconds(1)));
            return Regex.Replace(text, @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();
        }
    }
}
