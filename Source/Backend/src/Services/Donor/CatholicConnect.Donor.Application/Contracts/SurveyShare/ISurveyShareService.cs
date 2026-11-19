namespace CatholicConnect.Donor.Application.Contracts.SurveyShare
{
    /// <summary>
    /// Business logic of survey sharing (owner answer Q2 "do as legacy": Send Survey to donors and groups, one link per recipient, mail off; the
    /// anonymous resolve of a link and its opening after sign-in), item D-B.19.
    /// </summary>
    public interface ISurveyShareService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donors a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of Send Survey.
        /// Request Flow: SurveyShareController.GetDonors() -> ISurveyShareService.GetDonorsAsync() -> ISurveyShareRepository.GetDonorsAsync().
        /// Validation Details: SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls ISurveyShareRepository.GetDonorsAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetDonorsAsync(SurveySharePickerQueryDTO query);

        /// <summary>
        /// Returns one page of the groups a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The group list of Send Survey.
        /// Request Flow: SurveyShareController.GetGroups() -> ISurveyShareService.GetGroupsAsync() -> ISurveyShareRepository.GetGroupsAsync().
        /// Validation Details: SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls ISurveyShareRepository.GetGroupsAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetGroupsAsync(SurveySharePickerQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Shares a survey with donors and groups: one non-guessable link per new recipient; mail is off.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Survey.
        /// Request Flow: SurveyShareController.Share() -> ISurveyShareService.ShareAsync() -> ISurveyShareRepository.GetRecipientsAsync() and ShareAsync().
        /// Validation Details: SurveyShareDTOValidator ran before the action.
        /// Business Logic: Only the token hashes are stored; the log has the count and the user only.
        /// Repository Interaction: Calls ISurveyShareRepository.GetRecipientsAsync() and ShareAsync().
        /// Response Details: Created; Success (nobody new); NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The survey, the donors and the groups.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ShareAsync(SurveyShareDTO input);

        /// <summary>
        /// Resolves a survey link to the survey title and the organisation name (anonymous).
        /// </summary>
        /// <remarks>
        /// Purpose: The landing /survey/{token} before sign-in.
        /// Request Flow: SurveyShareController.Resolve() -> ISurveyShareService.ResolveAsync() -> ISurveyShareRepository.ResolveAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action.
        /// Business Logic: One generic answer for any link that is not valid.
        /// Repository Interaction: Calls ISurveyShareRepository.ResolveAsync().
        /// Response Details: Success with the names; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the names.</returns>
        Task<ResultArgs> ResolveAsync(ShareTokenDTO input);

        /// <summary>
        /// Opens a survey link for its recipient.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing after sign-in.
        /// Request Flow: SurveyShareController.Open() -> ISurveyShareService.OpenAsync() -> ISurveyShareRepository.OpenAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action.
        /// Business Logic: Only the recipient opens it.
        /// Repository Interaction: Calls ISurveyShareRepository.OpenAsync().
        /// Response Details: Success with the survey and event; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the survey and event.</returns>
        Task<ResultArgs> OpenAsync(ShareTokenDTO input);

        #endregion POST Methods
    }
}
