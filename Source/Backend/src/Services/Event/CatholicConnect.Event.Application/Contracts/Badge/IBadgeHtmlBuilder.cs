namespace CatholicConnect.Event.Application.Contracts.Badge
{
    /// <summary>
    /// Builds the printable badge document (decision P6-9): one complete HTML page set with an A6 page per person. Pure: no database, no file, no clock.
    /// Service Responsibility:
    /// - HTML-encodes every value, replaces the placeholders [NAME], [EVENTNAME], [LOCATION] and [USERROLE] everywhere they occur, embeds the background as a data URI and
    ///   writes a print stylesheet and no script.
    /// </summary>
    public interface IBadgeHtmlBuilder
    {
        /// <summary>
        /// Builds the HTML document of the badges of the people in the print data.
        /// </summary>
        /// <remarks>
        /// Purpose: The document the Print Badges and Preview actions answer.
        /// Request Flow: IBadgeService.PrintBadgesAsync() and PreviewBadgeAsync() -> IBadgeHtmlBuilder.BuildDocument().
        /// Validation Details: A text colour that is not #rrggbb falls back to black; an alignment outside 1 to 3 to centre.
        /// Business Logic: One badge div per person with page-break-after; the template text is encoded first and the placeholders are replaced in one pass with encoded values, so a value never injects markup or another placeholder; line breaks become br elements.
        /// Response Details: The complete HTML text (UTF-8, text/html).
        /// </remarks>
        /// <param name="data">The event, the template and the people.</param>
        /// <param name="background">The background image bytes and media type, or null for none.</param>
        /// <returns>The HTML document.</returns>
        string BuildDocument(BadgePrintData data, FileDownloadResult? background);
    }
}
