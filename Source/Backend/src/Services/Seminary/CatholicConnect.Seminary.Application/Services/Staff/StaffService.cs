namespace CatholicConnect.Seminary.Application.Services.Staff
{
    /// <summary>
    /// Business-logic implementation of IStaffService for the Seminary microservice (Administration > Staff And Rights).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes to catalog messages with explicit status codes and logs failures (never a password).
    /// </summary>
    public class StaffService(IStaffRepository repository, UserContextData userContext, ILogger<StaffService> logger): IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list.
        /// Request Flow: StaffController.GetStaffList() -> StaffService.GetListAsync() -> IStaffRepository.GetListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStaffRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetListAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Staff form.
        /// Request Flow: StaffController.GetStaff() -> StaffService.GetByIdAsync() -> IStaffRepository.GetByIdAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Another seminary's staff member answers NotFound.
        /// Repository Interaction: Calls IStaffRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the staff member; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>ResultArgs containing a StaffResult.</returns>
        public async Task<ResultArgs> GetByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var staff = await repository.GetByIdAsync(id);
                result.StatusCode = staff is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = staff is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = staff;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetByIdAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the User Rights matrix of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Staff And Rights > User Rights.
        /// Request Flow: StaffController.GetUserRights() -> StaffService.GetRightsAsync() -> IStaffRepository.GetRightsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IStaffRepository.GetRightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the rows.</returns>
        public async Task<ResultArgs> GetRightsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetRightsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetRightsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff.
        /// Request Flow: StaffController.SaveStaff() -> StaffService.AddAsync() -> IStaffRepository.AddAsync().
        /// Validation Details: StaffDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -1 answers Conflict "This Person Is Already A Staff Member Of This Seminary.", -2 UnprocessableEntity (a new account needs a password); a positive value is
        /// the new id.
        /// Repository Interaction: Calls IStaffRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        public async Task<ResultArgs> AddAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.AddAsync(input);
                switch (outcome)
                {
                    case SetupLimits.ResultDuplicate:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = SeminaryMessages.StaffExists;
                        break;
                    case SetupLimits.ResultPasswordRequired:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffPasswordRequired;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Created : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.SaveFailed;
                        result.ResultData = outcome > 0 ? outcome : null;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(AddAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff.
        /// Request Flow: StaffController.UpdateStaff() -> StaffService.UpdateAsync() -> IStaffRepository.UpdateAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -3 answers UnprocessableEntity "You Cannot Remove Your Own Administration Group.", -4 UnprocessableEntity (the Administrator keeps full permissions),
        /// -6 NotFound; 1 is the update.
        /// Repository Interaction: Calls IStaffRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.UpdateAsync(input);
                switch (outcome)
                {
                    case SetupLimits.ResultOwnGroup:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffOwnGroup;
                        break;
                    case SetupLimits.ResultAdministratorProtected:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffAdministratorProtected;
                        break;
                    case SetupLimits.ResultNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(UpdateAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ends the access of a staff member today.
        /// </summary>
        /// <remarks>
        /// Purpose: End Access.
        /// Request Flow: StaffController.EndStaffAccess() -> StaffService.EndAccessAsync() -> IStaffRepository.EndAccessAsync().
        /// Validation Details: StaffIdDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -4 answers UnprocessableEntity (the Administrator), -5 UnprocessableEntity "You Cannot End Your Own Access.", -6 NotFound; 1 ends the access.
        /// Repository Interaction: Calls IStaffRepository.EndAccessAsync().
        /// Response Details: Success with "Access Ended Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndAccessAsync(StaffIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.EndAccessAsync(input.Id);
                switch (outcome)
                {
                    case SetupLimits.ResultAdministratorProtected:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffAdministratorProtected;
                        break;
                    case SetupLimits.ResultOwnAccess:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StaffOwnAccess;
                        break;
                    case SetupLimits.ResultNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? SeminaryMessages.AccessEnded : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(EndAccessAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the User Rights matrix.
        /// </summary>
        /// <remarks>
        /// Purpose: User Rights > Save (applies at the next sign-in).
        /// Request Flow: StaffController.SaveUserRights() -> StaffService.SaveRightsAsync() -> IStaffRepository.SaveRightsAsync().
        /// Validation Details: UserRightsDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: The rows of other seminaries and the Administrator's row are skipped in SQL Server.
        /// Repository Interaction: Calls IStaffRepository.SaveRightsAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRightsAsync(UserRightsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                await repository.SaveRightsAsync(input);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.SavedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SaveRightsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the password of a staff member's account.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Password (the Admin types it and tells the person).
        /// Request Flow: StaffController.SetStaffPassword() -> StaffService.SetPasswordAsync() -> IStaffRepository.SetPasswordAsync().
        /// Validation Details: StaffPasswordDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; 1 is the change. The password is never logged.
        /// Repository Interaction: Calls IStaffRepository.SetPasswordAsync().
        /// Response Details: Success with "Updated Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The staff member and the password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetPasswordAsync(StaffPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SetPasswordAsync(input);
                result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SetPasswordAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
