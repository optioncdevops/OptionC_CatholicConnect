namespace CatholicConnect.Institution.Application.Services.Staff
{
    /// <summary>
    /// Business-logic implementation of IStaffService for the Institution microservice (the Staff page, Institutions phase IN3 item IN3-4).
    /// Service Responsibility:
    /// - Reads and writes the staff of the token's institution through IStaffRepository (Institution.usp_Staff_Manage, script 827), maps every outcome of the procedure to a
    ///   status and a catalog message, and invites a person whose Can Sign In is switched on through the shared IInstitutionInvitationService (822 action 1 with the staff row).
    /// </summary>
    public class StaffService(IStaffRepository repository, IInstitutionInvitationService invitationService, UserContextData userContext, ILogger<StaffService> logger): IStaffService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institution's staff.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff list.
        /// Request Flow: StaffController.GetStaffList() -> StaffService.GetStaffListAsync() -> IStaffRepository.GetStaffListAsync().
        /// Validation Details: StaffQueryDTOValidator ran before the action; the token must carry an account and an institution.
        /// Business Logic: Paging, search, sort and filters in SQL Server.
        /// Repository Interaction: Calls IStaffRepository.GetStaffListAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffListResult.</returns>
        public async Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetStaffListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffReadFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one staff row and the person's role history here.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the details page.
        /// Request Flow: StaffController.GetStaff() -> StaffService.GetStaffAsync() -> IStaffRepository.GetStaffAsync().
        /// Validation Details: The token must carry an account and an institution.
        /// Business Logic: A row of another institution answers NotFound.
        /// Repository Interaction: Calls IStaffRepository.GetStaffAsync().
        /// Response Details: Success with a StaffDetailResult; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>ResultArgs containing a StaffDetailResult.</returns>
        public async Task<ResultArgs> GetStaffAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var staff = await repository.GetStaffAsync(id);
                    result.StatusCode = staff is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = staff is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = staff;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffReadFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Searches the members, pastors or religious of the institution's diocese for the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of Add Staff (the Parish PersonSearch rules over the diocese).
        /// Request Flow: StaffController.GetStaffPeople() -> StaffService.SearchPeopleAsync() -> IStaffRepository.SearchPeopleAsync().
        /// Validation Details: StaffPersonQueryDTOValidator ran before the action.
        /// Business Logic: The diocese is the institution's, never a value of the request.
        /// Repository Interaction: Calls IStaffRepository.SearchPeopleAsync().
        /// Response Details: Success with a PagedResult of StaffPersonResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind of person, the search text and the page.</param>
        /// <returns>ResultArgs containing a PagedResult of StaffPersonResult.</returns>
        public async Task<ResultArgs> SearchPeopleAsync(StaffPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.SearchPeopleAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffReadFailed, userContext.InstitutionId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Add Staff.
        /// Request Flow: StaffController.SaveStaff() -> StaffService.AddStaffAsync() -> IStaffRepository.AddStaffAsync().
        /// Validation Details: StaffDTOValidator ran before the action.
        /// Business Logic: The procedure checks the job role, the picked person, the congregation rule (IN25), duplicates and the one current holder of a Head role (script 927: "This Role Is Already Held By {name}. End Their Role First.").
        /// Repository Interaction: Calls IStaffRepository.AddStaffAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; the refusals of the procedure; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The person and the row's fields.</param>
        /// <returns>ResultArgs containing the new staff id.</returns>
        public async Task<ResultArgs> AddStaffAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddStaffAsync(input);
                    int id = saved.Result;
                    (result.StatusCode, result.StatusMessage) = id > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (StaffOutcome)id switch
                    {
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.Conflict, string.IsNullOrWhiteSpace(saved.HolderName) ? StaffMessages.HeadRoleTakenNoName : string.Format(CultureInfo.InvariantCulture, StaffMessages.HeadRoleTaken, saved.HolderName)),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.UnprocessableEntity, StaffMessages.JobRoleInvalid),
                        StaffOutcome.PersonNotFound => (ErrorCodes.UnprocessableEntity, StaffMessages.PersonNotFound),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.Conflict, StaffMessages.AssignedByCongregation),
                        StaffOutcome.Duplicate => (ErrorCodes.Conflict, StaffMessages.Duplicate),
                        StaffOutcome.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.DateToInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.LastAdmin => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailMissing => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Ended => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.CongregationRow => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AdminOnly => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.NotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = id > 0 ? id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffWriteFailed, 0, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a current staff row; a different job role ends it and starts a new one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Edit Staff.
        /// Request Flow: StaffController.UpdateStaff() -> StaffService.UpdateStaffAsync() -> IStaffRepository.UpdateStaffAsync().
        /// Validation Details: StaffUpdateDTOValidator ran before the action.
        /// Business Logic: A role change keeps the history (IN29); a congregation row is refused (IN25); a role change of an Admin row is the Admin's; a new Head role must have no other current holder (script 927).
        /// Repository Interaction: Calls IStaffRepository.UpdateStaffAsync().
        /// Response Details: Success with "Updated Successfully." and the id of the current row; the refusals of the procedure; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The row and its fields.</param>
        /// <returns>ResultArgs containing the id of the current row.</returns>
        public async Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.UpdateStaffAsync(input);
                    int id = saved.Result;
                    (result.StatusCode, result.StatusMessage) = id > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (StaffOutcome)id switch
                    {
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.Conflict, string.IsNullOrWhiteSpace(saved.HolderName) ? StaffMessages.HeadRoleTakenNoName : string.Format(CultureInfo.InvariantCulture, StaffMessages.HeadRoleTaken, saved.HolderName)),
                        StaffOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffOutcome.CongregationRow => (ErrorCodes.Conflict, StaffMessages.CongregationRow),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.UnprocessableEntity, StaffMessages.JobRoleInvalid),
                        StaffOutcome.Duplicate => (ErrorCodes.Conflict, StaffMessages.Duplicate),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.UnprocessableEntity, StaffMessages.RoleChangeDateInvalid),
                        StaffOutcome.Ended => (ErrorCodes.Conflict, StaffMessages.Ended),
                        StaffOutcome.LastAdmin => (ErrorCodes.Conflict, StaffMessages.LastAdmin),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.UnprocessableEntity, StaffMessages.DateFromFuture),
                        StaffOutcome.EmailLocked => (ErrorCodes.Conflict, StaffMessages.EmailLocked),
                        StaffOutcome.PersonExists => (ErrorCodes.Conflict, StaffMessages.PersonExists),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.DateToInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailMissing => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.PersonNotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = id > 0 ? id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffWriteFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ends a current staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The End action of the Staff list.
        /// Request Flow: StaffController.EndStaff() -> StaffService.EndStaffAsync() -> IStaffRepository.EndStaffAsync().
        /// Validation Details: StaffEndDTOValidator ran before the action.
        /// Business Logic: The login moves to another current row of the person or is switched off; the last Admin is kept.
        /// Repository Interaction: Calls IStaffRepository.EndStaffAsync().
        /// Response Details: Success with "Updated Successfully."; the refusals of the procedure; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The row and its last day.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndStaffAsync(StaffEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int outcome = await repository.EndStaffAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (StaffOutcome)outcome switch
                    {
                        StaffOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffOutcome.CongregationRow => (ErrorCodes.Conflict, StaffMessages.CongregationRow),
                        StaffOutcome.Ended => (ErrorCodes.Conflict, StaffMessages.Ended),
                        StaffOutcome.LastAdmin => (ErrorCodes.Conflict, StaffMessages.LastAdmin),
                        StaffOutcome.DateToInvalid => (ErrorCodes.UnprocessableEntity, StaffMessages.DateToBeforeDateFrom),
                        StaffOutcome.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailMissing => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Duplicate => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.PersonNotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffWriteFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches Can Sign In of a staff row on (account and invitation) or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Can Sign In switch of the Staff list (IN10, IN15).
        /// Request Flow: StaffController.SetStaffSignIn() -> StaffService.SetStaffSignInAsync() -> IStaffRepository.PrepareSignInAsync() + IInstitutionInvitationService.InviteStaffAsync(), or IStaffRepository.RevokeSignInAsync().
        /// Validation Details: StaffSignInDTOValidator ran before the action; only the Institution Admin (the role FeatureAccessFilter re-read from the database; checked again in SQL Server).
        /// Business Logic: On: the procedure readies the row (e-mail from the picked person), then the invitation creates or reuses the account (IN19) and mails the link; a person
        /// already signed in here is only linked. Off: the person's login here goes (the last Admin is kept).
        /// Repository Interaction: Calls IStaffRepository.PrepareSignInAsync() / RevokeSignInAsync() and IInstitutionInvitationService.InviteStaffAsync().
        /// Response Details: Success with "Sign In Access Given. The Invitation Has Been Sent.", "This Person Can Already Sign In." or "Sign In Access Removed."; Conflict when
        /// nothing could be invited; Forbidden; the refusals of the procedure; UnAuthorized; InternalServerError (logged, also when the invitation failed).
        /// </remarks>
        /// <param name="input">The row and the switch.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetStaffSignInAsync(StaffSignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)InstitutionPortalRole.Admin)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = StaffMessages.AdminOnly;
                }
                else if (!input.CanSignIn)
                {
                    int outcome = await repository.RevokeSignInAsync(input.Id);
                    AppLogger.LogInformation(logger, null, StaffLogMessages.SignInChanged, userContext.UserId, input.Id, false, outcome);
                    (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, StaffMessages.SignInRemoved) : (StaffOutcome)outcome switch
                    {
                        StaffOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffOutcome.LastAdmin => (ErrorCodes.Conflict, StaffMessages.LastAdmin),
                        StaffOutcome.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.DateToInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailMissing => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Ended => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Duplicate => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.PersonNotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.CongregationRow => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                }
                else
                {
                    int staffId = await repository.PrepareSignInAsync(input.Id);
                    var invitation = staffId > 0 ? await invitationService.InviteStaffAsync(userContext.InstitutionId, staffId) : InstitutionInvitationOutcome.NothingToInvite;
                    AppLogger.LogInformation(logger, null, StaffLogMessages.SignInChanged, userContext.UserId, input.Id, true, staffId > 0 ? (int)invitation : staffId);
                    (result.StatusCode, result.StatusMessage) = staffId <= 0 ? (StaffOutcome)staffId switch
                    {
                        StaffOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffOutcome.Ended => (ErrorCodes.Conflict, StaffMessages.Ended),
                        StaffOutcome.EmailMissing => (ErrorCodes.UnprocessableEntity, StaffMessages.EmailMissing),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.Success, StaffMessages.AlreadySignedIn),
                        StaffOutcome.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.DateToInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.LastAdmin => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Duplicate => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.PersonNotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.CongregationRow => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    }
                        : invitation is InstitutionInvitationOutcome.Invited or InstitutionInvitationOutcome.AccessGranted ? (ErrorCodes.Success, StaffMessages.SignInGiven)
                        : invitation == InstitutionInvitationOutcome.NothingToInvite ? (ErrorCodes.Conflict, StaffMessages.SignInNotGiven)
                        : (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffWriteFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Marks or unmarks a staff row as Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Make Admin / Remove Admin action of the Staff list (IN9).
        /// Request Flow: StaffController.SetStaffAdmin() -> StaffService.SetStaffAdminAsync() -> IStaffRepository.SetAdminAsync().
        /// Validation Details: StaffAdminDTOValidator ran before the action; only the Institution Admin (checked again in SQL Server).
        /// Business Logic: The login's portal role follows the flag; at least one active Admin remains.
        /// Repository Interaction: Calls IStaffRepository.SetAdminAsync().
        /// Response Details: Success with "Updated Successfully."; Forbidden; the refusals of the procedure; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The row and the flag.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetStaffAdminAsync(StaffAdminDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.PortalRole != (int)InstitutionPortalRole.Admin)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = StaffMessages.AdminOnly;
                }
                else
                {
                    int outcome = await repository.SetAdminAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (StaffOutcome)outcome switch
                    {
                        StaffOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffOutcome.Ended => (ErrorCodes.Conflict, StaffMessages.Ended),
                        StaffOutcome.LastAdmin => (ErrorCodes.Conflict, StaffMessages.LastAdmin),
                        StaffOutcome.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.DateToInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailMissing => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Duplicate => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.PersonNotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.CongregationRow => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffWriteFailed, input.Id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff row entered by mistake.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Staff list.
        /// Request Flow: StaffController.DeleteStaff() -> StaffService.DeleteStaffAsync() -> IStaffRepository.DeleteStaffAsync().
        /// Validation Details: StaffIdDTOValidator ran before the action.
        /// Business Logic: As ending: the login moves or goes; a congregation row is refused; the last Admin is kept.
        /// Repository Interaction: Calls IStaffRepository.DeleteStaffAsync().
        /// Response Details: Success with "Deleted Successfully."; the refusals of the procedure; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteStaffAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int outcome = await repository.DeleteStaffAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (StaffOutcome)outcome switch
                    {
                        StaffOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        StaffOutcome.AdminOnly => (ErrorCodes.Forbidden, StaffMessages.AdminOnly),
                        StaffOutcome.CongregationRow => (ErrorCodes.Conflict, StaffMessages.CongregationRow),
                        StaffOutcome.LastAdmin => (ErrorCodes.Conflict, StaffMessages.LastAdmin),
                        StaffOutcome.PersonExists => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailLocked => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateFuture => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AlreadySignedIn => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.DateToInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.EmailMissing => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Ended => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.RoleChangeDateInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.Duplicate => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.AssignedByCongregation => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.PersonNotFound => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.JobRoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        StaffOutcome.HeadRoleTaken => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StaffLogMessages.StaffWriteFailed, id, userContext.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
