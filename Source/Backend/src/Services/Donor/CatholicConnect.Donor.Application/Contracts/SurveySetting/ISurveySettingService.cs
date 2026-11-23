namespace CatholicConnect.Donor.Application.Contracts.SurveySetting
{
    /// <summary>
    /// Business logic of the organisation's Survey Settings (owner answer Q1: an organisation master switch; PHASE.md 1.1, item D-B.18).
    /// </summary>
    public interface ISurveySettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Admin organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Settings page.
        /// Request Flow: SurveySettingController.Get() -> ISurveySettingService.GetAsync() -> ISurveySettingRepository.GetAsync().
        /// Validation Details: None.
        /// Business Logic: No row = both enabled; nothing is written.
        /// Repository Interaction: Calls ISurveySettingRepository.GetAsync().
        /// Response Details: Success with the settings; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the settings.</returns>
        Task<ResultArgs> GetAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Admin organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Update of the Survey Settings page.
        /// Request Flow: SurveySettingController.Save() -> ISurveySettingService.SaveAsync() -> ISurveySettingRepository.SaveAsync().
        /// Validation Details: SurveySettingDTOValidator ran before the action (exactly one enabled).
        /// Business Logic: Upsert of the organisation's row.
        /// Repository Interaction: Calls ISurveySettingRepository.SaveAsync().
        /// Response Details: Success "Updated Successfully."; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The two switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveAsync(SurveySettingDTO input);

        #endregion PUT Methods
    }
}
