namespace CatholicConnect.Parish.Infrastructure.Models.Output.ConnectCard
{
    /// <summary>
    /// The columns of a connect card the grid and the form share.
    /// </summary>
    public class ConnectCardBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the card type (1 Page Card, 2 Link Card, 6 Quote Card, 8 Gallery Card).</summary>
        public byte TypeId { get; set; }

        /// <summary>Gets or sets the name of the card type.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the card name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day the card is shown.</summary>
        public DateTime DateFrom { get; set; }

        /// <summary>Gets or sets the last day the card is shown.</summary>
        public DateTime DateTo { get; set; }

        /// <summary>Gets or sets the link of a Link Card, or null.</summary>
        public string? Link { get; set; }

        /// <summary>Gets or sets a value indicating whether the card has a background image (read through GetConnectCardBackground).</summary>
        public bool HasBackground { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change or delete it (a card the caller wrote).</summary>
        public bool CanEdit { get; set; }
    }

    /// <summary>
    /// One row of the connect card grid (Parish.usp_ConnectCard_Manage ActionId 5).
    /// </summary>
    public class ConnectCardListResult: ConnectCardBaseResult
    {
        /// <summary>Gets or sets the names of the roles the card is shown to, separated by ", ", or null.</summary>
        public string? ShowTo { get; set; }
    }

    /// <summary>
    /// One connect card for the form or the view (Parish.usp_ConnectCard_Manage ActionId 4, three result sets): the shared columns, the content, the footer, the
    /// background's file name, the roles it is shown to and the gallery images; the stored file names never leave the server.
    /// </summary>
    public class ConnectCardResult: ConnectCardBaseResult
    {
        /// <summary>Gets or sets the content of a Page or Quote Card, or null.</summary>
        public string? Content { get; set; }

        /// <summary>Gets or sets the footer of a Quote Card, or null.</summary>
        public string? Footer { get; set; }

        /// <summary>Gets or sets the client's file name of the background (shown only), or null.</summary>
        public string? BackgroundOriginalName { get; set; }

        /// <summary>Gets or sets the roles the card is shown to: the identifier and the name of each.</summary>
        public List<LookupResult> Audiences { get; set; } = [];

        /// <summary>Gets or sets the images of a Gallery Card (read through GetConnectCardImage).</summary>
        public List<ConnectCardImageResult> Images { get; set; } = [];
    }

    /// <summary>
    /// One image of a Gallery Card (the third result set of Parish.usp_ConnectCard_Manage ActionId 4).
    /// </summary>
    public class ConnectCardImageResult
    {
        /// <summary>Gets or sets the identifier of the image.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the client's file name (shown only).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the size of the image in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The lists of the connect card form (Parish.usp_ConnectCard_Manage ActionId 6, two result sets).
    /// </summary>
    public class ConnectCardOptionsResult
    {
        /// <summary>Gets or sets the card types.</summary>
        public List<LookupResult> Types { get; set; } = [];

        /// <summary>Gets or sets the roles a parish card may be shown to (not the Admin and the pastors).</summary>
        public List<LookupResult> Roles { get; set; } = [];
    }

    /// <summary>
    /// The file names of one image of a card (Parish.usp_ConnectCard_Manage ActionId 9, a gallery image, and ActionId 10, the background).
    /// </summary>
    public class ConnectCardFileResult
    {
        /// <summary>Gets or sets the file name under the connect card folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the delete (ActionId 3) and add image (ActionId 7) actions of Parish.usp_ConnectCard_Manage, and the result every outcome row carries.
    /// </summary>
    public class ConnectCardOutcomeResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 when done, or a ConnectCardSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the add (ActionId 1) and update (ActionId 2) actions of Parish.usp_ConnectCard_Manage.
    /// </summary>
    public class ConnectCardSaveResult: ConnectCardOutcomeResult
    {
        /// <summary>Gets or sets the background an update replaced or removed (the service deletes it), or null when the background is kept or the action is an add.</summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// The outcome row of the remove image action (ActionId 8) of Parish.usp_ConnectCard_Manage.
    /// </summary>
    public class ConnectCardImageDeleteResult: ConnectCardOutcomeResult
    {
        /// <summary>Gets or sets the file name of the removed image (the service deletes it), or null when nothing was removed.</summary>
        public string? StoredFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_ConnectCard_Manage.
    /// </summary>
    public enum ConnectCardSaveStatus
    {
        /// <summary>The parish has a live card with the name.</summary>
        Exists = -99,

        /// <summary>The caller is neither the author of the card nor the Pastor.</summary>
        NotAuthor = -7,

        /// <summary>The link, content, footer or background do not fit the card type.</summary>
        TypeFieldsInvalid = -6,

        /// <summary>The roles are empty or hold one a parish may not address.</summary>
        RoleInvalid = -5,

        /// <summary>The Gallery Card already has the most images (ConnectCardLimits.MaxImages).</summary>
        ImagesTooMany = -3,

        /// <summary>Not found (the parish is gone, the row is not a live card of the parish, or not a live Gallery Card of the caller).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
