namespace CatholicConnect.Parish.Application.Services.InstitutionMember
{
    /// <summary>
    /// Business-logic implementation of IInstitutionMemberService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Members card of the institution form and of its person picker, maps the typed procedure outcomes to catalog
    ///   messages and explicit status codes, and logs failures; the parish is the signed-in user's, never a value of the request (decision P27).
    /// </summary>
    public class InstitutionMemberService(IInstitutionMemberRepository repository, UserContextData userContext, ILogger<InstitutionMemberService> logger): IInstitutionMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns the office bearers of one institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members card of the institution form (a bounded list).
        /// Request Flow: InstitutionMemberController.GetInstitutionMembers() -> InstitutionMemberService.GetMembersAsync() -> IInstitutionMemberRepository.GetMembersAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An institution of another parish has no rows; the active rows first.
        /// Repository Interaction: Calls IInstitutionMemberRepository.GetMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rows; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="institutionId">The institution.</param>
        /// <returns>ResultArgs containing the office bearers.</returns>
        public async Task<ResultArgs> GetMembersAsync(int institutionId)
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
                    result.ResultData = await repository.GetMembersAsync(institutionId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetInstitutionMembersFailed, institutionId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one office bearer of an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog with what is stored.
        /// Request Flow: InstitutionMemberController.GetInstitutionMember() -> InstitutionMemberService.GetMemberByIdAsync() -> IInstitutionMemberRepository.GetMemberByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A row of another parish's institution answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IInstitutionMemberRepository.GetMemberByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>ResultArgs containing the office bearer.</returns>
        public async Task<ResultArgs> GetMemberByIdAsync(int id)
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
                    var member = await repository.GetMemberByIdAsync(id);
                    result.StatusCode = member is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = member is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = member;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetInstitutionMemberFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the people of one kind the parish may choose.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the office bearer dialog (server-side search; the legacy searched CONCAT(FirstName, LastName) LIKE '%text%').
        /// Request Flow: InstitutionMemberController.SearchPeople() -> InstitutionMemberService.SearchPeopleAsync() -> IInstitutionMemberRepository.SearchPeopleAsync().
        /// Validation Details: PersonSearchQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Members and religious people of the parish, pastors of the parish's diocese; a parishioner (role 10) is refused (Forbidden).
        /// Repository Interaction: Calls IInstitutionMemberRepository.SearchPeopleAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden for role 10; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> SearchPeopleAsync(PersonSearchQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    // The picker lists every member, religious person and priest with contact details: a staff tool, never for a parishioner
                    // (role 10 reads Institutions by default since script 148; security review 2026-11-19).
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SearchPeopleFailed, query.PersonType, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an office bearer to an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add dialog.
        /// Request Flow: InstitutionMemberController.SaveInstitutionMember() -> InstitutionMemberService.AddMemberAsync() -> IInstitutionMemberRepository.AddMemberAsync().
        /// Validation Details: InstitutionMemberDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id, NotFound for an institution of another parish, Conflict for an office the person already
        /// holds, UnprocessableEntity for the person, the role or the dates). A removed member can be added again (the legacy counted deleted rows).
        /// Repository Interaction: Calls IInstitutionMemberRepository.AddMemberAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The dialog values with the institution.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMemberAsync(InstitutionMemberDTO input)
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
                    var saved = await repository.AddMemberAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((InstitutionMemberSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveInstitutionMemberFailed, input.InstitutionId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an office bearer of an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit dialog.
        /// Request Flow: InstitutionMemberController.UpdateInstitutionMember() -> InstitutionMemberService.UpdateMemberAsync() -> IInstitutionMemberRepository.UpdateMemberAsync().
        /// Validation Details: InstitutionMemberUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome as for an add; the row itself is excluded from the duplicate rule, so the dates or the status can change (the
        /// legacy refused that edit as a duplicate).
        /// Repository Interaction: Calls IInstitutionMemberRepository.UpdateMemberAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMemberAsync(InstitutionMemberUpdateDTO input)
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
                    var saved = await repository.UpdateMemberAsync(input);
                    (result.StatusCode, result.StatusMessage) = (InstitutionMemberSaveStatus)saved.Result == InstitutionMemberSaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal((InstitutionMemberSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateInstitutionMemberFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes an office bearer of an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card.
        /// Request Flow: InstitutionMemberController.DeleteInstitutionMember() -> InstitutionMemberService.DeleteMemberAsync() -> IInstitutionMemberRepository.DeleteMemberAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A row of another parish's institution is not found (the legacy deleted by a bare id through an anonymous API).
        /// Repository Interaction: Calls IInstitutionMemberRepository.DeleteMemberAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The identifier of the row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMemberAsync(int id)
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
                    var deleted = await repository.DeleteMemberAsync(id);
                    bool done = (InstitutionMemberSaveStatus)deleted.Result == InstitutionMemberSaveStatus.Done;
                    result.StatusCode = done ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = done ? ErrorMessages.DeleteSuccess : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteInstitutionMemberFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the office bearer procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(InstitutionMemberSaveStatus status, string fallback)
        {
            return status switch
            {
                InstitutionMemberSaveStatus.RoleTaken => (ErrorCodes.Conflict, ParishMessages.InstitutionRoleTaken),
                InstitutionMemberSaveStatus.DateToBeforeDateFrom => (ErrorCodes.UnprocessableEntity, ParishMessages.DateToBeforeDateFrom),
                InstitutionMemberSaveStatus.DateFromBeforeEstablishment => (ErrorCodes.UnprocessableEntity, ParishMessages.DateFromBeforeEstablishment),
                InstitutionMemberSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ManagementRoleInvalid),
                InstitutionMemberSaveStatus.PersonInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.InstitutionPersonInvalid),
                InstitutionMemberSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                InstitutionMemberSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
