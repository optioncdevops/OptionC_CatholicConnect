namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Application
{
    /// <summary>
    /// Input DTO of ApplicationController.Apply (phase JP4, PHASE.md D4-8), multipart: "jobId", "resumeId" (a résumé of the account's library) or "resumeFile"
    /// (an upload, not added to the library) or neither, "coverLetter", "answers" (JSON [{questionId, value, optionIds[]}]; a File question is never in it) and the
    /// file answers as "answerFiles" with "answerFileQuestionIds" in the same order.
    /// </summary>
    public class ApplyDTO
    {
        /// <summary>
        /// Gets or sets the job.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets a résumé of the account's library, or null.
        /// </summary>
        public int? ResumeId { get; set; }

        /// <summary>
        /// Gets or sets an uploaded résumé (PDF, DOC or DOCX up to ResumeLimits.MaxBytes, by content), or null.
        /// </summary>
        public IFormFile? ResumeFile { get; set; }

        /// <summary>
        /// Gets or sets the cover letter (plain text up to ApplicationLimits.CoverLetterMaxLength), or null.
        /// </summary>
        public string? CoverLetter { get; set; }

        /// <summary>
        /// Gets or sets the answers as JSON text (at most ApplicationLimits.AnswersJsonMaxLength characters), or null for none.
        /// </summary>
        public string? Answers { get; set; }

        /// <summary>
        /// Gets or sets the file answers, one per File question, in the order of AnswerFileQuestionIds.
        /// </summary>
        public List<IFormFile> AnswerFiles { get; set; } = [];

        /// <summary>
        /// Gets or sets the question of each file answer, in the order of AnswerFiles.
        /// </summary>
        public List<int> AnswerFileQuestionIds { get; set; } = [];

        /// <summary>
        /// Reads the "answers" JSON text (CommonMethods.TryDeserializeObject: Newtonsoft, names matched without regard to case, never throws).
        /// </summary>
        /// <returns>The answers (empty when none was sent), or null when the text is too long or not a JSON array of answers.</returns>
        public List<ApplyAnswerDTO>? ParsedAnswers()
        {
            if (string.IsNullOrWhiteSpace(Answers))
            {
                return [];
            }

            return Answers.Length <= ApplicationLimits.AnswersJsonMaxLength && CommonMethods.TryDeserializeObject(Answers, out List<ApplyAnswerDTO>? answers) ? answers : null;
        }

        /// <summary>
        /// Returns the cover letter trimmed, or null when it is empty.
        /// </summary>
        /// <returns>The cover letter, or null.</returns>
        public string? CoverLetterText()
        {
            return string.IsNullOrWhiteSpace(CoverLetter) ? null : CoverLetter.Trim();
        }

        /// <summary>
        /// Returns the name a stored file of an application shows: the upload's file name without any folder part, trimmed.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <returns>The display name.</returns>
        public static string FileDisplayName(IFormFile file)
        {
            ArgumentNullException.ThrowIfNull(file);
            return Path.GetFileName(file.FileName ?? string.Empty).Trim();
        }

        /// <summary>
        /// Recognises the type of an uploaded file by its extension and content, with the résumé rule of phase JP3 (ResumeUploadDTO.FileTypeByContent).
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <returns>"pdf", "doc" or "docx", or null when the file is not one of them.</returns>
        public static string? FileTypeByContent(IFormFile file)
        {
            return new ResumeUploadDTO { File = file }.FileTypeByContent();
        }
    }

    /// <summary>
    /// One answer of the "answers" JSON of Apply: the question, the text of a text, number, date or link question (null for a choice), and the chosen option
    /// ids of a choice question (empty for the others).
    /// </summary>
    public class ApplyAnswerDTO
    {
        /// <summary>
        /// Gets or sets the question.
        /// </summary>
        public int QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the answer text, or null.
        /// </summary>
        public string? Value { get; set; }

        /// <summary>
        /// Gets or sets the chosen option ids, or null.
        /// </summary>
        public List<int>? OptionIds { get; set; }
    }

    /// <summary>
    /// A file the service stored for an application (the résumé copy or a file answer), recorded by usp_Application_Manage 1; built by the service, never bound
    /// from a request.
    /// </summary>
    public class ApplicationFileRecordDTO
    {
        /// <summary>
        /// Gets or sets the kind (ApplicationFileKind: 1 the résumé, 2 a file answer).
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the question of a file answer, or null for the résumé.
        /// </summary>
        public int? QuestionId { get; set; }

        /// <summary>
        /// Gets or sets the server-chosen stored file name.
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name the file shows.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type ("pdf", "doc" or "docx").
        /// </summary>
        public string FileType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size in bytes.
        /// </summary>
        public long SizeBytes { get; set; }
    }

    /// <summary>
    /// What the service records for an application after it stored the files (usp_Application_Manage 1); built by the service, never bound from a request.
    /// </summary>
    public class ApplicationRecordDTO
    {
        /// <summary>
        /// Gets or sets the job.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets the cover letter, or null.
        /// </summary>
        public string? CoverLetter { get; set; }

        /// <summary>
        /// Gets or sets the answers.
        /// </summary>
        public List<ApplyAnswerDTO> Answers { get; set; } = [];

        /// <summary>
        /// Gets or sets the stored files.
        /// </summary>
        public List<ApplicationFileRecordDTO> Files { get; set; } = [];

        /// <summary>
        /// Writes the answers as the @Answers JSON array the procedure reads (System.Text.Json: QuestionId, Value, OptionIds).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string AnswersJson()
        {
            return JsonSerializer.Serialize(Answers.Select(answer => new ApplyAnswerDTO { QuestionId = answer.QuestionId, Value = answer.Value, OptionIds = answer.OptionIds ?? [] }));
        }

        /// <summary>
        /// Writes the stored files as the @Files JSON array the procedure reads (System.Text.Json, the property names of ApplicationFileRecordDTO).
        /// </summary>
        /// <returns>The JSON array.</returns>
        public string FilesJson()
        {
            return JsonSerializer.Serialize(Files);
        }
    }

    /// <summary>
    /// Input DTO of ApplicationController.MarkExternalApplied (PHASE.md D4-9): the job and whether "I applied" is set or cleared.
    /// </summary>
    public class MarkExternalAppliedDTO
    {
        /// <summary>
        /// Gets or sets the job.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether "I applied" is set (true) or cleared (false).
        /// </summary>
        public bool Applied { get; set; }
    }

    /// <summary>
    /// Query of ApplicationController.GetMyApplications (PHASE.md D4-10): the paging of PagedQueryDTO (page size at most JobSearchLimits.PageSizeMax) and an
    /// optional status (1 to 5); always newest first.
    /// </summary>
    public class MyApplicationsQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the status filter (ApplicationStatus), or null for every status and the external jobs marked "I applied".
        /// </summary>
        public int? Status { get; set; }
    }
}
