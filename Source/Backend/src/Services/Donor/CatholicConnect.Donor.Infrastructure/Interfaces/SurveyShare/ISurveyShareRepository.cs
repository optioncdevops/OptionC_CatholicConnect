namespace CatholicConnect.Donor.Infrastructure.Interfaces.SurveyShare
{
    /// <summary>
    /// Data access of survey sharing (Donor.usp_SurveyShare_Manage, script 032). The caller, his organisation and role come from
    /// UserContextData inside the implementation; a token reaches the database only as its SHA-256 hash.
    /// </summary>
    public interface ISurveyShareRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donors a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of Send Survey.
        /// Request Flow: SurveyShareService.GetDonorsAsync() -> ISurveyShareRepository.GetDonorsAsync() -> SQL Server.
        /// Validation Details: None; SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Accepted Donor members not shared yet; empty out of scope.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 1.
        /// Response Details: The page.
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<SurveyShareDonorResult>> GetDonorsAsync(SurveySharePickerQueryDTO query);

        /// <summary>
        /// Returns one page of the groups a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The group list of Send Survey.
        /// Request Flow: SurveyShareService.GetGroupsAsync() -> ISurveyShareRepository.GetGroupsAsync() -> SQL Server.
        /// Validation Details: None; SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Groups of the organisation not shared yet.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 2.
        /// Response Details: The page.
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<SurveyShareGroupResult>> GetGroupsAsync(SurveySharePickerQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Resolves the chosen donors and groups into the new recipients.
        /// </summary>
        /// <remarks>
        /// Purpose: The first step of Send Survey (one token per new recipient).
        /// Request Flow: SurveyShareService.ShareAsync() -> ISurveyShareRepository.GetRecipientsAsync() -> SQL Server.
        /// Validation Details: None; SurveyShareDTOValidator ran before the action.
        /// Business Logic: A group stands for its joined, subscribed members; already shared donors are left out.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 3.
        /// Response Details: The outcome and the donors.
        /// </remarks>
        /// <param name="input">The survey, the donors and the groups.</param>
        /// <returns>The outcome and the recipients.</returns>
        Task<SurveyShareRecipientsResult> GetRecipientsAsync(SurveyShareDTO input);

        /// <summary>
        /// Stores the share: one share row and one link per new recipient, one row per new group.
        /// </summary>
        /// <remarks>
        /// Purpose: The second step of Send Survey.
        /// Request Flow: SurveyShareService.ShareAsync() -> ISurveyShareRepository.ShareAsync() -> SQL Server.
        /// Validation Details: None; the service built the input from a validated DTO.
        /// Business Logic: One transaction; nothing saved when anything is out of scope.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 4.
        /// Response Details: The outcome and the number of links.
        /// </remarks>
        /// <param name="input">The survey, the groups and the recipients with their token hashes.</param>
        /// <returns>The outcome row.</returns>
        Task<SurveyShareSaveResult> ShareAsync(SurveyShareSaveDTO input);

        /// <summary>
        /// Returns the survey title and organisation name of a valid link, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The anonymous landing /survey/{token}.
        /// Request Flow: SurveyShareService.ResolveAsync() -> ISurveyShareRepository.ResolveAsync() -> SQL Server.
        /// Validation Details: None; ShareTokenDTOValidator ran before the action.
        /// Business Logic: Only the two names.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 5.
        /// Response Details: The names, or null.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The names, or null.</returns>
        Task<SurveyShareResolveResult?> ResolveAsync(string tokenHash);

        /// <summary>
        /// Opens a valid link for its recipient: marks the share read and returns the survey and event, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing after sign-in.
        /// Request Flow: SurveyShareService.OpenAsync() -> ISurveyShareRepository.OpenAsync() -> SQL Server.
        /// Validation Details: None; ShareTokenDTOValidator ran before the action.
        /// Business Logic: The caller must be the recipient.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 6.
        /// Response Details: The survey and event, or null.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The survey and event, or null.</returns>
        Task<SurveyShareOpenResult?> OpenAsync(string tokenHash);

        #endregion POST Methods
    }
}
