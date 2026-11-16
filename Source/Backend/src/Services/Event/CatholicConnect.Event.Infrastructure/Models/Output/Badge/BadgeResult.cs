namespace CatholicConnect.Event.Infrastructure.Models.Output.Badge
{
    /// <summary>
    /// One badge template as the picker, the template page and the preview show it (the background image is read through its own action).
    /// </summary>
    public class BadgeTemplateResult
    {
        /// <summary>
        /// Gets or sets the template identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the template is a system template (it cannot be deleted).
        /// </summary>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets the badge text with its placeholders.
        /// </summary>
        public string BodyText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the text colour (#rrggbb).
        /// </summary>
        public string TextColor { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the font size in points.
        /// </summary>
        public int FontSize { get; set; }

        /// <summary>
        /// Gets or sets the alignment (1 left, 2 centre, 3 right).
        /// </summary>
        public int Alignment { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the template has a background image.
        /// </summary>
        public bool HasBackground { get; set; }
    }

    /// <summary>
    /// The templates of an event (the system ones first) with the event header.
    /// </summary>
    public class BadgeTemplatePage: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets the templates.
        /// </summary>
        public List<BadgeTemplateResult> Items { get; set; } = [];
    }

    /// <summary>
    /// One person a badge can be printed for: an attendee or a speaker of the event.
    /// </summary>
    public class BadgePersonResult
    {
        /// <summary>
        /// Gets or sets the key of the person: A and the attendee identifier, or S and the speaker identifier.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the e-mail address (a speaker has none), or null.
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the role: Participant or Speaker.
        /// </summary>
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>
    /// One page of the people of an event with the event header.
    /// </summary>
    public class BadgePeoplePage: PagedResult<BadgePersonResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed.
        /// </summary>
        public bool IsCompleted { get; set; }
    }

    /// <summary>
    /// The header of the print data: the event and the template to print with (Event.usp_Badge_Manage ActionId 6).
    /// </summary>
    public class BadgePrintHeaderResult
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the location of the event (empty when it has none).
        /// </summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the badge text with its placeholders.
        /// </summary>
        public string BodyText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the text colour (#rrggbb).
        /// </summary>
        public string TextColor { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the font size in points.
        /// </summary>
        public int FontSize { get; set; }

        /// <summary>
        /// Gets or sets the alignment (1 left, 2 centre, 3 right).
        /// </summary>
        public int Alignment { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the template has a background image.
        /// </summary>
        public bool HasBackground { get; set; }
    }

    /// <summary>
    /// One person of a print: the name and the role text.
    /// </summary>
    public class BadgePrintPersonResult
    {
        /// <summary>
        /// Gets or sets the key of the person.
        /// </summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the full name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the role: Participant or Speaker.
        /// </summary>
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>
    /// The data of a print: the header with the template and the people of the keys, in the order of the keys.
    /// </summary>
    public class BadgePrintData
    {
        /// <summary>
        /// Gets or sets the header with the template.
        /// </summary>
        public BadgePrintHeaderResult Header { get; set; } = new();

        /// <summary>
        /// Gets or sets the people to print.
        /// </summary>
        public List<BadgePrintPersonResult> People { get; set; } = [];
    }

    /// <summary>
    /// The result codes of Event.usp_Badge_Manage (script 097). Badges are never locked by a Completed event, so there is no -6.
    /// </summary>
    public enum BadgeSaveStatus
    {
        /// <summary>A template of the event or a system template already has this title.</summary>
        TitleExists = -23,

        /// <summary>A system template cannot be deleted.</summary>
        SystemTemplate = -24,

        /// <summary>The event, or the template, is not found in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
