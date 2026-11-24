namespace CatholicConnect.Event.Application.Services.Badge
{
    /// <summary>
    /// Implementation of IBadgeHtmlBuilder (decision P6-9): builds the printable badge document, one A6 page per person. Pure: no database, no file, no clock, no script in the
    /// result. Every value (event name, location, person name, role, title) is HTML-encoded; the template text is encoded and only then are its placeholders replaced, in one
    /// pass, so a value can neither inject markup nor be scanned for another placeholder. The only text that is not encoded is built here from validated values: a #rrggbb colour
    /// (anything else becomes black), a font size and an alignment from fixed lists, and the background image as a data URI of a PNG or JPEG.
    /// </summary>
    public partial class BadgeHtmlBuilder: IBadgeHtmlBuilder
    {
        /// <summary>
        /// Gets the compiled pattern of the four placeholders of a badge text (the template page shows them in capitals; [Name] and [name] are replaced too, so a badge never prints a placeholder as text because of its case).
        /// </summary>
        [System.Text.RegularExpressions.GeneratedRegex(@"\[(NAME|EVENTNAME|LOCATION|USERROLE)\]", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
        private static partial System.Text.RegularExpressions.Regex Placeholder { get; }

        /// <summary>
        /// Gets the compiled pattern of a #rrggbb text colour.
        /// </summary>
        [System.Text.RegularExpressions.GeneratedRegex(BadgeLimits.ColorPattern)]
        private static partial System.Text.RegularExpressions.Regex ColorFormat { get; }

        /// <summary>
        /// Builds the HTML document of the badges of the people in the print data.
        /// </summary>
        /// <remarks>
        /// Purpose: The document the Print Badges and Preview actions answer.
        /// Request Flow: BadgeService.PrintBadgesAsync() and PreviewBadgeAsync() -> BadgeHtmlBuilder.BuildDocument().
        /// Validation Details: A text colour that is not #rrggbb falls back to black; an alignment outside 1 to 3 to centre; a background that is not a PNG or JPEG is left out.
        /// Business Logic: One badge div per person with a page break after it; the template text is encoded, line breaks become br elements, then every placeholder occurrence is replaced by the encoded value of the person or the event.
        /// Response Details: The complete HTML text (UTF-8, text/html), with a content security policy that allows no script and only data images.
        /// </remarks>
        /// <param name="data">The event, the template and the people.</param>
        /// <param name="background">The background image bytes and media type, or null for none.</param>
        /// <returns>The HTML document.</returns>
        public string BuildDocument(BadgePrintData data, FileDownloadResult? background)
        {
            ArgumentNullException.ThrowIfNull(data);
            var header = data.Header;
            string color = ColorFormat.IsMatch(header.TextColor) ? header.TextColor : BadgeLimits.DefaultColor;
            int fontSize = Math.Clamp(header.FontSize, BadgeLimits.FontSizeMin, BadgeLimits.FontSizeMax);
            (string textAlign, string flexAlign) = header.Alignment switch
            {
                BadgeLimits.AlignmentLeft => ("left", "flex-start"),
                BadgeLimits.AlignmentRight => ("right", "flex-end"),
                _ => ("center", "center")
            };
            string backgroundRule = background is not null && (background.ContentType == EventFilePaths.PngContentType || background.ContentType == EventFilePaths.JpegContentType)
                ? $"background-image:url(data:{background.ContentType};base64,{Convert.ToBase64String(background.Content)});background-size:cover;background-position:center;"
                : string.Empty;
            string body = WebUtility.HtmlEncode(header.BodyText).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "<br />", StringComparison.Ordinal);
            string eventName = WebUtility.HtmlEncode(header.EventName);
            string location = WebUtility.HtmlEncode(header.Location);

            var html = new System.Text.StringBuilder();
            html.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\" />");
            html.Append("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; img-src data:; style-src 'unsafe-inline'\" />");
            html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
            html.Append("<title>").Append(eventName).Append(" - Badges</title>");
            html.Append("<style>@page{size:A6;margin:0}html,body{margin:0;padding:0}");
            html.Append(".badge{box-sizing:border-box;width:105mm;height:148mm;padding:8mm;display:flex;flex-direction:column;justify-content:center;overflow:hidden;");
            html.Append("page-break-after:always;break-after:page;font-family:Arial,Helvetica,sans-serif;overflow-wrap:anywhere;");
            html.Append("color:").Append(color).Append(";font-size:").Append(fontSize).Append("pt;text-align:").Append(textAlign).Append(";align-items:").Append(flexAlign).Append(';').Append(backgroundRule).Append('}');
            html.Append(".badge:last-child{page-break-after:auto;break-after:auto}");
            html.Append("@media screen{body{background:#e5e7eb}.badge{margin:8mm auto;background-color:#fff;box-shadow:0 1px 6px rgba(0,0,0,.3)}}");
            html.Append("@media print{.badge{margin:0;box-shadow:none}}</style></head><body>");
            foreach (var person in data.People)
            {
                string name = WebUtility.HtmlEncode(person.Name);
                string role = WebUtility.HtmlEncode(person.Role);
                string text = Placeholder.Replace(body, match => match.Groups[1].Value.ToUpperInvariant() switch
                {
                    "NAME" => name,
                    "EVENTNAME" => eventName,
                    "LOCATION" => location,
                    _ => role
                });
                html.Append("<div class=\"badge\"><div>").Append(text).Append("</div></div>");
            }

            html.Append("</body></html>");
            return html.ToString();
        }
    }
}
