namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CongregationDocument
{
    /// <summary>
    /// The columns every document output shows: the document, its presence, the title and the client's file name and content type.
    /// </summary>
    public class CongregationDocumentBaseResult
    {
        /// <summary>Gets or sets the document identifier (dbo.CongregationDocument.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the presence of the document.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name, used as the download name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type set by the server.</summary>
        public string ContentType { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the Documents tab (result 1 of dbo.usp_CongregationDocument_Manage ActionId 4); the stored file name never leaves the server.
    /// </summary>
    public class CongregationDocumentListResult: CongregationDocumentBaseResult
    {
        /// <summary>Gets or sets the house of the document, or null.</summary>
        public int? HouseId { get; set; }

        /// <summary>Gets or sets the house name, or null.</summary>
        public string? HouseName { get; set; }

        /// <summary>Gets or sets the document type.</summary>
        public int DocumentTypeId { get; set; }

        /// <summary>Gets or sets the name of the document type.</summary>
        public string DocumentTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the document, or null.</summary>
        public DateTime? DocumentDate { get; set; }

        /// <summary>Gets or sets the last valid day, or null.</summary>
        public DateTime? ValidTo { get; set; }

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }

    /// <summary>
    /// The stored file of one document for the download (dbo.usp_CongregationDocument_Manage ActionId 3); used only inside the server.
    /// </summary>
    public class CongregationDocumentFileResult: CongregationDocumentBaseResult
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of a document delete (dbo.usp_CongregationDocument_Manage ActionId 2): the outcome and the stored file the service removes.
    /// </summary>
    public class CongregationDocumentDeleteResult
    {
        /// <summary>Gets or sets the outcome: 1 deleted, 0 not found.</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored file name of the deleted row, or null.</summary>
        public string? FileName { get; set; }
    }
}
