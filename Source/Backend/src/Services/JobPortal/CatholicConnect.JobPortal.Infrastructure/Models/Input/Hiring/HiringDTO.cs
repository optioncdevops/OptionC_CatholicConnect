namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Hiring
{
    /// <summary>
    /// The application an action of the hiring side is about (phase JP5): the base of the note, status, message and interview inputs.
    /// </summary>
    public class ApplicationRefDTO
    {
        /// <summary>
        /// Gets or sets the application.
        /// </summary>
        public int ApplicationId { get; set; }
    }

    /// <summary>
    /// Input DTO of SendApplicantMessage (poster) and SendApplicationMessage (seeker) (PHASE.md D5-8): the application and the plain-text body (1 to
    /// HiringLimits.MessageMaxLength characters after trimming). The side is decided by the procedure from the account, never from the request.
    /// </summary>
    public class MessageDTO: ApplicationRefDTO
    {
        /// <summary>
        /// Gets or sets the message text.
        /// </summary>
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of GetApplicantMessages (poster) and GetApplicationMessages (seeker) (PHASE.md D5-8): the application and the paging of PagedQueryDTO (page size at
    /// most HiringLimits.PageSizeMax); always newest first.
    /// </summary>
    public class MessageQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the application.
        /// </summary>
        public int ApplicationId { get; set; }
    }

    /// <summary>
    /// Input DTO of ProposeInterview (poster, PHASE.md D5-9): when, in which time zone, how long, how (InterviewMode), where or the link, and a note.
    /// </summary>
    public class InterviewDTO: ApplicationRefDTO
    {
        /// <summary>
        /// Gets or sets the start as an ISO 8601 moment with its offset ("Z" or "+05:30"; 60 minutes to 180 days ahead). Bound as a DateTimeOffset so a value
        /// with an offset is never read as server-local time: the validator compares it in UTC and the repository passes its UtcDateTime to SQL Server.
        /// </summary>
        public DateTimeOffset StartsAt { get; set; }

        /// <summary>
        /// Gets or sets the IANA time zone id the poster chose (shown with the time).
        /// </summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the length in minutes (15 to 480).
        /// </summary>
        public int DurationMinutes { get; set; }

        /// <summary>
        /// Gets or sets the mode (InterviewMode: 1 in person, 2 online, 3 phone).
        /// </summary>
        public int Mode { get; set; }

        /// <summary>
        /// Gets or sets the place or the number and who calls (required for in person and phone), or null.
        /// </summary>
        public string? Location { get; set; }

        /// <summary>
        /// Gets or sets the https meeting link (required online), or null.
        /// </summary>
        public string? MeetingLink { get; set; }

        /// <summary>
        /// Gets or sets a note for the applicant, or null.
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// The interview an answer or a cancellation is about, with its note (phase JP5): the base of InterviewCancelDTO and InterviewAnswerDTO.
    /// </summary>
    public class InterviewRefDTO
    {
        /// <summary>
        /// Gets or sets the interview.
        /// </summary>
        public int InterviewId { get; set; }

        /// <summary>
        /// Gets or sets the note, or null.
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Input DTO of CancelInterview (poster, PHASE.md D5-9): the interview and an optional note (up to HiringLimits.InterviewNoteMaxLength).
    /// </summary>
    public class InterviewCancelDTO: InterviewRefDTO
    {
    }

    /// <summary>
    /// Input DTO of AskAnotherTime (seeker, PHASE.md D5-9): the interview and the required "times that suit me" note (1 to HiringLimits.AnswerNoteMaxLength).
    /// </summary>
    public class InterviewAnswerDTO: InterviewRefDTO
    {
    }
}
