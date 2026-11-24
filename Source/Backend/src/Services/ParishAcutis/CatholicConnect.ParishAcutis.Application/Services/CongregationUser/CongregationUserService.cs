namespace CatholicConnect.ParishAcutis.Application.Services.CongregationUser
{
    /// <summary>
    /// Business-logic implementation of ICongregationUserService for the ParishAcutis microservice (the Users tab of the congregation form, Religious Congregations RC6).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Users tab, maps the procedure outcomes to the catalog messages and logs failures; the creator and updater are the signed-in Acutis user.
    /// </summary>
    public class CongregationUserService(ICongregationUserRepository repository, UserContextData userContext, ILogger<CongregationUserService> logger): ICongregationUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the portal accounts of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users tab of the Acutis congregation form.
        /// Request Flow: CongregationUserController.GetUsers() -> CongregationUserService.GetUserListAsync() -> ICongregationUserRepository.GetUserListAsync().
        /// Validation Details: CongregationUserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICongregationUserRepository.GetUserListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The congregation, paging, search, sort, role and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetUserListAsync(CongregationUserQueryDTO query)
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
                    result.ResultData = await repository.GetUserListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationUserLogMessages.GetUsersFailed, query.CongregationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a Provincial of a congregation or province.
        /// </summary>
        /// <remarks>
        /// Purpose: The onboarding of a congregation or a province (decision RC15: Acutis creates the first Provincial).
        /// Request Flow: CongregationUserController.SaveUser() -> CongregationUserService.AddUserAsync() -> ICongregationUserRepository.AddUserAsync().
        /// Validation Details: CongregationUserDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Created with the new id and "Saved Successfully.", NotFound for an unknown congregation, Conflict for a used e-mail,
        /// UnprocessableEntity for a missing or foreign province.
        /// Repository Interaction: Calls ICongregationUserRepository.AddUserAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The congregation, names, e-mail, province and password.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> AddUserAsync(CongregationUserDTO input)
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
                    int saved = await repository.AddUserAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (CongregationUserOutcome)saved switch
                    {
                        CongregationUserOutcome.CongregationNotFound => (ErrorCodes.NotFound, ParishAcutisMessages.CongregationNotFound),
                        CongregationUserOutcome.EmailExists => (ErrorCodes.Conflict, CongregationUserMessages.EmailExists),
                        CongregationUserOutcome.ProvinceInvalid => (ErrorCodes.UnprocessableEntity, CongregationUserMessages.ProvinceInvalid),
                        CongregationUserOutcome.HouseInvalid or CongregationUserOutcome.NotFound or CongregationUserOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationUserLogMessages.SaveUserFailed, input.CongregationId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of the Users tab.
        /// Request Flow: CongregationUserController.UpdateUser() -> CongregationUserService.UpdateUserAsync() -> ICongregationUserRepository.UpdateUserAsync().
        /// Validation Details: CongregationUserUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the outcome: Success with "Updated Successfully.", NotFound (an account of another congregation), Conflict for a used e-mail,
        /// UnprocessableEntity for a missing or foreign province of a Provincial.
        /// Repository Interaction: Calls ICongregationUserRepository.UpdateUserAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateUserAsync(CongregationUserUpdateDTO input)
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
                    int saved = await repository.UpdateUserAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CongregationUserOutcome)saved switch
                    {
                        CongregationUserOutcome.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CongregationUserOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationUserOutcome.EmailExists => (ErrorCodes.Conflict, CongregationUserMessages.EmailExists),
                        CongregationUserOutcome.ProvinceInvalid => (ErrorCodes.UnprocessableEntity, CongregationUserMessages.ProvinceInvalid),
                        CongregationUserOutcome.HouseInvalid or CongregationUserOutcome.CongregationNotFound => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationUserLogMessages.UpdateUserFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deactivates a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Deactivate action of the Users tab.
        /// Request Flow: CongregationUserController.DeactivateUser() -> CongregationUserService.DeactivateUserAsync() -> ICongregationUserRepository.DeactivateUserAsync().
        /// Validation Details: CongregationUserKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "User Deactivated Successfully."; NotFound for an account of another congregation.
        /// Repository Interaction: Calls ICongregationUserRepository.DeactivateUserAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account and its congregation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeactivateUserAsync(CongregationUserKeyDTO input)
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
                    int done = await repository.DeactivateUserAsync(input);
                    result.StatusCode = done > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done > 0 ? CongregationUserMessages.UserDeactivated : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationUserLogMessages.DeactivateUserFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets a new password of a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password action of the Users tab.
        /// Request Flow: CongregationUserController.ResetUserPassword() -> CongregationUserService.ResetUserPasswordAsync() -> ICongregationUserRepository.ResetUserPasswordAsync().
        /// Validation Details: CongregationUserPasswordDTOValidator ran before the action (the password rules, typed twice); the request must carry a user.
        /// Business Logic: Success with "Password Reset Successfully."; NotFound for an account of another congregation.
        /// Repository Interaction: Calls ICongregationUserRepository.ResetUserPasswordAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account, its congregation and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ResetUserPasswordAsync(CongregationUserPasswordDTO input)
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
                    int done = await repository.ResetUserPasswordAsync(input);
                    result.StatusCode = done > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done > 0 ? ParishAcutisMessages.PasswordResetSuccessful : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationUserLogMessages.ResetUserPasswordFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
