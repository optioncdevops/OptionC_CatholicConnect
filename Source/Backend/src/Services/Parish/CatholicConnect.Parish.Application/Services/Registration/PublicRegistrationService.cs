namespace CatholicConnect.Parish.Application.Services.Registration
{
    /// <summary>
    /// Business-logic implementation of IPublicRegistrationService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the public registration page (no sign-in): the parish is the registration key's, nothing of a saved registration is ever
    ///   answered (the legacy read drafts back by sequential ids), and the typed procedure outcomes become catalog messages with explicit status codes.
    /// </summary>
    public class PublicRegistrationService(IRegistrationRepository repository, ILogger<PublicRegistrationService> logger): IPublicRegistrationService
    {
        #region GET Methods

        /// <summary>
        /// Returns the public registration page of a key.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing of the registration link: the parish card and the selects of the forms.
        /// Request Flow: PublicRegistrationController.GetRegistrationForm() -> PublicRegistrationService.GetFormAsync() -> IRegistrationRepository.GetFormAsync().
        /// Validation Details: The key is required (an empty key is not found).
        /// Business Logic: An unknown key is not found; a parish whose switch is off is answered with IsOpen false so the page can say it is closed.
        /// Repository Interaction: Calls IRegistrationRepository.GetFormAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; NotFound with "This Registration Link Is Not Valid."; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The registration key of the parish.</param>
        /// <returns>ResultArgs containing the parish card and the lists.</returns>
        public async Task<ResultArgs> GetFormAsync(Guid key)
        {
            var result = new ResultArgs();
            try
            {
                var form = key == Guid.Empty ? null : await repository.GetFormAsync(key);
                if (form is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ParishMessages.RegistrationLinkInvalid;
                }
                else
                {
                    result.ResultData = form;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRegistrationFormFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a public family registration.
        /// </summary>
        /// <remarks>
        /// Purpose: The family form of the public registration page.
        /// Request Flow: PublicRegistrationController.RegisterFamily() -> PublicRegistrationService.SubmitFamilyAsync() -> IRegistrationRepository.SubmitFamilyAsync().
        /// Validation Details: PublicFamilyRegistrationDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome (MapSubmitRefusal); the identifier of the saved registration is not answered.
        /// Repository Interaction: Calls IRegistrationRepository.SubmitFamilyAsync().
        /// Response Details: Created with "Registration Sent Successfully. The Parish Will Contact You."; NotFound; Conflict; UnprocessableEntity;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The key, the family and its people.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SubmitFamilyAsync(PublicFamilyRegistrationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SubmitFamilyAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ParishMessages.RegistrationSubmitted) : MapSubmitRefusal((RegistrationSaveStatus)saved.Result);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SubmitRegistrationFailed, RegistrationKind.Family);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves a public member registration.
        /// </summary>
        /// <remarks>
        /// Purpose: The member form of the public registration page.
        /// Request Flow: PublicRegistrationController.RegisterMember() -> PublicRegistrationService.SubmitMemberAsync() -> IRegistrationRepository.SubmitMemberAsync().
        /// Validation Details: PublicMemberRegistrationDTOValidator ran before the action (the e-mail and the address are required).
        /// Business Logic: Maps the procedure outcome (MapSubmitRefusal: a country, study level, program or occupation not valid is UnprocessableEntity, as a
        /// state not of its country or missing); the identifier of the saved registration is not answered.
        /// Repository Interaction: Calls IRegistrationRepository.SubmitMemberAsync().
        /// Response Details: Created with "Registration Sent Successfully. The Parish Will Contact You."; NotFound; Conflict; UnprocessableEntity;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The key, the person and the person's address.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SubmitMemberAsync(PublicMemberRegistrationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SubmitMemberAsync(input);
                (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ParishMessages.RegistrationSubmitted) : MapSubmitRefusal((RegistrationSaveStatus)saved.Result);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SubmitRegistrationFailed, RegistrationKind.Member);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of a public submission to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapSubmitRefusal(RegistrationSaveStatus status)
        {
            return status switch
            {
                RegistrationSaveStatus.NotFound => (ErrorCodes.NotFound, ParishMessages.RegistrationLinkInvalid),
                RegistrationSaveStatus.Closed => (ErrorCodes.Conflict, ParishMessages.RegistrationClosed),
                RegistrationSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.RegistrationEmailExists),
                RegistrationSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                RegistrationSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                RegistrationSaveStatus.MemberCountInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.NoMember),
                RegistrationSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ParishSelectionInvalid),
                RegistrationSaveStatus.FamilyCodeExists or RegistrationSaveStatus.AlreadyDecided or RegistrationSaveStatus.MemberCodeExists or RegistrationSaveStatus.FamilyInactive
                    or RegistrationSaveStatus.FamilyInvalid or RegistrationSaveStatus.AddressMissing or RegistrationSaveStatus.Done or RegistrationSaveStatus.NotFamilyHead or RegistrationSaveStatus.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
