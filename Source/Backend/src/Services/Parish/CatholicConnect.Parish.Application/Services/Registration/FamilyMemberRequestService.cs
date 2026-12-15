namespace CatholicConnect.Parish.Application.Services.Registration
{
    /// <summary>
    /// Business-logic implementation of IFamilyMemberRequestService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the family member requests of the member portal and logs failures; the parish and the account are the token's.
    ///   Who is the Head of Family, and every other rule of a request, is decided by Parish.usp_Registration_Manage (script 908).
    /// </summary>
    public class FamilyMemberRequestService(IFamilyMemberRequestRepository repository, UserContextData userContext, ILogger<FamilyMemberRequestService> logger): IFamilyMemberRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in Head of Family's requests for new family members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Member Requests card of the Family Profile.
        /// Request Flow: FamilyMemberRequestController.GetMyFamilyMemberRequests() -> FamilyMemberRequestService.GetMyRequestsAsync() -> IFamilyMemberRequestRepository.GetMyRequestsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Only the Head of Family sees the requests; the procedure's head flag decides.
        /// Repository Interaction: Calls IFamilyMemberRequestRepository.GetMyRequestsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the requests; Forbidden with ParishMessages.FamilyMemberRequestNotHead; UnAuthorized;
        /// InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the requests.</returns>
        public async Task<ResultArgs> GetMyRequestsAsync()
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
                    var list = await repository.GetMyRequestsAsync();
                    if (!list.IsHead)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.FamilyMemberRequestNotHead;
                    }
                    else
                    {
                        result.ResultData = list.Requests;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyMemberRequestsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the Add Family Member dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the Add Family Member dialog of the Family Profile.
        /// Request Flow: FamilyMemberRequestController.GetFamilyMemberRequestOptions() -> FamilyMemberRequestService.GetOptionsAsync() -> IFamilyMemberRequestRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the lists are the active rows.
        /// Repository Interaction: Calls IFamilyMemberRequestRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyMemberRequestsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the signed-in Head of Family for a new member of the family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Family Member dialog of the Family Profile.
        /// Request Flow: FamilyMemberRequestController.AddMyFamilyMemberRequest() -> FamilyMemberRequestService.AddRequestAsync() -> IFamilyMemberRequestRepository.AddRequestAsync().
        /// Validation Details: FamilyMemberProfileDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses a caller who is not the Head of Family (-3), an account without a family (0), an inactive family (-9), a lookup
        /// that is not valid (-15), a person who is a member or a waiting request already (-96) and an e-mail of a waiting member registration (-97).
        /// Repository Interaction: Calls IFamilyMemberRequestRepository.AddRequestAsync().
        /// Response Details: Created with ParishMessages.FamilyMemberRequestSubmitted; Forbidden (not the head); NotFound (no family); Conflict (inactive family,
        /// person or e-mail exists); UnprocessableEntity (a lookup); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The person.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddRequestAsync(FamilyMemberProfileDTO input)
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
                    var saved = await repository.AddRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ParishMessages.FamilyMemberRequestSubmitted) : (RegistrationSaveStatus)saved.Result switch
                    {
                        RegistrationSaveStatus.NotFound => (ErrorCodes.NotFound, ParishMessages.FamilyMemberRequestNoFamily),
                        RegistrationSaveStatus.NotFamilyHead => (ErrorCodes.Forbidden, ParishMessages.FamilyMemberRequestNotHead),
                        RegistrationSaveStatus.FamilyInactive => (ErrorCodes.Conflict, ParishMessages.FamilyInactive),
                        RegistrationSaveStatus.PersonExists => (ErrorCodes.Conflict, ParishMessages.FamilyMemberRequestPersonExists),
                        RegistrationSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.RegistrationEmailExists),
                        RegistrationSaveStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ParishSelectionInvalid),
                        RegistrationSaveStatus.FamilyCodeExists or RegistrationSaveStatus.AlreadyDecided or RegistrationSaveStatus.AddressMissing or RegistrationSaveStatus.MemberCodeExists
                            or RegistrationSaveStatus.MemberCountInvalid or RegistrationSaveStatus.StateRequired or RegistrationSaveStatus.StateNotInCountry or RegistrationSaveStatus.Closed
                            or RegistrationSaveStatus.FamilyInvalid or RegistrationSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.AddFamilyMemberRequestFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
