namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// The editable columns of a resource of the parish (staff, Prayer Content).
    /// </summary>
    public class CatholicResourceBaseDTO
    {
        /// <summary>Gets or sets the kind: 1 a link of the Catholic Resources card, 2 an item under "From the parish".</summary>
        public int Kind { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the address, empty when the item has none.</summary>
        public string? Url { get; set; }

        /// <summary>Gets or sets the order inside the list.</summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Input of a resource save: 0 adds, above 0 changes.
    /// </summary>
    public class CatholicResourceDTO: CatholicResourceBaseDTO
    {
        /// <summary>Gets or sets the resource identifier; 0 when a resource is being added.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input of a resource file upload (multipart form): the resource and one PDF, PNG or JPEG file of at most 10 MB. A previous file of the resource is replaced.
    /// </summary>
    public class CatholicResourceFileDTO
    {
        /// <summary>Gets or sets the resource the file belongs to (above 0, a resource of the caller's parish).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the file: a PDF, PNG or JPEG file of at most 10 MB (required).</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The stored file the service records on a resource: the resource, the client's file name (shown only) and the server's file name under the resource folder.
    /// </summary>
    public class CatholicResourceFileSaveDTO
    {
        /// <summary>Gets or sets the resource the file belongs to.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name the file was uploaded under (without any folder).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the server-chosen name of the file (a GUID and the extension taken from the signature).</summary>
        public string StoredFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of the resources list: paging, search on title and description, sort by sortOrder, title or kind.
    /// </summary>
    public class CatholicResourceQueryDTO: PagedQueryDTO
    {
    }
}
