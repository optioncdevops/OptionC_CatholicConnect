namespace CatholicConnect.Diocese.Application.Services.Diocese
{
    /// <summary>
    /// Business-logic implementation of IDioceseService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the diocese details screen, the mapping of the procedure results and the logging of failures.
    /// </summary>
    public class DioceseService(IDioceseRepository repository, UserContextData userContext, ILegacySyncQueueService legacySyncQueue, ILogger<DioceseService> logger): IDioceseService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese details form.
        /// Request Flow: DioceseController.GetDiocese() -> DioceseService.GetDioceseAsync() -> IDioceseRepository.GetDioceseAsync().
        /// Validation Details: The request must carry a user (UserContextData.UserId greater than 0).
        /// Business Logic: A missing or deleted diocese answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the diocese.</returns>
        public async Task<ResultArgs> GetDioceseAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var diocese = await repository.GetDioceseAsync();
                    result.StatusCode = diocese is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = diocese is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = diocese;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDioceseFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the diocese details form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the people, country and state lists.
        /// Request Flow: DioceseController.GetDioceseOptions() -> DioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Empty lists are a normal answer (a new diocese has no people yet).
        /// Repository Interaction: Calls IDioceseRepository.GetDioceseOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetDioceseOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetDioceseOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetDioceseOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the diocese details form.
        /// Request Flow: DioceseController.UpdateDiocese() -> DioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync().
        /// Validation Details: DioceseDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: History (rich text) is sanitised with ConversionHelper.ToSafeRichText before the save (null when no text is left). The landline is stored as its national digits (ConversionHelper.ToNationalPhoneDigits: no formatting characters, no country code) with its country calling code in its own field; with no landline the code is cleared. Updated is "Updated Successfully."; NotFound is "No Record Found."; a name that another diocese already has is Conflict
        /// with "A Diocese With This Name Already Exists."; an invalid person or a state outside the country is UnprocessableEntity with its message; a joined on date that conflicts with the leadership history of an office is Conflict with "The Joined On Date Conflicts With The History Of That Office...".
        /// After Updated, the diocese is queued for the background worker, which writes the new name and address over its legacy diocese (owner decisions O17
        /// and O18); queueing never changes this answer.
        /// Repository Interaction: Calls IDioceseRepository.UpdateDioceseAsync(); after an update, ILegacySyncQueueService.EnqueueAsync(LegacySyncKind.Diocese).
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The editable columns.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateDioceseAsync(DioceseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.History = ConversionHelper.ToSafeRichText(input.History);
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    input.Phone = ConversionHelper.ToNationalPhoneDigits(input.Phone, input.LandlineCountryCode);
                    input.LandlineCountryCode = input.Phone is null || string.IsNullOrWhiteSpace(input.LandlineCountryCode) ? null : input.LandlineCountryCode.Trim();
                    var status = await repository.UpdateDioceseAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        DioceseUpdateStatus.Updated => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        DioceseUpdateStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        DioceseUpdateStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.DioceseNameExists),
                        DioceseUpdateStatus.InvalidPerson => (ErrorCodes.UnprocessableEntity, DioceseMessages.DiocesePersonInvalid),
                        DioceseUpdateStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, DioceseMessages.StateNotInCountry),
                        DioceseUpdateStatus.JoinedOnConflict => (ErrorCodes.Conflict, DioceseMessages.DioceseJoinedOnConflict),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    if (status == DioceseUpdateStatus.Updated)
                    {
                        _ = await legacySyncQueue.EnqueueAsync(LegacySyncKind.Diocese, userContext.DioceseId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateDioceseFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
