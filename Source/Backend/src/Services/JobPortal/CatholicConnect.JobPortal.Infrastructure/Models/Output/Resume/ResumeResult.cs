namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Resume
{
    /// <summary>
    /// The columns every résumé row has: id, display name and type.
    /// </summary>
    public class ResumeBaseResult
    {
        /// <summary>Gets or sets the résumé id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the display name (the download name before the extension).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the type, the lower-case extension without the dot ("pdf", "doc", "docx").</summary>
        public string FileType { get; set; } = string.Empty;
    }

    /// <summary>
    /// One résumé of My Résumés (ResumeController.GetResumes, usp_Resume_Manage 5). The stored file name never leaves the API.
    /// </summary>
    public class ResumeResult: ResumeBaseResult
    {
        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Gets or sets a value indicating whether this is the default résumé.</summary>
        public bool IsDefault { get; set; }

        /// <summary>Gets or sets when the résumé was uploaded (UTC).</summary>
        public DateTime UploadedAt { get; set; }
    }

    /// <summary>
    /// One résumé for the download (usp_Resume_Manage 4); only the service reads the stored name.
    /// </summary>
    public class ResumeFileResult: ResumeBaseResult
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of UploadResume: the new résumé id.
    /// </summary>
    public class ResumeSavedResult
    {
        /// <summary>Gets or sets the new résumé id.</summary>
        public int Id { get; set; }
    }
}
