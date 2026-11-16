namespace CatholicConnect.Event.Infrastructure.Models.Input.Badge
{
    /// <summary>
    /// Query of the people a badge can be printed for (BadgeController.GetBadgePeople): the shared paging, search and sort values with the event, plus the role filter.
    /// The sort names (name, role) are those of Event.usp_Badge_Manage ActionId 1.
    /// </summary>
    public class BadgePeopleQueryDTO: EventContentQueryDTO
    {
        /// <summary>
        /// Gets or sets the role filter: 0 or null everybody, 1 the participants (attendees), 2 the speakers.
        /// </summary>
        public int? Role { get; set; }
    }

    /// <summary>
    /// Input DTO of a new badge template (BadgeController.SaveBadgeTemplate, multipart): the text parts and the optional background image. The event travels in the query
    /// string; the owner and the file name are the server's.
    /// </summary>
    public class BadgeTemplateDTO
    {
        /// <summary>
        /// Gets or sets the template title (1 to 100 characters, unique in the event).
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the badge text (1 to 500 characters of plain text) with the placeholders [NAME], [EVENTNAME], [LOCATION] and [USERROLE].
        /// </summary>
        public string BodyText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the text colour (#rrggbb).
        /// </summary>
        public string TextColor { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the font size in points (12 to 48).
        /// </summary>
        public int FontSize { get; set; }

        /// <summary>
        /// Gets or sets the alignment (1 left, 2 centre, 3 right).
        /// </summary>
        public int Alignment { get; set; }

        /// <summary>
        /// Gets or sets the background image (PNG or JPEG, at most 1 MB), or null for none.
        /// </summary>
        public IFormFile? Image { get; set; }
    }

    /// <summary>
    /// Input DTO of the badge print (BadgeController.PrintBadges): the event, the template and the keys of the people. The only action whose event id is in the body (the
    /// event is still checked against the signed-in user's parish).
    /// </summary>
    public class BadgePrintDTO
    {
        /// <summary>
        /// Gets or sets the event.
        /// </summary>
        public int EventId { get; set; }

        /// <summary>
        /// Gets or sets the template (a system template or one of the event).
        /// </summary>
        public int TemplateId { get; set; }

        /// <summary>
        /// Gets or sets the people to print, each A{attendee id} or S{speaker id} (1 to 200, none twice).
        /// </summary>
        public List<string> Keys { get; set; } = [];
    }
}
