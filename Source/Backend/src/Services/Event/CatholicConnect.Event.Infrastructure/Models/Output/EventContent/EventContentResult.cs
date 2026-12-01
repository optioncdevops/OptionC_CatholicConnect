namespace CatholicConnect.Event.Infrastructure.Models.Output.EventContent
{
    /// <summary>
    /// One page of a list of the content of an event (speakers, sponsors, photos) with the event header the page needs: the event name for the title, whether the
    /// event is Completed and whether its module is switched on (the page hides its write controls when either forbids a change; the server refuses the change anyway).
    /// The repository maps the first result set of the list action (the event header row; none when the event is not of the parish) onto these three properties.
    /// </summary>
    /// <typeparam name="T">The row type of the list.</typeparam>
    public class EventContentPage<T>: PagedResult<T>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (every write of its content is refused).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the module of the list (Speakers, Sponsors or Photo Gallery) is switched on in the event settings.
        /// </summary>
        public bool IsModuleEnabled { get; set; }
    }

    /// <summary>
    /// The columns every content row with a logo shows (a speaker, a sponsor): the narrowest base of SpeakerResult and SponsorResult.
    /// </summary>
    public class ContentLogoResult
    {
        /// <summary>
        /// Gets or sets the identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen file name of the logo, or null when there is none (the bytes come from the Get...Logo action).
        /// </summary>
        public string? LogoFileName { get; set; }
    }

    /// <summary>
    /// The outcome row of a write of Event.usp_Speaker_Manage, Event.usp_Sponsor_Manage and Event.usp_EventPhoto_Manage: the result (a new id, 1, or a
    /// ContentSaveStatus) and a file name when the action returns one (the logo or photo to serve, the file to remove, or the previous logo).
    /// </summary>
    public class ContentSaveResult
    {
        /// <summary>
        /// Gets or sets the result: a new identifier after an add (positive), 1 after another success, or a ContentSaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen file name the action returns, or null.
        /// </summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// The result codes of the content procedures (scripts 085 to 087); the numbers are those of EventSaveStatus where the meaning is the same.
    /// </summary>
    public enum ContentSaveStatus
    {
        /// <summary>A live speaker of the event already has this e-mail or this user.</summary>
        Exists = -1,

        /// <summary>A lookup row (the type of sponsorship) is not one of the organisation's list.</summary>
        LookupInvalid = -2,

        /// <summary>The user chosen as speaker is not an active user of the parish.</summary>
        UserInvalid = -3,

        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The event already has the most photos.</summary>
        PhotoLimit = -8,

        /// <summary>The module of the feature is switched off in the event settings.</summary>
        ModuleDisabled = -9,

        /// <summary>The event, or the row, does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
