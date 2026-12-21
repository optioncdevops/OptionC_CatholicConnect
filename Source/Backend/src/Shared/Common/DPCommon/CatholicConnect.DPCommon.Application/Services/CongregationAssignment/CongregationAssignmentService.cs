namespace CatholicConnect.DPCommon.Application.Services.CongregationAssignment
{
    /// <summary>
    /// Business-logic implementation of ICongregationAssignmentService for the DPCommon library (the assignments of the members of a congregation present in a diocese, RC7).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Assignments tabs of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the diocese and the user come from the token, the type from the calling controller. Kind 2 is Institution (the register, phase IN1, procedure v5): a
    ///   current one adds the institution's staff row in the same transaction (IN25); kind 3 is retired.
    /// </summary>
    public class CongregationAssignmentService(ICongregationAssignmentRepository repository, UserContextData userContext, ILogger<CongregationAssignmentService> logger, ICongregationPortalGuard portalGuard): ICongregationAssignmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments of a presence or of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Assignments tab of Congregation Details or of Member Details (server-side paging, search, sort, kind and status filters).
        /// Request Flow: {Men|Women}CongregationAssignmentController.GetAssignments() -> CongregationAssignmentService.GetListAsync() -> ICongregationAssignmentRepository.GetListAsync().
        /// Validation Details: CongregationAssignmentQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence or member of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationAssignmentRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationAssignmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAssignmentsFailed, query.PresenceId, query.MemberId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Assignment dialog.
        /// Request Flow: {Men|Women}CongregationAssignmentController.GetAssignment() -> CongregationAssignmentService.GetByIdAsync() -> ICongregationAssignmentRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An assignment of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationAssignmentRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the assignment; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs containing the assignment.</returns>
        public async Task<ResultArgs> GetByIdAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var assignment = await repository.GetByIdAsync(type, id);
                    result.StatusCode = assignment is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = assignment is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = assignment;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAssignmentFailed, id, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the targets, the roles and (kind 6) the countries of one kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The kind-driven Place, Role and Country selects of the assignment dialog.
        /// Request Flow: {Men|Women}CongregationAssignmentController.GetTargetOptions() -> CongregationAssignmentService.GetTargetOptionsAsync() -> ICongregationAssignmentRepository.GetTargetOptionsAsync().
        /// Validation Details: CongregationAssignmentTargetQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: At most CongregationLimits.TargetOptionsMaxRows parish institutions or parishes, searched in SQL by prefix.
        /// Repository Interaction: Calls ICongregationAssignmentRepository.GetTargetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, the kind and the search text.</param>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetTargetOptionsAsync(CongregationType type, CongregationAssignmentTargetQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetTargetOptionsAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAssignmentTargetsFailed, query.AssignmentKind, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active job roles of one institution of the diocese for the Job Role select of the assignment dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Role select of kind 2 Institution (IN32: the congregation picks the role from that institution's own list).
        /// Request Flow: {Men|Women}CongregationAssignmentController.GetJobRoleOptions() -> CongregationAssignmentService.GetJobRoleOptionsAsync() -> ICongregationAssignmentRepository.GetJobRoleOptionsAsync().
        /// Validation Details: CongregationAssignmentJobRoleQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: An institution outside the diocese, or a presence of another diocese or type, gives an empty list.
        /// Repository Interaction: Calls ICongregationAssignmentRepository.GetJobRoleOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the job roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the institution.</param>
        /// <returns>ResultArgs containing the job roles.</returns>
        public async Task<ResultArgs> GetJobRoleOptionsAsync(CongregationType type, CongregationAssignmentJobRoleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetJobRoleOptionsAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAssignmentJobRolesFailed, query.InstitutionId, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Assignment dialog.
        /// Request Flow: {Men|Women}CongregationAssignmentController.SaveAssignment() -> CongregationAssignmentService.AddAsync() -> ICongregationAssignmentRepository.AddAsync().
        /// Validation Details: CongregationAssignmentDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Every kind is passed to the procedure (kind 2 Institution: an institution of the register of the diocese with one of its job roles; the procedure
        /// adds the staff row, IN25); a new identifier is Created; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationAssignmentRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationAssignmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Member, input.MemberId))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddAsync(type, input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationAssignmentOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationAssignmentFailed, input.MemberId, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Assignment dialog.
        /// Request Flow: {Men|Women}CongregationAssignmentController.UpdateAssignment() -> CongregationAssignmentService.UpdateAsync() -> ICongregationAssignmentRepository.UpdateAsync().
        /// Validation Details: CongregationAssignmentUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Updated; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationAssignmentRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationAssignmentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Assignment, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var outcome = (CongregationAssignmentOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAssignmentOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationAssignmentFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ends an assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the End Assignment dialog.
        /// Request Flow: {Men|Women}CongregationAssignmentController.EndAssignment() -> CongregationAssignmentService.EndAsync() -> ICongregationAssignmentRepository.EndAsync().
        /// Validation Details: CongregationAssignmentEndDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Ended; an end before the start is BadRequest ("End Date Cannot Be Before Start Date."); an assignment already ended is Conflict; one of
        /// another diocese or type is NotFound.
        /// Repository Interaction: Calls ICongregationAssignmentRepository.EndAsync().
        /// Response Details: Success with "Assignment Ended Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The assignment and its end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndAsync(CongregationType type, CongregationAssignmentEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Assignment, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationAssignmentOutcome)await repository.EndAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        CongregationAssignmentOutcome.Done => (ErrorCodes.Success, DPCommonMessages.AssignmentEnded),
                        CongregationAssignmentOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.EndDateBeforeStart),
                        CongregationAssignmentOutcome.NotFound or CongregationAssignmentOutcome.AlreadyEnded or CongregationAssignmentOutcome.ResidenceExists
                            or CongregationAssignmentOutcome.RoleInvalid or CongregationAssignmentOutcome.TargetInvalid or CongregationAssignmentOutcome.JobRoleInvalid
                            or CongregationAssignmentOutcome.StaffExists => MapRefusal(outcome),
                        _ => MapRefusal(outcome)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.EndCongregationAssignmentFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Assignments tabs (an assignment entered by mistake).
        /// Request Flow: {Men|Women}CongregationAssignmentController.DeleteAssignment() -> CongregationAssignmentService.DeleteAsync() -> ICongregationAssignmentRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An assignment of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationAssignmentRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Assignment, id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationAssignmentOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAssignmentOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationAssignmentFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the assignment procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationAssignmentOutcome outcome)
        {
            return outcome switch
            {
                CongregationAssignmentOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationAssignmentOutcome.TargetInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentPlaceInvalid),
                CongregationAssignmentOutcome.RoleInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentRoleInvalid),
                CongregationAssignmentOutcome.JobRoleInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.AssignmentJobRoleInvalid),
                CongregationAssignmentOutcome.StaffExists => (ErrorCodes.Conflict, DPCommonMessages.AssignmentStaffExists),
                CongregationAssignmentOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.AssignmentDatesInvalid),
                CongregationAssignmentOutcome.AlreadyEnded => (ErrorCodes.Conflict, DPCommonMessages.AssignmentAlreadyEnded),
                CongregationAssignmentOutcome.ResidenceExists => (ErrorCodes.Conflict, DPCommonMessages.ResidenceExists),
                CongregationAssignmentOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
