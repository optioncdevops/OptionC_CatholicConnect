namespace CatholicConnect.DPCommon.Application.Services.CongregationMember
{
    /// <summary>
    /// Business-logic implementation of ICongregationMemberService for the DPCommon library (the members of a congregation present in a diocese).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Members tab and the Member Details page of both menus, maps the typed procedure outcomes to catalog messages and explicit status
    ///   codes, and logs failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationMemberService(ICongregationMemberRepository repository, UserContextData userContext, ILogger<CongregationMemberService> logger, ICongregationPortalGuard portalGuard): ICongregationMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members tab (server-side paging, search, sort and status filter).
        /// Request Flow: {Men|Women}CongregationMemberController.GetMembers() -> CongregationMemberService.GetListAsync() -> ICongregationMemberRepository.GetListAsync().
        /// Validation Details: CongregationMemberQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationMemberRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationMemberQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationMembersFailed, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one member with the person summary.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Member Details page.
        /// Request Flow: {Men|Women}CongregationMemberController.GetMember() -> CongregationMemberService.GetByIdAsync() -> ICongregationMemberRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A member of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationMemberRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the member; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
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
                    var member = await repository.GetByIdAsync(type, id);
                    result.StatusCode = member is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = member is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = member;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationMemberFailed, id, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the persons of the diocese and type who can become members.
        /// </summary>
        /// <remarks>
        /// Purpose: The person search of the Add Member dialog.
        /// Request Flow: {Men|Women}CongregationMemberController.GetPersonOptions() -> CongregationMemberService.GetPersonOptionsAsync() -> ICongregationMemberRepository.GetPersonOptionsAsync().
        /// Validation Details: CongregationMemberPersonQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Men: religious men, seminarians and pastors; Women: religious women; persons already members are left out by the procedure.
        /// Repository Interaction: Calls ICongregationMemberRepository.GetPersonOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the persons; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>ResultArgs containing the persons.</returns>
        public async Task<ResultArgs> GetPersonOptionsAsync(CongregationType type, CongregationMemberPersonQueryDTO query)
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
                    result.ResultData = await repository.GetPersonOptionsAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationMemberPersonOptionsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an existing person to a presence as a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Member dialog.
        /// Request Flow: {Men|Women}CongregationMemberController.SaveMember() -> CongregationMemberService.AddAsync() -> ICongregationMemberRepository.AddAsync().
        /// Validation Details: CongregationMemberDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A pastor is refused on the Women menu before the database (RC5; the procedure refuses it again, -6). A new identifier is Created; a refusal is
        /// mapped by MapRefusal (NotFound, UnprocessableEntity, BadRequest, Conflict).
        /// Repository Interaction: Calls ICongregationMemberRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the person and the member fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationMemberDTO input)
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Presence, input.PresenceId))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else if (type == CongregationType.Women && input.UserId.HasValue)
                {
                    (result.StatusCode, result.StatusMessage) = MapRefusal(CongregationMemberOutcome.PersonTypeInvalid);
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
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationMemberOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationMemberFailed, input.PresenceId, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the member fields of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Details tab of the Member Details page.
        /// Request Flow: {Men|Women}CongregationMemberController.UpdateMember() -> CongregationMemberService.UpdateAsync() -> ICongregationMemberRepository.UpdateAsync().
        /// Validation Details: CongregationMemberUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Updated; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationMemberRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationMemberUpdateDTO input)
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Member, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var outcome = (CongregationMemberOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationMemberOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationMemberFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member from its congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Members tab.
        /// Request Flow: {Men|Women}CongregationMemberController.DeleteMember() -> CongregationMemberService.DeleteAsync() -> ICongregationMemberRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A member of another diocese or type answers NotFound (RC3); the person stays on the Religious Men / Women / Seminarians or Pastors page.
        /// Repository Interaction: Calls ICongregationMemberRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Member, id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationMemberOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationMemberOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationMemberFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the member procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationMemberOutcome outcome)
        {
            return outcome switch
            {
                CongregationMemberOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationMemberOutcome.PersonInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.MemberPersonInvalid),
                CongregationMemberOutcome.PersonTypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.MemberPersonTypeInvalid),
                CongregationMemberOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.MemberDatesInvalid),
                CongregationMemberOutcome.AlreadyMember => (ErrorCodes.Conflict, DPCommonMessages.MemberAlreadyExists),
                CongregationMemberOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
