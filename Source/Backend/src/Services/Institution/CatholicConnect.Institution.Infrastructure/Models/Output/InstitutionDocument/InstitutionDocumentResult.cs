namespace CatholicConnect.Institution.Infrastructure.Models.Output.InstitutionDocument
{
    /// <summary>
    /// A document of the Documents list (Institution.usp_InstitutionDocument_Manage ActionId 5). The stored file name is never returned: the file is served by GetDocumentFile.
    /// </summary>
    public class InstitutionDocumentResult
    {
        /// <summary>Gets or sets the document identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the document type.</summary>
        public int DocumentTypeId { get; set; }

        /// <summary>Gets or sets the name of the document type.</summary>
        public string DocumentTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the issue date, or null.</summary>
        public DateTime? DocumentDate { get; set; }

        /// <summary>Gets or sets the expiry date, or null.</summary>
        public DateTime? ValidTo { get; set; }

        /// <summary>Gets or sets the client's file name (shown and offered as the download name).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type the server found.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Gets or sets the name of the account that uploaded the document.</summary>
        public string? UploadedByName { get; set; }

        /// <summary>Gets or sets the upload time (UTC).</summary>
        public DateTime UploadedAt { get; set; }
    }

    /// <summary>
    /// One document with its notes, for the Edit Document page (Institution.usp_InstitutionDocument_Manage ActionId 4).
    /// </summary>
    public class InstitutionDocumentDetailResult: InstitutionDocumentResult
    {
        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The stored file of one document (Institution.usp_InstitutionDocument_Manage ActionId 6). Used by the service only; never answered as JSON.
    /// </summary>
    public class InstitutionDocumentFileResult
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name (the download name).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type the server found at upload.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of Institution.usp_InstitutionDocument_Manage ActionId 3 (delete): the outcome and the stored file name, which the service removes.
    /// </summary>
    public class InstitutionDocumentDeleteResult
    {
        /// <summary>Gets or sets the outcome (InstitutionDocumentOutcome).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name of the deleted document, or null.</summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// An active document type of the Type select and filter (Institution.usp_InstitutionDocument_Manage ActionId 7).
    /// </summary>
    public class InstitutionDocumentTypeResult
    {
        /// <summary>Gets or sets the type identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
