namespace CatholicConnect.Donor.Infrastructure.Models.Input.SurveyShare
{
    /// <summary>
    /// Query DTO of the Send Survey pickers (legacy fetch-survey-sharedetails with the organisation from the browser, defect 1): the survey,
    /// paging, search (name or e-mail prefix for donors, name prefix for groups) and sort.
    /// </summary>
    public class SurveySharePickerQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the survey (an event survey of the Admin's organisation).</summary>
        public int SurveyId { get; set; }
    }

    /// <summary>
    /// Input DTO of Send Survey (legacy share-survey: a GET with CSV of ids and e-mails, the link URL and the survey name from the browser,
    /// defect 16): the survey, the donors and the groups (at least one of them).
    /// </summary>
    public class SurveyShareDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the chosen donors (0 to 100, distinct).</summary>
        public List<int> DonorIds { get; set; } = [];

        /// <summary>Gets or sets the chosen groups (0 to 50, distinct).</summary>
        public List<int> GroupIds { get; set; } = [];
    }

    /// <summary>
    /// One recipient of a share as the service hands it to the repository: the donor and the SHA-256 hash of his new token (never the token).
    /// </summary>
    public class SurveyShareRecipientDTO
    {
        /// <summary>Gets or sets the donor.</summary>
        public int DonorId { get; set; }

        /// <summary>Gets or sets the SHA-256 hash of the donor's token as hexadecimal text.</summary>
        public string TokenHash { get; set; } = string.Empty;
    }

    /// <summary>
    /// The share the service hands to the repository: the survey, the groups and the recipients with their token hashes.
    /// </summary>
    public class SurveyShareSaveDTO
    {
        /// <summary>Gets or sets the survey.</summary>
        public int SurveyId { get; set; }

        /// <summary>Gets or sets the chosen groups.</summary>
        public List<int> GroupIds { get; set; } = [];

        /// <summary>Gets or sets the recipients with their token hashes.</summary>
        public List<SurveyShareRecipientDTO> Recipients { get; set; } = [];
    }
}
