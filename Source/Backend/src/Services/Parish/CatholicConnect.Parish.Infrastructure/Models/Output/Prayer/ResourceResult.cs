namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One Catholic resource: a link or an item of the parish.
    /// </summary>
    public class ResourceItemResult
    {
        /// <summary>Gets or sets the resource identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the address to open (empty when the item has none).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the resource has an uploaded file (read with GetResourceFile and shown in a modal).</summary>
        public bool HasFile { get; set; }

        /// <summary>Gets or sets the name the file was uploaded under (shown only), empty when the resource has no file.</summary>
        public string FileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The stored file of one resource of the parish (Parish.usp_Resource_GetFile); the stored name never leaves the service.
    /// </summary>
    public class ResourceFileResult
    {
        /// <summary>Gets or sets the name the file was uploaded under.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-chosen name of the file under ParishFilePaths.ResourceFolder.</summary>
        public string StoredFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The Catholic resources of the Prayer page.
    /// </summary>
    public class ResourcesResult
    {
        /// <summary>Gets or sets the links of the Catholic resources card (the Church's and the parish's).</summary>
        public List<ResourceItemResult> Links { get; set; } = [];

        /// <summary>Gets or sets the items under From the Parish.</summary>
        public List<ResourceItemResult> ParishResources { get; set; } = [];
    }
}
