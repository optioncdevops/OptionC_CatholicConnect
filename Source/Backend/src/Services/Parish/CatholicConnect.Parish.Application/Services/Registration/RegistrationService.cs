namespace CatholicConnect.Parish.Application.Services.Registration
{
    /// <summary>
    /// Business-logic implementation of IRegistrationService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the online registrations on New Registrations, maps the typed procedure outcomes to catalog messages and explicit status
    ///   codes, and logs failures; the parish and the decider are the token's (the legacy took the approver id from the request and let anyone approve).
    /// </summary>
    public class RegistrationService(IRegistrationRepository repository, UserContextData userContext, ILogger<RegistrationService> logger): IRegistrationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the registrations of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Requests and Member Requests tabs of New Registrations.
        /// Request Flow: RegistrationController.GetRegistrations() -> RegistrationService.GetRegistrationsAsync() -> IRegistrationRepository.GetListAsync().
        /// Validation Details: RegistrationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the newest first unless sorted by name.
        /// Repository Interaction: Calls IRegistrationRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRegistrationsAsync(RegistrationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRegistrationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one registration of the parish with its people.
        /// </summary>
        /// <remarks>
        /// Purpose: The View dialog of a registration.
        /// Request Flow: RegistrationController.GetRegistration() -> RegistrationService.GetRegistrationAsync() -> IRegistrationRepository.GetByIdAsync().
        /// Validation Details: The id must be positive; the request must carry a user.
        /// Business Logic: A registration of another parish is not found.
        /// Repository Interaction: Calls IRegistrationRepository.GetByIdAsync().
        /// Response Details: Success with the registration and its people; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The registration identifier.</param>
        /// <returns>ResultArgs containing the registration and its people.</returns>
        public async Task<ResultArgs> GetRegistrationAsync(int id)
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
                    var detail = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = detail;
                    (result.StatusCode, result.StatusMessage) = detail is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRegistrationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the registration key of the parish and its switch.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration link shown on New Registrations (the app builds the address from the key).
        /// Request Flow: RegistrationController.GetRegistrationLink() -> RegistrationService.GetLinkAsync() -> IRegistrationRepository.GetLinkAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The key is created with the setting row when the parish has none.
        /// Repository Interaction: Calls IRegistrationRepository.GetLinkAsync().
        /// Response Details: Success with the key and the switch; UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the key and the switch.</returns>
        public async Task<ResultArgs> GetLinkAsync()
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
                    var link = await repository.GetLinkAsync();
                    result.ResultData = link;
                    (result.StatusCode, result.StatusMessage) = link is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRegistrationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the families of the parish for the family picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family select of the approval of a member registration (the approver may have no right on Families).
        /// Request Flow: RegistrationController.SearchRegistrationFamilies() -> RegistrationService.SearchFamiliesAsync() -> IRegistrationRepository.SearchFamiliesAsync().
        /// Validation Details: RegistrationFamilyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The live families of the parish by prefix of the name or code.
        /// Repository Interaction: Calls IRegistrationRepository.SearchFamiliesAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> SearchFamiliesAsync(RegistrationFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.SearchFamiliesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetRegistrationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a waiting registration.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Requests and Member Requests tabs.
        /// Request Flow: RegistrationController.ApproveRegistration() -> RegistrationService.ApproveAsync() -> IRegistrationRepository.ApproveAsync().
        /// Validation Details: RegistrationApproveDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A family registration becomes a family with its members, a member registration a member of the chosen family or, without a family, the
        /// head of a one-person family named after the member (P61), with codes from the counters and no sign-in account (P35: the staff gives portal access on the
        /// member page); the legacy created accounts and mailed random passwords. Maps the refusals with MapDecisionRefusal.
        /// Repository Interaction: Calls IRegistrationRepository.ApproveAsync().
        /// Response Details: Success with "Registration Approved Successfully." and the family id; UnAuthorized; NotFound; Conflict; UnprocessableEntity (a family
        /// not of the parish, or "This Registration Has No Address. Choose A Family For The Member." for a member registration without an address approved without
        /// a family); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The registration and the family of a member.</param>
        /// <returns>ResultArgs with the outcome and the family identifier.</returns>
        public async Task<ResultArgs> ApproveAsync(RegistrationApproveDTO input)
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
                    var saved = await repository.ApproveAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ParishMessages.RegistrationApproved;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapDecisionRefusal((RegistrationSaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideRegistrationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a waiting registration.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Requests and Member Requests tabs.
        /// Request Flow: RegistrationController.RejectRegistration() -> RegistrationService.RejectAsync() -> IRegistrationRepository.RejectAsync().
        /// Validation Details: RegistrationRejectDTOValidator ran before the action (the reason is required); the request must carry a user.
        /// Business Logic: The reason and the decider are stored; nothing is mailed (mail is off, P35).
        /// Repository Interaction: Calls IRegistrationRepository.RejectAsync().
        /// Response Details: Success with "Registration Rejected Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The registration and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectAsync(RegistrationRejectDTO input)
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
                    var saved = await repository.RejectAsync(input);
                    (result.StatusCode, result.StatusMessage) = (RegistrationSaveStatus)saved.Result == RegistrationSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.RegistrationRejected)
                        : MapDecisionRefusal((RegistrationSaveStatus)saved.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideRegistrationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Turns the public registration link of the parish on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable Registration Link switch of New Registrations (owner request 2026-12-11: saved on every toggle, moved from General Settings).
        /// Request Flow: RegistrationController.SetRegistrationLink() -> RegistrationService.SetLinkAsync() -> IRegistrationRepository.SetLinkAsync().
        /// Validation Details: RegistrationLinkDTOValidator ran before the action (the value is required); FeatureAccessFilter checked the Read/Write right on New
        /// Registrations; the request must carry a user.
        /// Business Logic: Only the switch of the token's parish changes; the registration key stays, so the shared address keeps working when it is turned on again.
        /// Repository Interaction: Calls IRegistrationRepository.SetLinkAsync().
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound (the parish is gone or is a mission parish); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The switch value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetLinkAsync(RegistrationLinkDTO input)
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
                    var saved = await repository.SetLinkAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SetRegistrationLinkFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of an approval or a rejection to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapDecisionRefusal(RegistrationSaveStatus status)
        {
            return status switch
            {
                RegistrationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                RegistrationSaveStatus.AlreadyDecided => (ErrorCodes.Conflict, ParishMessages.RegistrationDecided),
                RegistrationSaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.FamilyEmailExists),
                RegistrationSaveStatus.FamilyCodeExists or RegistrationSaveStatus.MemberCodeExists => (ErrorCodes.Conflict, ParishMessages.RegistrationCodeTaken),
                RegistrationSaveStatus.FamilyInactive => (ErrorCodes.Conflict, ParishMessages.FamilyInactive),
                RegistrationSaveStatus.FamilyInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyInvalid),
                RegistrationSaveStatus.AddressMissing => (ErrorCodes.UnprocessableEntity, ParishMessages.RegistrationAddressMissing),
                RegistrationSaveStatus.LookupInvalid or RegistrationSaveStatus.MemberCountInvalid or RegistrationSaveStatus.StateRequired or RegistrationSaveStatus.StateNotInCountry
                    or RegistrationSaveStatus.Closed or RegistrationSaveStatus.Done or RegistrationSaveStatus.NotFamilyHead or RegistrationSaveStatus.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
