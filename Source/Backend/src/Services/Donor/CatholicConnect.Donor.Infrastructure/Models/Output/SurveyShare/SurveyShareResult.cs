namespace CatholicConnect.Donor.Infrastructure.Models.Output.SurveyShare
{
    /// <summary>
    /// One donor of the Send Survey donor picker (Donor.usp_SurveyShare_Manage ActionId 1).
    /// </summary>
    public class SurveyShareDonorResult
    {
        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the donor's name.</summary>
        public string DonorName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One group of the Send Survey group picker (ActionId 2).
    /// </summary>
    public class SurveyShareGroupResult
    {
        /// <summary>Gets or sets the group.</summary>
        public int GroupId { get; set; }

        /// <summary>Gets or sets the group name.</summary>
        public string GroupName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether it is a family group.</summary>
        public bool IsFamilyGroup { get; set; }
    }

    /// <summary>
    /// The recipients of a share before the links are made (ActionId 3): the outcome and the new recipients.
    /// </summary>
    public class SurveyShareRecipientsResult: OutcomeResult
    {
        /// <summary>Gets or sets the donors who get a link (not shared yet).</summary>
        public List<int> DonorIds { get; set; } = [];
    }

    /// <summary>
    /// The outcome of a share (ActionId 4).
    /// </summary>
    public class SurveyShareSaveResult: OutcomeResult
    {
        /// <summary>Gets or sets the number of links stored (new recipients).</summary>
        public int RecipientCount { get; set; }
    }

    /// <summary>
    /// The two names a valid survey link shows before sign-in (ActionId 5).
    /// </summary>
    public class SurveyShareResolveResult
    {
        /// <summary>Gets or sets the survey title.</summary>
        public string SurveyTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the organisation name.</summary>
        public string OrganizationName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The survey and event a link opens for its recipient (ActionId 6).
    /// </summary>
    public class SurveyShareOpenResult
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the survey's event.</summary>
        public int EventId { get; set; }
    }
}
