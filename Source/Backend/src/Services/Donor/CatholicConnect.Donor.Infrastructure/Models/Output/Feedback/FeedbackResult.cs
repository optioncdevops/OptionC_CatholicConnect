namespace CatholicConnect.Donor.Infrastructure.Models.Output.Feedback
{
    /// <summary>
    /// One event of a feedback picker (Donor.usp_Feedback_Manage ActionId 3): a fund-raising, not-deleted event of the organisation.
    /// </summary>
    public class FeedbackEventResult
    {
        /// <summary>Gets or sets the event.</summary>
        public int EventId { get; set; }

        /// <summary>Gets or sets the event name.</summary>
        public string EventName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The organisation row of a feedback picker (Donor.usp_Feedback_Manage ActionId 3, result set 1): present only when the caller may use it.
    /// </summary>
    public class FeedbackOrganizationKeyResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }
    }

    /// <summary>
    /// One organisation of the donor's feedback sections (ActionId 2) with the "Responded/Total" counts of his feedback.
    /// </summary>
    public class FeedbackOrganizationResult: FeedbackOrganizationKeyResult
    {
        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number of the caller's feedback to the organisation.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets how many of them have a reply.</summary>
        public int RespondedCount { get; set; }
    }

    /// <summary>
    /// One donor of the Admin's donor picker (ActionId 7): a donor who posted feedback to the organisation.
    /// </summary>
    public class FeedbackDonorResult
    {
        /// <summary>Gets or sets the donor (dbo.UserDetails.UserId).</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the donor's name.</summary>
        public string DonorName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One donor card of the Admin's feedback page (ActionId 5) with the "Responded/Total" counts in the filter.
    /// </summary>
    public class FeedbackDonorSummaryResult: FeedbackDonorResult
    {
        /// <summary>Gets or sets the number of the donor's feedback in the filter.</summary>
        public int TotalCount { get; set; }

        /// <summary>Gets or sets how many of them have a reply.</summary>
        public int RespondedCount { get; set; }
    }

    /// <summary>
    /// The columns every feedback row shows (ActionIds 4 and 6).
    /// </summary>
    public class FeedbackBaseResult
    {
        /// <summary>Gets or sets the feedback.</summary>
        public int FeedbackId { get; set; }

        /// <summary>Gets or sets the event name, or null when none was chosen.</summary>
        public string? EventName { get; set; }

        /// <summary>Gets or sets the type: 1 Appreciation, 2 Improvement, 3 Positive Notes.</summary>
        public int FeedbackTypeId { get; set; }

        /// <summary>Gets or sets the type name.</summary>
        public string FeedbackTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the text.</summary>
        public string Feedback { get; set; } = string.Empty;

        /// <summary>Gets or sets when it was posted (the legacy PostedOn and PostedTime, server time).</summary>
        public DateTime PostedOn { get; set; }

        /// <summary>Gets or sets the reply, or null.</summary>
        public string? Response { get; set; }

        /// <summary>Gets or sets the name of the Admin who replied, or null.</summary>
        public string? RespondedByName { get; set; }

        /// <summary>Gets or sets when the reply was saved, or null.</summary>
        public DateTime? RespondedOn { get; set; }
    }

    /// <summary>
    /// One feedback of the donor's own list (ActionId 4).
    /// </summary>
    public class MyFeedbackResult: FeedbackBaseResult
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One feedback of the Admin's list (ActionId 6), with the poster's name (legacy "added by" showed the Admin's own name, defect 18).
    /// </summary>
    public class FeedbackListResult: FeedbackBaseResult
    {
        /// <summary>Gets or sets the donor who posted it.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the poster's name.</summary>
        public string PostedByName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it can still be replied (no reply yet).</summary>
        public bool CanReply { get; set; }
    }

    /// <summary>
    /// The outcome of a feedback save (ActionId 1): the outcome code (the Application enum FeedbackOutcome) and the new feedback id.
    /// </summary>
    public class FeedbackSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the new feedback, or 0 when nothing was saved.</summary>
        public int FeedbackId { get; set; }
    }
}
