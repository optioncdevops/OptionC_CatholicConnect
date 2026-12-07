namespace CatholicConnect.Institution.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, the file rule and the sort columns of the Documents page (README section 5.2, Institutions phase IN3). The lengths equal dbo.InstitutionDocument (script 622)
    /// and the parameters of Institution.usp_InstitutionDocument_Manage (script 728); the validators and the repository read them and the frontend validator mirrors them.
    /// </summary>
    public static class InstitutionDocumentLimits
    {
        /// <summary>dbo.InstitutionDocument.Title.</summary>
        public const int TitleMaxLength = 200;

        /// <summary>dbo.InstitutionDocument.Notes.</summary>
        public const int NotesMaxLength = 500;

        /// <summary>dbo.InstitutionDocument.FileName and OriginalFileName.</summary>
        public const int FileNameMaxLength = 255;

        /// <summary>dbo.InstitutionDocument.ContentType.</summary>
        public const int ContentTypeMaxLength = 100;

        /// <summary>The largest document file in bytes: 5 MB (README 5.2, CK_InstitutionDocument_SizeBytes).</summary>
        public const int MaxBytes = 5 * 1024 * 1024;

        /// <summary>The list sort column of the type.</summary>
        public const string SortByType = "type";

        /// <summary>The list sort column of the title.</summary>
        public const string SortByTitle = "title";

        /// <summary>The list sort column of the issue date.</summary>
        public const string SortByDocumentDate = "documentDate";

        /// <summary>The list sort column of the expiry date.</summary>
        public const string SortByValidTo = "validTo";

        /// <summary>The list sort column of the upload time (the default, newest first).</summary>
        public const string SortByUploadedAt = "uploadedAt";
    }

    /// <summary>
    /// The Result of the writes of Institution.usp_InstitutionDocument_Manage (ActionIds 1 to 3; a positive insert result is the new identifier). Fixed by the procedure
    /// (script 728).
    /// </summary>
    public enum InstitutionDocumentOutcome
    {
        /// <summary>The expiry date is before the issue date (-7).</summary>
        DatesInvalid = -7,

        /// <summary>The document type is unknown or inactive (-6).</summary>
        DocumentTypeInvalid = -6,

        /// <summary>The document (or the institution) was not found (0).</summary>
        NotFound = 0,

        /// <summary>Done (1, for an update or a delete).</summary>
        Done = 1
    }
}
