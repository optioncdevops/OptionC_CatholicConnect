namespace CatholicConnect.Donor.Infrastructure.Interfaces.SurveySetting
{
    /// <summary>
    /// Data access of the organisation's Survey Settings (Donor.usp_SurveySetting_Manage, script 029). The organisation and the role come from
    /// UserContextData inside the implementation.
    /// </summary>
    public interface ISurveySettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisation's settings (no row = both enabled).
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Settings page.
        /// Request Flow: SurveySettingService.GetAsync() -> ISurveySettingRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Nothing is written on a read.
        /// Repository Interaction: Donor.usp_SurveySetting_Manage ActionId 1.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings.</returns>
        Task<SurveySettingResult> GetAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Update of the Survey Settings page.
        /// Request Flow: SurveySettingService.SaveAsync() -> ISurveySettingRepository.SaveAsync() -> SQL Server.
        /// Validation Details: None; SurveySettingDTOValidator ran before the action.
        /// Business Logic: Updates the row or inserts it.
        /// Repository Interaction: Donor.usp_SurveySetting_Manage ActionId 2.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The two switches.</param>
        /// <returns>The outcome row.</returns>
        Task<OutcomeResult> SaveAsync(SurveySettingDTO input);

        #endregion PUT Methods
    }
}
