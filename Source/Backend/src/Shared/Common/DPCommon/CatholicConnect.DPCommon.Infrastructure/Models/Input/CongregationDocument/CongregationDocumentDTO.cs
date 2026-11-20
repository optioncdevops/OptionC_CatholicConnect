namespace CatholicConnect.DPCommon.Infrastructure.Models.Input.CongregationDocument
{
    /// <summary>
    /// The described fields of a document of a congregation present in the diocese: the presence, the house (a bishop's consent), the type, the title and the dates.
    /// Shared by the upload DTO and the stored record.
    /// </summary>
    public class CongregationDocumentFieldsDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) of the diocese and type.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the house of the presence the document is about, or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the document type (dbo.CongregationDocumentType.Id).</summary>
        public int DocumentTypeId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the document, or null.</summary>
        public DateTime? DocumentDate { get; set; }

        /// <summary>Gets or sets the last day the document is valid, or null; not before the document date.</summary>
        public DateTime? ValidTo { get; set; }
    }

    /// <summary>
    /// Input DTO of the Upload Document dialog (multipart form): the described fields and one PDF, JPEG or PNG file of at most 5 MB. Bound from the form of
    /// {Men|Women}CongregationDocumentController.SaveDocument.
    /// </summary>
    public class CongregationDocumentDTO: CongregationDocumentFieldsDTO
    {
        /// <summary>Gets or sets the uploaded file; its client name is only shown, never used as a path.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The row the service stores after saving the file (dbo.usp_CongregationDocument_Manage ActionId 1): the described fields and the server-chosen file name, the client's
    /// file name, the checked content type and the size. Never bound from a request.
    /// </summary>
    public class CongregationDocumentRecordDTO: CongregationDocumentFieldsDTO
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name (without folder).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type found from the extension and the signature.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// Query of the Documents tab: the presence, the shared paging, search (prefix of the title) and sort (title, type, documentDate, validTo), and the optional type
    /// filter. Bound from the query string of {Men|Women}CongregationDocumentController.GetDocuments.
    /// </summary>
    public class CongregationDocumentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose documents are listed.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the document type filter, or null for every type.</summary>
        public int? DocumentTypeId { get; set; }
    }
}
