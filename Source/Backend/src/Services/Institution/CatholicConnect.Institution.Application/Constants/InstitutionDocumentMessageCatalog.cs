namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// The user-facing messages of the Documents page (Institutions phase IN3): the service answers and the validator messages. Title Case, ending with a period.
    /// </summary>
    public static class InstitutionDocumentMessages
    {
        /// <summary>The type is unknown or inactive.</summary>
        public const string DocumentTypeInvalid = "Select A Valid Document Type.";

        /// <summary>The expiry date is before the issue date.</summary>
        public const string ValidToBeforeDate = "Expires On Must Not Be Before Issued On.";

        /// <summary>Validation: the document identifier is not positive.</summary>
        public const string DocumentRequired = "Document Is Required.";

        /// <summary>Validation: the type is missing.</summary>
        public const string DocumentTypeRequired = "Document Type Is Required.";

        /// <summary>Validation: the title is missing.</summary>
        public const string TitleRequired = "Title Is Required.";

        /// <summary>Validation: the title is too long.</summary>
        public const string TitleTooLong = "Title Must Be At Most 200 Characters.";

        /// <summary>Validation: the notes are too long.</summary>
        public const string NotesTooLong = "Notes Must Be At Most 500 Characters.";

        /// <summary>Validation and service check: no file.</summary>
        public const string FileRequired = "File Is Required.";

        /// <summary>Validation: the file is larger than 5 MB.</summary>
        public const string FileTooLarge = "File Must Be At Most 5 MB.";

        /// <summary>Validation: the client file name is too long.</summary>
        public const string FileNameTooLong = "File Name Must Be At Most 255 Characters.";

        /// <summary>Validation and service check: the file is not a PDF, JPEG or PNG.</summary>
        public const string FileInvalidType = "File Must Be A PDF, JPEG Or PNG.";
    }

    /// <summary>
    /// Log templates of the Documents page. Identifiers only.
    /// </summary>
    public static class InstitutionDocumentLogMessages
    {
        /// <summary>An exception while reading documents or types.</summary>
        public const string GetDocumentsFailed = "Error while reading the documents of institution {InstitutionId}";

        /// <summary>An exception while reading a document file.</summary>
        public const string GetDocumentFileFailed = "Error while reading the file of document {DocumentId} of institution {InstitutionId}";

        /// <summary>The row names a file that is not in the folder.</summary>
        public const string DocumentFileMissing = "The file of document {DocumentId} of institution {InstitutionId} is missing";

        /// <summary>An exception while saving a document.</summary>
        public const string SaveDocumentFailed = "Error while saving document {DocumentId} of institution {InstitutionId} by user {UserId}";

        /// <summary>An exception while deleting a document.</summary>
        public const string DeleteDocumentFailed = "Error while deleting document {DocumentId} of institution {InstitutionId} by user {UserId}";

        /// <summary>A deleted or unused document file could not be removed.</summary>
        public const string DocumentCleanupFailed = "The document file {FileName} could not be deleted";
    }
}
