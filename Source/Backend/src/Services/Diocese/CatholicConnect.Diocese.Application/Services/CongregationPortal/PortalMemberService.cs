namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalMemberService for the Diocese microservice (Congregation portal, RC7): the members, the religious person the portal owns (RC18) and
    /// the transfer between dioceses.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the members; the scope is the token's (the repository reads it from UserContextData); a Local Superior reaches the current residents of the house.
    /// </summary>
    public class PortalMemberService(IPortalMemberRepository repository, UserContextData userContext, ILogger<PortalMemberService> logger): IPortalMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members page of the portal.
        /// Request Flow: PortalMemberController.GetMembers() -> PortalMemberService.GetMemberListAsync() -> IPortalMemberRepository.GetListAsync().
        /// Validation Details: PortalMemberQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A Local Superior sees the current residents of the house (the procedure).
        /// Repository Interaction: Calls IPortalMemberRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMemberListAsync(PortalMemberQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetMemberListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one member with the religious person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Details page and the member form.
        /// Request Flow: PortalMemberController.GetMember() -> PortalMemberService.GetMemberByIdAsync() -> IPortalMemberRepository.GetByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A member outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPortalMemberRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        public async Task<ResultArgs> GetMemberByIdAsync(int id)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalItemFailed, nameof(GetMemberByIdAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the moves of a member between dioceses, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The transfer history of the Member Details page.
        /// Request Flow: PortalMemberController.GetTransferHistory() -> PortalMemberService.GetTransferHistoryAsync() -> IPortalMemberRepository.GetTransferHistoryAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A member outside the scope gives an empty list.
        /// Repository Interaction: Calls IPortalMemberRepository.GetTransferHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the moves.</returns>
        public async Task<ResultArgs> GetTransferHistoryAsync(int memberId)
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
                    result.ResultData = await repository.GetTransferHistoryAsync(memberId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetTransferHistoryAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates the religious person in the presence's diocese and the membership (RC18).
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Member form (a Provincial).
        /// Request Flow: PortalMemberController.SaveMember() -> PortalMemberService.AddMemberAsync() -> IPortalMemberRepository.AddAsync().
        /// Validation Details: PortalMemberDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A presence outside the scope answers NotFound; the kind, the e-mail, the diocese and the membership dates are checked by the procedure.
        /// Repository Interaction: Calls IPortalMemberRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new member id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>ResultArgs with the new member id.</returns>
        public async Task<ResultArgs> AddMemberAsync(PortalMemberDTO input)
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
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((PortalMemberOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(AddMemberAsync), input.PresenceId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Member form (a Local Superior: the current residents).
        /// Request Flow: PortalMemberController.UpdateMember() -> PortalMemberService.UpdateMemberAsync() -> IPortalMemberRepository.UpdateAsync().
        /// Validation Details: PortalMemberUpdateDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A member outside the scope answers NotFound; a pastor member keeps the person record.
        /// Repository Interaction: Calls IPortalMemberRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMemberAsync(PortalMemberUpdateDTO input)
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
                    var outcome = (PortalMemberOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == PortalMemberOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(UpdateMemberAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Moves a member to the congregation's presence in another diocese (RC18).
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer dialog (a Provincial).
        /// Request Flow: PortalMemberController.TransferMember() -> PortalMemberService.TransferMemberAsync() -> IPortalMemberRepository.TransferAsync().
        /// Validation Details: PortalMemberTransferDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The person row and the membership move, the old diocese's open assignments end, a history row is written (one transaction in the procedure).
        /// Repository Interaction: Calls IPortalMemberRepository.TransferAsync().
        /// Response Details: Success with "Transferred Successfully."; NotFound; UnprocessableEntity or Conflict with the reason; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> TransferMemberAsync(PortalMemberTransferDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (PortalTransferOutcome)await repository.TransferAsync(input) switch
                    {
                        PortalTransferOutcome.Done => (ErrorCodes.Success, CongregationPortalMessages.TransferredSuccessfully),
                        PortalTransferOutcome.TargetInvalid => (ErrorCodes.UnprocessableEntity, CongregationPortalMessages.TransferDioceseInvalid),
                        PortalTransferOutcome.PastorNotMovable => (ErrorCodes.UnprocessableEntity, CongregationPortalMessages.TransferPastorNotMovable),
                        PortalTransferOutcome.DateRequired => (ErrorCodes.BadRequest, CongregationPortalMessages.TransferDateRequired),
                        PortalTransferOutcome.SamePresence => (ErrorCodes.Conflict, CongregationPortalMessages.TransferSamePresence),
                        PortalTransferOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(TransferMemberAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Members page (a Provincial).
        /// Request Flow: PortalMemberController.DeleteMember() -> PortalMemberService.DeleteMemberAsync() -> IPortalMemberRepository.DeleteAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: The Diocese unlink: the open assignments end; the person row stays.
        /// Repository Interaction: Calls IPortalMemberRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMemberAsync(int id)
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
                    var outcome = (CongregationMemberOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationMemberOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : CongregationMemberService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(DeleteMemberAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refusal of the member insert or update (PortalMemberOutcome) to the status code and the catalog message the portal shows.
        /// </summary>
        /// <param name="outcome">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(PortalMemberOutcome outcome)
        {
            return outcome switch
            {
                PortalMemberOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                PortalMemberOutcome.KindInvalid => (ErrorCodes.UnprocessableEntity, CongregationPortalMessages.MemberKindInvalid),
                PortalMemberOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.MemberDatesInvalid),
                PortalMemberOutcome.DioceseIncomplete => (ErrorCodes.UnprocessableEntity, CongregationPortalMessages.DioceseIncomplete),
                PortalMemberOutcome.EmailInvalid => (ErrorCodes.Conflict, CongregationPortalMessages.MemberEmailUsed),
                PortalMemberOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
