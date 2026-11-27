namespace CatholicConnect.Donor.Application.Services.SurveySetting
{
    /// <summary>
    /// Business-logic implementation of ISurveySettingService for the Donor microservice (owner answer Q1, D-B.18).
    /// Service Responsibility:
    /// - Reads and saves the organisation's two survey switches through ISurveySettingRepository (the organisation is the token's); the
    ///   "exactly one enabled" rule is the validator's (legacy: browser only, and broken by the row created on load, defect 15).
    /// </summary>
    public class SurveySettingService(ISurveySettingRepository repository, UserContextData userContext, ILogger<SurveySettingService> logger): ISurveySettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Admin organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Settings page (legacy: a GET of save-survey-setting created a row on every first load, defect 15).
        /// Request Flow: SurveySettingController.Get() -> SurveySettingService.GetAsync() -> ISurveySettingRepository.GetAsync().
        /// Validation Details: None.
        /// Business Logic: No row = both enabled; nothing is written.
        /// Repository Interaction: Calls ISurveySettingRepository.GetAsync() (Donor.usp_SurveySetting_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the SurveySettingResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the settings.</returns>
        public async Task<ResultArgs> GetAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveySettingFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Admin organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Update (legacy "Updated Successfully." / "Updated Failed.", a GET with the organisation from the browser, defects 1 and 5).
        /// Request Flow: SurveySettingController.Save() -> SurveySettingService.SaveAsync() -> ISurveySettingRepository.SaveAsync().
        /// Validation Details: SurveySettingDTOValidator ran before the action (exactly one enabled).
        /// Business Logic: Outcome Done -> Success "Updated Successfully."; NotFound (no organisation in the token) -> NotFound "No Record Found.";
        /// any other code -> InternalServerError "Failed To Save Record.".
        /// Repository Interaction: Calls ISurveySettingRepository.SaveAsync() (Donor.usp_SurveySetting_Manage ActionId 2).
        /// Response Details: ResultArgs without data.
        /// </remarks>
        /// <param name="input">The two switches.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAsync(SurveySettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var outcome = (SurveyOutcome)(await repository.SaveAsync(input)).Outcome;
                result.StatusCode = outcome == SurveyOutcome.Done ? ErrorCodes.Success : outcome == SurveyOutcome.NotFound ? ErrorCodes.NotFound : ErrorCodes.InternalServerError;
                result.StatusMessage = outcome == SurveyOutcome.Done ? ErrorMessages.UpdatedSuccessfully : outcome == SurveyOutcome.NotFound ? ErrorMessages.NoRecordFound : ErrorMessages.SaveFailed;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SurveySettingFailed, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
