namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of My Profile (phase JP3, PHASE.md D3-4, D3-5; script 704), shared by the validators, the controller and the parameter sizes of the repository
    /// (rule 0.20). JobPortal.usp_Profile_Manage checks the same values again in SQL.
    /// </summary>
    public static class ProfileLimits
    {
        /// <summary>The longest headline.</summary>
        public const int HeadlineMaxLength = 150;

        /// <summary>The longest about text and the longest description of an experience or a certification.</summary>
        public const int TextMaxLength = 2000;

        /// <summary>The longest title, organization, location, school, qualification, field, certification name or issuer.</summary>
        public const int NameMaxLength = 150;

        /// <summary>The longest certification link.</summary>
        public const int LinkMaxLength = 500;

        /// <summary>The scheme a certification link must use.</summary>
        public const string LinkScheme = "https";

        /// <summary>The most experiences.</summary>
        public const int ExperiencesMax = 20;

        /// <summary>The most education entries.</summary>
        public const int EducationMax = 10;

        /// <summary>The most certifications.</summary>
        public const int CertificationsMax = 20;

        /// <summary>The most skills.</summary>
        public const int SkillsMax = 50;

        /// <summary>The most languages.</summary>
        public const int LanguagesMax = 10;

        /// <summary>The longest language name.</summary>
        public const int LanguageMaxLength = 50;

        /// <summary>The most badge choices of one save (far above the badges one account can have).</summary>
        public const int BadgesMax = 100;

        /// <summary>The highest language level id (JobPortal.LanguageLevel: 1 Basic, 2 Conversational, 3 Fluent, 4 Native).</summary>
        public const int LanguageLevelMax = 4;

        /// <summary>The highest education level id the validator lets through (JobPortal.EducationLevel is small; the procedure checks the real ids).</summary>
        public const int EducationLevelIdMax = 255;

        /// <summary>The earliest education year.</summary>
        public const int YearMin = 1950;

        /// <summary>How many years after this year an education year may be.</summary>
        public const int YearsAhead = 10;

        /// <summary>The whole of the completeness percent.</summary>
        public const int PercentWhole = 100;

        /// <summary>
        /// The largest request body of a profile save, in bytes (512 KB, [RequestSizeLimit]): 20 experiences or certifications with every text at its longest take
        /// under 200,000 characters of JSON, so a valid section always fits.
        /// </summary>
        public const int RequestMaxBytes = 524_288;
    }

    /// <summary>
    /// Limits of My Résumés (phase JP3, PHASE.md D3-7; script 705). JobPortal.usp_Resume_Manage checks the count, size and type again in SQL.
    /// </summary>
    public static class ResumeLimits
    {
        /// <summary>The most résumés of one account (@ResumesMax of usp_Resume_Manage).</summary>
        public const int ResumesMax = 5;

        /// <summary>The largest résumé file, in bytes (5 MB; @MaxBytes of usp_Resume_Manage).</summary>
        public const long MaxBytes = 5 * 1024 * 1024;

        /// <summary>
        /// The largest request body of UploadResume, in bytes ([RequestSizeLimit]): a file of 5 MB with the multipart overhead fits, and a much larger body is cut
        /// off before it is read; a file between the two answers 413 from the service.
        /// </summary>
        public const long RequestMaxBytes = 6 * 1024 * 1024;

        /// <summary>The largest JSON body of RenameResume, in bytes.</summary>
        public const int RenameRequestMaxBytes = 16_384;

        /// <summary>The longest display name.</summary>
        public const int NameMaxLength = 100;

        /// <summary>The characters a display name cannot hold, because it becomes the download file name.</summary>
        public const string NameForbiddenCharacters = "\\/:*?\"<>|";

        /// <summary>NameForbiddenCharacters as cached search values, for the name checks of the résumé validators (CA1870).</summary>
        public static readonly SearchValues<char> NameForbiddenSearch = SearchValues.Create(NameForbiddenCharacters);

        /// <summary>The number of first bytes read to recognise the file type.</summary>
        public const int SignatureLength = 8;

        /// <summary>The stored type of a PDF.</summary>
        public const string PdfType = "pdf";

        /// <summary>The stored type of a Word 97-2003 document.</summary>
        public const string DocType = "doc";

        /// <summary>The stored type of a Word document.</summary>
        public const string DocxType = "docx";

        /// <summary>The content type of a PDF download.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The content type of a DOC download.</summary>
        public const string DocContentType = "application/msword";

        /// <summary>The content type of a DOCX download.</summary>
        public const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

        /// <summary>The first bytes of an OLE compound file (a DOC).</summary>
        public static ReadOnlySpan<byte> OleSignature => [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

        /// <summary>The first bytes of a zip archive (a DOCX).</summary>
        public static ReadOnlySpan<byte> ZipSignature => [0x50, 0x4B, 0x03, 0x04];

        /// <summary>The name of the Word stream as a compound file directory stores it (UTF-16 little endian "WordDocument"): a DOC holds it.</summary>
        public static ReadOnlySpan<byte> WordDocumentStreamName => [0x57, 0x00, 0x6F, 0x00, 0x72, 0x00, 0x64, 0x00, 0x44, 0x00, 0x6F, 0x00, 0x63, 0x00, 0x75, 0x00, 0x6D, 0x00, 0x65, 0x00, 0x6E, 0x00, 0x74, 0x00];

        /// <summary>The part every Office package holds.</summary>
        public const string PackageContentTypesEntry = "[Content_Types].xml";

        /// <summary>The main part of a Word package (DOCX).</summary>
        public const string PackageDocumentEntry = "word/document.xml";

        /// <summary>The most entries a résumé package may have (a real CV has a few dozen).</summary>
        public const int PackageEntriesMax = 1000;

        /// <summary>The most a résumé package may declare uncompressed, in bytes (guards against a zip bomb; nothing is extracted).</summary>
        public const long PackageUncompressedMaxBytes = 100L * 1024 * 1024;
    }

    /// <summary>
    /// Limits of Job Preferences (phase JP3, PHASE.md D3-8; script 706). JobPortal.usp_Preference_Manage checks the same values again in SQL.
    /// </summary>
    public static class PreferenceLimits
    {
        /// <summary>The most Places I Would Work (JP-D12; @PlacesMax of usp_Preference_Manage).</summary>
        public const int PlacesMax = 5;

        /// <summary>The most employment or workplace type ids of one save (far above the 6 employment and 3 workplace types).</summary>
        public const int TypesMax = 20;

        /// <summary>The largest request body of SavePreferences, in bytes (16 KB, [RequestSizeLimit]).</summary>
        public const int RequestMaxBytes = 16_384;

        /// <summary>The sort column names the place picker accepts: the places are always listed by name, then id (the procedure's fixed order).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["Name"];
    }
}
