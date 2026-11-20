namespace CatholicConnect.Donor.Infrastructure.Models.Input.Feedback
{
    /// <summary>
    /// The organisation whose events a feedback picker lists (legacy getfeedback-donor ActionId 2). A donor names one of his organisations; for an
    /// Admin the value is ignored and the token's organisation is used.
    /// </summary>
    public class FeedbackOrganizationKeyDTO
    {
        /// <summary>Gets or sets the organisation (dbo.Organizations.OrganizationId), or null.</summary>
        public int? OrganizationId { get; set; }
    }

    /// <summary>
    /// Input DTO of a donor's feedback (legacy savefeedback-donor: a GET with the donor and the organisation from the browser and no check,
    /// defects 1, 5 and 17). The donor is the token's user, never a field.
    /// </summary>
    public class FeedbackDTO
    {
        /// <summary>Gets or sets the organisation (one of the caller's: home or accepted, not-deleted membership).</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the event (a fund-raising, not-deleted event of the organisation), or null for none (the legacy stored -1).</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the type: 1 Appreciation, 2 Improvement, 3 Positive Notes.</summary>
        public int FeedbackTypeId { get; set; }

        /// <summary>Gets or sets the text (1 to 500 characters).</summary>
        public string Feedback { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query DTO of the donor's own feedback (Feedback List of Add Feedback): paging, search (feedback text prefix), sort (posted) and the
    /// optional organisation of one section.
    /// </summary>
    public class MyFeedbackQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the organisation of the section, or null for all.</summary>
        public int? OrganizationId { get; set; }
    }

    /// <summary>
    /// Query DTO of the Admin's feedback pages (legacy getfeedback-donoradmin: the organisation from the browser, the headers counted over all
    /// dates, defects 1 and 18): paging, search (donor name prefix), sort and the legacy filters. The organisation is the token's.
    /// </summary>
    public class FeedbackFilterQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the donor, or null for all.</summary>
        public int? DonorId { get; set; }

        /// <summary>Gets or sets the event, or null for all.</summary>
        public int? EventId { get; set; }

        /// <summary>Gets or sets the feedback type (1 to 3), or null for all.</summary>
        public int? FeedbackTypeId { get; set; }

        /// <summary>Gets or sets the first posted date, or null for no lower bound.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Gets or sets the last posted date, or null for no upper bound.</summary>
        public DateTime? EndDate { get; set; }
    }

    /// <summary>
    /// Input DTO of the Admin's reply (legacy savefeedback-donoradmin: a GET through the read procedure, any number of times, no organisation
    /// check, defect 18). The replier is the token's user.
    /// </summary>
    public class FeedbackReplyDTO
    {
        /// <summary>Gets or sets the feedback (of the token's organisation).</summary>
        public int FeedbackId { get; set; }

        /// <summary>Gets or sets the reply (1 to 500 characters).</summary>
        public string Response { get; set; } = string.Empty;
    }
}
