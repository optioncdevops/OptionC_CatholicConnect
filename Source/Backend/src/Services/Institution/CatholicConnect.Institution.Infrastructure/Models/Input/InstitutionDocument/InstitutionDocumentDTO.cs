namespace CatholicConnect.Institution.Infrastructure.Models.Input.InstitutionDocument
{
    /// <summary>
    /// The described fields of a document of the institution: the type, the title, the issue and expiry dates and the notes. Shared by the upload, the edit and the stored record.
    /// </summary>
    public class InstitutionDocumentFieldsDTO
    {
        /// <summary>Gets or sets the document type (dbo.InstitutionDocumentType.Id).</summary>
        public int DocumentTypeId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date the document was issued, or null.</summary>
        public DateTime? DocumentDate { get; set; }

        /// <summary>Gets or sets the last day the document is valid (expires on), or null; not before the issue date.</summary>
        public DateTime? ValidTo { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The multipart body of InstitutionDocumentController.SaveDocument: the described fields and one PDF, JPEG or PNG file of at most 5 MB. Checked by InstitutionDocumentDTOValidator.
    /// </summary>
    public class InstitutionDocumentDTO: InstitutionDocumentFieldsDTO
    {
        /// <summary>Gets or sets the uploaded file; its client name is only shown, never used as a path.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The body of InstitutionDocumentController.UpdateDocument: the document and its described fields (the file is not replaced). Checked by InstitutionDocumentUpdateDTOValidator.
    /// </summary>
    public class InstitutionDocumentUpdateDTO: InstitutionDocumentFieldsDTO
    {
        /// <summary>Gets or sets the document (dbo.InstitutionDocument.Id) of the token's institution.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The row the service stores after saving the file (Institution.usp_InstitutionDocument_Manage ActionId 1): the described fields, the server-chosen file name, the client's
    /// file name, the checked content type and the size. Never bound from a request.
    /// </summary>
    public class InstitutionDocumentRecordDTO: InstitutionDocumentFieldsDTO
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name (without folder).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type found from the extension and the first bytes.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The query of the Documents list: the shared paging, search (prefix of the title) and sort (type, title, documentDate, validTo, uploadedAt), and the optional type filter.
    /// Bound from the query string of InstitutionDocumentController.GetDocuments.
    /// </summary>
    public class InstitutionDocumentQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the document type filter, or null for every type.</summary>
        public int? DocumentTypeId { get; set; }
    }
}
