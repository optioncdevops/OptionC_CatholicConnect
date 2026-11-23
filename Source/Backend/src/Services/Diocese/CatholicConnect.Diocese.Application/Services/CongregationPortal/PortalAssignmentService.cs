namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalAssignmentService for the Diocese microservice (Congregation portal, RC7): the assignments, with the approval of decision RC19.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the assignments; the scope is the token's; the refusals of the Diocese assignment procedure are mapped by CongregationAssignmentService.MapRefusal (DPCommon).
    /// </summary>
    public class PortalAssignmentService(IPortalAssignmentRepository repository, UserContextData userContext, ILogger<PortalAssignmentService> logger): IPortalAssignmentService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the assignments in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments page and the tab of Member Details.
        /// Request Flow: PortalAssignmentController.GetAssignments() -> PortalAssignmentService.GetAssignmentListAsync() -> IPortalAssignmentRepository.GetListAsync().
        /// Validation Details: PortalAssignmentQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Each row carries its approval; a Local Superior reads the current residents' assignments.
        /// Repository Interaction: Calls IPortalAssignmentRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAssignmentListAsync(PortalAssignmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetAssignmentListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one assignment in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Assignment dialog.
        /// Request Flow: PortalAssignmentController.GetAssignment() -> PortalAssignmentService.GetAssignmentByIdAsync() -> IPortalAssignmentRepository.GetByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: An assignment outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPortalAssignmentRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs containing the assignment.</returns>
        public async Task<ResultArgs> GetAssignmentByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var found = await repository.GetByIdAsync(id);
                    result.StatusCode = found is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = found is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = found;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalItemFailed, nameof(GetAssignmentByIdAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the targets, roles and countries of a kind for a presence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the assignment dialog.
        /// Request Flow: PortalAssignmentController.GetTargetOptions() -> PortalAssignmentService.GetTargetOptionsAsync() -> IPortalAssignmentRepository.GetTargetOptionsAsync().
        /// Validation Details: CongregationAssignmentTargetQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Empty lists outside the scope.
        /// Repository Interaction: Calls IPortalAssignmentRepository.GetTargetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The presence, the kind and the name prefix.</param>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetTargetOptionsAsync(CongregationAssignmentTargetQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetTargetOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetTargetOptionsAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an assignment to a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Assignment dialog (a Provincial).
        /// Request Flow: PortalAssignmentController.SaveAssignment() -> PortalAssignmentService.AddAssignmentAsync() -> IPortalAssignmentRepository.AddAsync().
        /// Validation Details: CongregationAssignmentDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese rules; an assignment of kind 3, 4 or 5 starts Pending and the answer says the diocese will review it (RC19).
        /// Repository Interaction: Calls IPortalAssignmentRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." (or "Saved Successfully. The Diocese Will Review It.") and the new id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member and the assignment fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> AddAssignmentAsync(CongregationAssignmentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    bool needsApproval = input.AssignmentKind is (byte)CongregationAssignmentKind.ParishInstitution or (byte)CongregationAssignmentKind.ParishMinistry or (byte)CongregationAssignmentKind.DiocesanInstitutionOrOffice;
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, needsApproval ? CongregationPortalMessages.SavedPendingApproval : ErrorMessages.SavedSuccessfully) : CongregationAssignmentService.MapRefusal((CongregationAssignmentOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(AddAssignmentAsync), input.MemberId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an assignment in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Assignment dialog (a Provincial).
        /// Request Flow: PortalAssignmentController.UpdateAssignment() -> PortalAssignmentService.UpdateAssignmentAsync() -> IPortalAssignmentRepository.UpdateAsync().
        /// Validation Details: CongregationAssignmentUpdateDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese rules; a material change of a kind 3 to 5 assignment sets it back to Pending (the procedure).
        /// Repository Interaction: Calls IPortalAssignmentRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The assignment and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAssignmentAsync(CongregationAssignmentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationAssignmentOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAssignmentOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : CongregationAssignmentService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(UpdateAssignmentAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Ends an assignment in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Assignment dialog (a Provincial).
        /// Request Flow: PortalAssignmentController.EndAssignment() -> PortalAssignmentService.EndAssignmentAsync() -> IPortalAssignmentRepository.EndAsync().
        /// Validation Details: CongregationAssignmentEndDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese rules (the end not before the start, not ended twice).
        /// Repository Interaction: Calls IPortalAssignmentRepository.EndAsync().
        /// Response Details: Success with "Assignment Ended Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The assignment and the end date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EndAssignmentAsync(CongregationAssignmentEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationAssignmentOutcome)await repository.EndAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAssignmentOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.AssignmentEnded)
                        : outcome == CongregationAssignmentOutcome.DatesInvalid ? (ErrorCodes.BadRequest, DPCommonMessages.EndDateBeforeStart) : CongregationAssignmentService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(EndAssignmentAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an assignment in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the assignment rows (a Provincial).
        /// Request Flow: PortalAssignmentController.DeleteAssignment() -> PortalAssignmentService.DeleteAssignmentAsync() -> IPortalAssignmentRepository.DeleteAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: An assignment outside the scope answers NotFound.
        /// Repository Interaction: Calls IPortalAssignmentRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The assignment identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAssignmentAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationAssignmentOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAssignmentOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : CongregationAssignmentService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(DeleteAssignmentAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
