namespace CatholicConnect.ParishAcutis.Application.Services.UserRight
{
    /// <summary>
    /// Business-logic implementation of IUserRightService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the User Rights screen, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the
    ///   creator and updater are the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class UserRightService(IUserRightRepository repository, UserContextData userContext, ILogger<UserRightService> logger): IUserRightService
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles of a portal that the screen can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: UserRightController.GetRightRoles() -> UserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync().
        /// Validation Details: UserRightPortalDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A bounded list returned whole.
        /// Repository Interaction: Calls IUserRightRepository.GetRightRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal and, for the Diocese portal, the diocese.</param>
        /// <returns>ResultArgs containing the roles.</returns>
        public async Task<ResultArgs> GetRightRoleListAsync(UserRightPortalDTO query)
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
                    result.ResultData = await repository.GetRightRoleListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetRightRolesFailed, query.PortalId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the dioceses for the diocese selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Diocese select of the Diocese portal.
        /// Request Flow: UserRightController.GetRightDioceses() -> UserRightService.GetRightDioceseListAsync() -> IUserRightRepository.GetRightDioceseListAsync().
        /// Validation Details: UserRightDioceseQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging and the search on as given (the validator owns the limits).
        /// Repository Interaction: Calls IUserRightRepository.GetRightDioceseListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRightDioceseListAsync(UserRightDioceseQueryDTO query)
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
                    result.ResultData = await repository.GetRightDioceseListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetRightDiocesesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the feature tree of a portal with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: UserRightController.GetRights() -> UserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync().
        /// Validation Details: UserRightScopeDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role that does not belong to the portal, or a diocese that is not valid, answers UnprocessableEntity; a feature with no stored right is shown as Deny;
        /// for all dioceses or all parishes (ApplyToAll) the answer carries no diocese or parish and a feature whose access differs between them has a null access.
        /// Repository Interaction: Calls IUserRightRepository.GetRightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the tree; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal, the diocese and the role.</param>
        /// <returns>ResultArgs containing the tree.</returns>
        public async Task<ResultArgs> GetRightsAsync(UserRightScopeDTO query)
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
                    var read = await repository.GetRightsAsync(query);
                    (result.StatusCode, result.StatusMessage) = (UserRightStatus)read.Result switch
                    {
                        UserRightStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                        UserRightStatus.InvalidDiocese => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightDioceseInvalid),
                        UserRightStatus.InvalidParish => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightParishInvalid),
                        UserRightStatus.InvalidRole => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightRoleInvalid),
                        UserRightStatus.InvalidFeature or UserRightStatus.InvalidAccess or UserRightStatus.OwnAccess or UserRightStatus.AdminFloor or UserRightStatus.ParishAdminFloor => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = read.Result == (int)UserRightStatus.Done
                        ? new UserRightsResult { PortalId = query.PortalId, RoleId = query.RoleId, RoleName = read.RoleName ?? string.Empty, DioceseId = query.PortalId == (int)UserRightPortal.Diocese && !query.ApplyToAll ? query.DioceseId : null, DioceseName = read.DioceseName, ParishId = query.PortalId == (int)UserRightPortal.Parish && !query.ApplyToAll ? query.ParishId : null, ParishName = read.ParishName, ApplyToAll = query.ApplyToAll, Features = read.Features }
                        : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetRightsFailed, query.RoleId, query.PortalId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the main parishes for the parish selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Parish select of the Parish portal.
        /// Request Flow: UserRightController.GetRightParishes() -> UserRightService.GetRightParishListAsync() -> IUserRightRepository.GetRightParishListAsync().
        /// Validation Details: UserRightParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, the search and the diocese filter on as given (the validator owns the limits).
        /// Repository Interaction: Calls IUserRightRepository.GetRightParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and diocese values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRightParishListAsync(UserRightParishQueryDTO query)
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
                    result.ResultData = await repository.GetRightParishListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetRightParishesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: UserRightController.SaveRights() -> UserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync().
        /// Validation Details: UserRightDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully." and the number of rights changed, UnprocessableEntity for a role, diocese, feature or access right
        /// that is not valid, Conflict when the save would take away the signed-in user's own User Rights access or lower the Acutis Admin role. With ApplyToAll the procedure writes
        /// the rights of every diocese (and the template of a new diocese) or the default of every parish (removing the parishes' own rows of the saved features).
        /// Repository Interaction: Calls IUserRightRepository.SaveRightsAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The scope and the rights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRightsAsync(UserRightDTO input)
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
                    var saved = await repository.SaveRightsAsync(input);
                    (result.StatusCode, result.StatusMessage) = (UserRightStatus)saved.Result switch
                    {
                        UserRightStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        UserRightStatus.InvalidRole => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightRoleInvalid),
                        UserRightStatus.InvalidDiocese => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightDioceseInvalid),
                        UserRightStatus.InvalidParish => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightParishInvalid),
                        UserRightStatus.InvalidFeature => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightFeatureInvalid),
                        UserRightStatus.InvalidAccess => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RightAccessInvalid),
                        UserRightStatus.OwnAccess => (ErrorCodes.Conflict, ParishAcutisMessages.RightOwnAccess),
                        UserRightStatus.AdminFloor => (ErrorCodes.Conflict, ParishAcutisMessages.RightAdminFloor),
                        UserRightStatus.ParishAdminFloor => (ErrorCodes.Conflict, ParishAcutisMessages.RightParishAdminFloor),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)UserRightStatus.Done ? saved.Changed : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.SaveRightsFailed, input.RoleId, input.PortalId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
