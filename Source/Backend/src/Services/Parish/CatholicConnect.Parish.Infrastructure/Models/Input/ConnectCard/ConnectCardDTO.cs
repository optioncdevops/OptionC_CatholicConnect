namespace CatholicConnect.Parish.Infrastructure.Models.Input.ConnectCard
{
    /// <summary>
    /// The fields every connect card save sends (add and update): the name (unique in the parish), the days it is shown, the link, content and footer the type
    /// uses, the roles it is shown to ("Show To") and the background image. The parish, the author and the role are the token's. Bound from a multipart form.
    /// </summary>
    public class ConnectCardBaseDTO
    {
        /// <summary>Gets or sets the card name (required, at most 150 characters).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day the card is shown (required).</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day the card is shown (required, not before DateFrom).</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the link, an absolute http or https address of at most 250 characters (a Link Card only, required there), or null.</summary>
        public string? Link { get; set; }

        /// <summary>Gets or sets the content, at most 20,000 characters (a Page or Quote Card only, required there), or null.</summary>
        public string? Content { get; set; }

        /// <summary>Gets or sets the footer, at most 50 characters (a Quote Card only), or null.</summary>
        public string? Footer { get; set; }

        /// <summary>Gets or sets the roles the card is shown to: the roles of GetConnectCardOptions (one to twenty, each once).</summary>
        public List<int> RoleIds { get; set; } = [];

        /// <summary>Gets or sets the background image: a JPEG or PNG image of at most 2 MB (required on an add for every type but the Quote Card; on an update none keeps the current one).</summary>
        public IFormFile? Background { get; set; }
    }

    /// <summary>
    /// Input DTO to add a connect card of the parish: the shared fields and the card type. Bound from the multipart form of ConnectCardController.SaveConnectCard.
    /// </summary>
    public class ConnectCardDTO: ConnectCardBaseDTO
    {
        /// <summary>Gets or sets the card type: 1 Page Card, 2 Link Card, 6 Quote Card, 8 Gallery Card (ConnectCardLimits).</summary>
        public byte TypeId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a connect card of the parish: the shared fields, the identifier and the background removal; the type is the row's and only the author
    /// may update. Bound from the multipart form of ConnectCardController.UpdateConnectCard.
    /// </summary>
    public class ConnectCardUpdateDTO: ConnectCardBaseDTO
    {
        /// <summary>Gets or sets the identifier of the card to update.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the current background is removed (a Quote Card; a new background wins over the removal).</summary>
        public bool RemoveBackground { get; set; }
    }

    /// <summary>
    /// Query of the connect cards: the shared paging, search (the name contains the text) and sort (name, the default, dateFrom or type), and an optional card
    /// type. Bound from the query string of ConnectCardController.GetConnectCards.
    /// </summary>
    public class ConnectCardQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the card type the list is filtered by, or null for every type.</summary>
        public byte? TypeId { get; set; }
    }

    /// <summary>
    /// Input DTO to add an image to a Gallery Card. Bound from the multipart form of ConnectCardController.SaveConnectCardImage.
    /// </summary>
    public class ConnectCardImageDTO
    {
        /// <summary>Gets or sets the Gallery Card the image is added to.</summary>
        public int CardId { get; set; }

        /// <summary>Gets or sets the image: a JPEG or PNG image of at most 2 MB (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The file names the service sends after it stored an image: the client's file name (shown only) and the server's file name under the connect card folder.
    /// </summary>
    public class ConnectCardFileDTO
    {
        /// <summary>Gets or sets the client's file name (without a path, at most 255 characters).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the file name the server chose under the connect card folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The stored gallery image the service records: the card, the file names and the size.
    /// </summary>
    public class ConnectCardImageSaveDTO: ConnectCardFileDTO
    {
        /// <summary>Gets or sets the Gallery Card the image belongs to.</summary>
        public int CardId { get; set; }

        /// <summary>Gets or sets the size in bytes (at most ConnectCardLimits.MaxImageBytes).</summary>
        public int SizeBytes { get; set; }
    }
}
