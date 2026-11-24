namespace CatholicConnect.Congregation.Application.Services.Member
{
    /// <summary>
    /// Business-logic implementation of IMemberService for the Congregation microservice (Congregation portal, RC7): the members, the religious person the portal owns (RC18) and
    /// the transfer between dioceses.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the members; the scope is the token's (the repository reads it from UserContextData); a Local Superior reaches the current residents of the house.
    /// </summary>
    public class MemberService(IMemberRepository repository, UserContextData userContext, ILogger<MemberService> logger): IMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members page of the portal.
        /// Request Flow: MemberController.GetMembers() -> MemberService.GetMemberListAsync() -> IMemberRepository.GetListAsync().
        /// Validation Details: MemberQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A Local Superior sees the current residents of the house (the procedure).
        /// Repository Interaction: Calls IMemberRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMemberListAsync(MemberQueryDTO query)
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalListFailed, nameof(GetMemberListAsync), userContext.UserId);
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
        /// Request Flow: MemberController.GetMember() -> MemberService.GetMemberByIdAsync() -> IMemberRepository.GetByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A member outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IMemberRepository.GetByIdAsync().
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalItemFailed, nameof(GetMemberByIdAsync), id, userContext.UserId);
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
        /// Request Flow: MemberController.GetTransferHistory() -> MemberService.GetTransferHistoryAsync() -> IMemberRepository.GetTransferHistoryAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A member outside the scope gives an empty list.
        /// Repository Interaction: Calls IMemberRepository.GetTransferHistoryAsync().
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.GetPortalListFailed, nameof(GetTransferHistoryAsync), userContext.UserId);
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
        /// Request Flow: MemberController.SaveMember() -> MemberService.AddMemberAsync() -> IMemberRepository.AddAsync().
        /// Validation Details: MemberDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A presence outside the scope answers NotFound; the kind, the e-mail, the diocese and the membership dates are checked by the procedure.
        /// Repository Interaction: Calls IMemberRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new member id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>ResultArgs with the new member id.</returns>
        public async Task<ResultArgs> AddMemberAsync(MemberDTO input)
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
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((MemberOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(AddMemberAsync), input.PresenceId, userContext.UserId);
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
        /// Request Flow: MemberController.UpdateMember() -> MemberService.UpdateMemberAsync() -> IMemberRepository.UpdateAsync().
        /// Validation Details: MemberUpdateDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A member outside the scope answers NotFound; a pastor member keeps the person record.
        /// Repository Interaction: Calls IMemberRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMemberAsync(MemberUpdateDTO input)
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
                    var outcome = (MemberOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == MemberOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(UpdateMemberAsync), input.Id, userContext.UserId);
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
        /// Request Flow: MemberController.TransferMember() -> MemberService.TransferMemberAsync() -> IMemberRepository.TransferAsync().
        /// Validation Details: MemberTransferDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The person row and the membership move, the old diocese's open assignments end, a history row is written (one transaction in the procedure).
        /// Repository Interaction: Calls IMemberRepository.TransferAsync().
        /// Response Details: Success with "Transferred Successfully."; NotFound; UnprocessableEntity or Conflict with the reason; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> TransferMemberAsync(MemberTransferDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (TransferOutcome)await repository.TransferAsync(input) switch
                    {
                        TransferOutcome.Done => (ErrorCodes.Success, CongregationMessages.TransferredSuccessfully),
                        TransferOutcome.TargetInvalid => (ErrorCodes.UnprocessableEntity, CongregationMessages.TransferDioceseInvalid),
                        TransferOutcome.PastorNotMovable => (ErrorCodes.UnprocessableEntity, CongregationMessages.TransferPastorNotMovable),
                        TransferOutcome.DateRequired => (ErrorCodes.BadRequest, CongregationMessages.TransferDateRequired),
                        TransferOutcome.SamePresence => (ErrorCodes.Conflict, CongregationMessages.TransferSamePresence),
                        TransferOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        _ => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(TransferMemberAsync), input.Id, userContext.UserId);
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
        /// Request Flow: MemberController.DeleteMember() -> MemberService.DeleteMemberAsync() -> IMemberRepository.DeleteAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: The Diocese unlink: the open assignments end; the person row stays.
        /// Repository Interaction: Calls IMemberRepository.DeleteAsync().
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
                AppLogger.LogError(logger, ex, CongregationLogMessages.SavePortalItemFailed, nameof(DeleteMemberAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refusal of the member insert or update (MemberOutcome) to the status code and the catalog message the portal shows.
        /// </summary>
        /// <param name="outcome">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(MemberOutcome outcome)
        {
            return outcome switch
            {
                MemberOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MemberOutcome.KindInvalid => (ErrorCodes.UnprocessableEntity, CongregationMessages.MemberKindInvalid),
                MemberOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.MemberDatesInvalid),
                MemberOutcome.DioceseIncomplete => (ErrorCodes.UnprocessableEntity, CongregationMessages.DioceseIncomplete),
                MemberOutcome.EmailInvalid => (ErrorCodes.Conflict, CongregationMessages.MemberEmailUsed),
                MemberOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
