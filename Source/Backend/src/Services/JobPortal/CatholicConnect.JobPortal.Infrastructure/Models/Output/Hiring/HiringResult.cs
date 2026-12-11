namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Hiring
{
    /// <summary>
    /// The outcome of a hiring write (usp_Applicant_Manage 1 and 2, usp_ApplicationMessage_Manage 1, usp_Interview_Manage 1 to 3, usp_Notice_Manage 1 and 2):
    /// the new id of an insert, 1 done, or a negative HiringStatus code.
    /// </summary>
    public class HiringResult
    {
        /// <summary>Gets or sets the new id, 1, or a negative HiringStatus code.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The answer of an insert of the hiring side (a note, a message, an interview proposal): the new id.
    /// </summary>
    public class HiringSavedResult
    {
        /// <summary>Gets or sets the new id.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// A page read by a hiring list procedure that answers a Result first (1, or a negative HiringStatus code), then the page and the total.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    public class HiringPageResult<T>
    {
        /// <summary>Gets or sets 1, or a negative HiringStatus code (then the page is empty).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the page.</summary>
        public PagedResult<T> Page { get; set; } = new();
    }

    /// <summary>
    /// One message of a thread (usp_ApplicationMessage_Manage 2, PHASE.md D5-8): the seeker sees the employer as the hiring name, the poster side sees which
    /// colleague wrote and the applicant by its name. Plain text, never HTML.
    /// </summary>
    public class MessageResult
    {
        /// <summary>Gets or sets the message id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the side that wrote it (MessageSide: 1 employer, 2 applicant).</summary>
        public int Side { get; set; }

        /// <summary>Gets or sets the name shown for the sender.</summary>
        public string SenderName { get; set; } = string.Empty;

        /// <summary>Gets or sets the text.</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was sent (UTC).</summary>
        public DateTime SentAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the side that did not write it has opened the thread since (ReadAt set); for the reader's own
        /// messages: the other side has read it.</summary>
        public bool IsRead { get; set; }

        /// <summary>Gets or sets a value indicating whether the message is new to the reader: written by the other side and unread until this read of the thread
        /// (script 726; always false for the reader's own messages).</summary>
        public bool IsNew { get; set; }
    }

    /// <summary>
    /// One interview as both sides see it (PHASE.md D5-9): when, the time zone, how long, how, where or the link, and the notes of the proposal, the answer and the
    /// cancellation.
    /// </summary>
    public class InterviewResult
    {
        /// <summary>Gets or sets the interview id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the status (InterviewStatus: 1 Proposed, 2 Accepted, 3 Another Time Asked, 4 Cancelled).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the start (UTC).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the IANA time zone the poster chose.</summary>
        public string TimeZoneId { get; set; } = string.Empty;

        /// <summary>Gets or sets the length in minutes.</summary>
        public int DurationMinutes { get; set; }

        /// <summary>Gets or sets the mode (InterviewMode).</summary>
        public int Mode { get; set; }

        /// <summary>Gets or sets the place (in person, phone), or null.</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the meeting link (online), or null.</summary>
        public string? MeetingLink { get; set; }

        /// <summary>Gets or sets the note of the proposal, or null.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets the seeker's "times that suit me", or null.</summary>
        public string? AnswerNote { get; set; }

        /// <summary>Gets or sets the poster's note of the cancellation, or null.</summary>
        public string? CancelNote { get; set; }
    }

    /// <summary>
    /// One interview on the seeker's application (usp_Application_Manage 4 since 723).
    /// </summary>
    public class SeekerInterviewResult: InterviewResult
    {
        /// <summary>Gets or sets a value indicating whether the seeker may still accept or ask for another time (Proposed and in the future).</summary>
        public bool CanAnswer { get; set; }
    }

    /// <summary>
    /// One interview on the poster's applicant details (usp_Applicant_Manage 4).
    /// </summary>
    public class PosterInterviewResult: InterviewResult
    {
        /// <summary>Gets or sets when it was proposed (UTC).</summary>
        public DateTime ProposedAt { get; set; }

        /// <summary>Gets or sets the name of the colleague who proposed it.</summary>
        public string? ProposedByName { get; set; }

        /// <summary>Gets or sets a value indicating whether it may still be cancelled (Proposed or Accepted and in the future).</summary>
        public bool CanCancel { get; set; }
    }
}
