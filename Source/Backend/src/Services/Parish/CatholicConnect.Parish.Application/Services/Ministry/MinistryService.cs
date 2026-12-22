namespace CatholicConnect.Parish.Application.Services.Ministry
{
    /// <summary>
    /// Business-logic implementation of IMinistryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the councils, associations and communities and their members, maps the typed procedure outcomes to catalog messages and
    ///   explicit status codes, and logs failures; the parish and the user are the token's, the kind the controller's (the legacy took the parish and the user
    ///   from the browser and read and deleted by bare id).
    /// </summary>
    public class MinistryService(IMinistryRepository repository, IPersonSearchRepository people, UserContextData userContext, ILogger<MinistryService> logger): IMinistryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the ministries of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Councils, Associations or Communities grid.
        /// Request Flow: {Kind}Controller.GetMinistries() -> MinistryService.GetMinistriesAsync() -> IMinistryRepository.GetListAsync().
        /// Validation Details: MinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IMinistryRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMinistriesAsync(MinistryKind kind, MinistryQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMinistriesFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: {Kind}Controller.GetMinistry() -> MinistryService.GetMinistryAsync() -> IMinistryRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A ministry of another parish or kind is not found.
        /// Repository Interaction: Calls IMinistryRepository.GetByIdAsync().
        /// Response Details: Success with the ministry; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        public async Task<ResultArgs> GetMinistryAsync(MinistryKind kind, int id)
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
                    var ministry = id > 0 ? await repository.GetByIdAsync(kind, id) : null;
                    result.ResultData = ministry;
                    (result.StatusCode, result.StatusMessage) = ministry is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMinistriesFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the member dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role and Member Type selects.
        /// Request Flow: {Kind}Controller.GetMinistryOptions() -> MinistryService.GetOptionsAsync() -> IMinistryRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The management roles and the kinds of person.
        /// Repository Interaction: Calls IMinistryRepository.GetOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <returns>ResultArgs containing the roles and the kinds of person.</returns>
        public async Task<ResultArgs> GetOptionsAsync(MinistryKind kind)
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
                    result.ResultData = await repository.GetOptionsAsync(kind);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMinistriesFailed, kind, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members of one ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the ministry form, bound on the server.
        /// Request Flow: {Kind}Controller.GetMinistryMembers() -> MinistryService.GetMembersAsync() -> IMinistryRepository.GetMembersAsync().
        /// Validation Details: MinistryMemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry of another parish or kind has no members.
        /// Repository Interaction: Calls IMinistryRepository.GetMembersAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMembersAsync(MinistryKind kind, MinistryMemberQueryDTO query)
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
                    result.ResultData = await repository.GetMembersAsync(kind, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMinistryMembersFailed, query.MinistryId, kind);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one member of a ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a member.
        /// Request Flow: {Kind}Controller.GetMinistryMember() -> MinistryService.GetMemberAsync() -> IMinistryRepository.GetMemberByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A row of another parish's or kind's ministry is not found.
        /// Repository Interaction: Calls IMinistryRepository.GetMemberByIdAsync().
        /// Response Details: Success with the member; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        public async Task<ResultArgs> GetMemberAsync(MinistryKind kind, int id)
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
                    var member = id > 0 ? await repository.GetMemberByIdAsync(kind, id) : null;
                    result.ResultData = member;
                    (result.StatusCode, result.StatusMessage) = member is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMinistryMembersFailed, id, kind);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the people of one kind the parish may choose as members.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the member dialog (server-side search).
        /// Request Flow: {Kind}Controller.SearchMinistryPeople() -> MinistryService.SearchPeopleAsync() -> IPersonSearchRepository.SearchPeopleAsync().
        /// Validation Details: PersonSearchQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The shared person search (Parish.usp_Person_Search): members and religious people of the parish, pastors of its diocese.
        /// Repository Interaction: Calls IPersonSearchRepository.SearchPeopleAsync() (Parish.usp_Person_Search).
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind of person, the paging and the search.</param>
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
                else
                {
                    result.ResultData = await people.SearchPeopleAsync(query);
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
        /// Adds a ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: {Kind}Controller.SaveMinistry() -> MinistryService.AddMinistryAsync() -> IMinistryRepository.AddAsync().
        /// Validation Details: MinistryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal; a duplicate name names the kind).
        /// Repository Interaction: Calls IMinistryRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMinistryAsync(MinistryKind kind, MinistryDTO input)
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
                    var saved = await repository.AddAsync(kind, input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal(kind, (MinistrySaveStatus)saved.Result, false);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMinistryFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a member to a ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a member.
        /// Request Flow: {Kind}Controller.SaveMinistryMember() -> MinistryService.AddMemberAsync() -> IMinistryRepository.AddMemberAsync().
        /// Validation Details: MinistryMemberDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal); refused while the ministry is inactive (P42).
        /// Repository Interaction: Calls IMinistryRepository.AddMemberAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMemberAsync(MinistryKind kind, MinistryMemberDTO input)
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
                    var saved = await repository.AddMemberAsync(kind, input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal(kind, (MinistrySaveStatus)saved.Result, true);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMinistryMemberFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: {Kind}Controller.UpdateMinistry() -> MinistryService.UpdateMinistryAsync() -> IMinistryRepository.UpdateAsync().
        /// Validation Details: MinistryUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IMinistryRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMinistryAsync(MinistryKind kind, MinistryUpdateDTO input)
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
                    var saved = await repository.UpdateAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = (MinistrySaveStatus)saved.Result == MinistrySaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal(kind, (MinistrySaveStatus)saved.Result, false);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMinistryFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates a member of a ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a member.
        /// Request Flow: {Kind}Controller.UpdateMinistryMember() -> MinistryService.UpdateMemberAsync() -> IMinistryRepository.UpdateMemberAsync().
        /// Validation Details: MinistryMemberUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IMinistryRepository.UpdateMemberAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMemberAsync(MinistryKind kind, MinistryMemberUpdateDTO input)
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
                    var saved = await repository.UpdateMemberAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = (MinistrySaveStatus)saved.Result == MinistrySaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)
                        : MapRefusal(kind, (MinistrySaveStatus)saved.Result, true);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveMinistryMemberFailed, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ministry of a kind with its members, meetings and activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: {Kind}Controller.DeleteMinistry() -> MinistryService.DeleteMinistryAsync() -> IMinistryRepository.DeleteAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A ministry of another parish or kind is not found.
        /// Repository Interaction: Calls IMinistryRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMinistryAsync(MinistryKind kind, int id)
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
                    var saved = await repository.DeleteAsync(kind, id);
                    (result.StatusCode, result.StatusMessage) = (MinistrySaveStatus)saved.Result == MinistrySaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess)
                        : MapRefusal(kind, (MinistrySaveStatus)saved.Result, false);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMinistryFailed, id, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes a member of a ministry of a kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card.
        /// Request Flow: {Kind}Controller.DeleteMinistryMember() -> MinistryService.DeleteMemberAsync() -> IMinistryRepository.DeleteMemberAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Refused while the ministry is inactive; a row of another parish's or kind's ministry is not found.
        /// Repository Interaction: Calls IMinistryRepository.DeleteMemberAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The kind.</param>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMemberAsync(MinistryKind kind, int id)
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
                    var saved = await repository.DeleteMemberAsync(kind, id);
                    (result.StatusCode, result.StatusMessage) = (MinistrySaveStatus)saved.Result == MinistrySaveStatus.Done
                        ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess)
                        : MapRefusal(kind, (MinistrySaveStatus)saved.Result, true);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteMinistryMemberFailed, id, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the ministry procedures to its status code and catalog message; a duplicate ministry name names the kind, a duplicate member
        /// says the person already holds the role.
        /// </summary>
        /// <param name="kind">The kind (for the duplicate name).</param>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="member">True for a member outcome (a duplicate is a role already held), false for a ministry outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(MinistryKind kind, MinistrySaveStatus status, bool member)
        {
            return status switch
            {
                MinistrySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MinistrySaveStatus.Exists => (ErrorCodes.Conflict, member ? ParishMessages.InstitutionRoleTaken : NameExistsMessage(kind)),
                MinistrySaveStatus.MinistryInactive => (ErrorCodes.Conflict, ParishMessages.MinistryInactive),
                MinistrySaveStatus.PersonInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.InstitutionPersonInvalid),
                MinistrySaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.ManagementRoleInvalid),
                MinistrySaveStatus.DateFromBeforeEstablishment => (ErrorCodes.UnprocessableEntity, ParishMessages.JoiningBeforeEstablishment),
                MinistrySaveStatus.DateToBeforeDateFrom => (ErrorCodes.UnprocessableEntity, ParishMessages.ExitBeforeJoining),
                MinistrySaveStatus.ExitMismatch => (ErrorCodes.UnprocessableEntity, ParishMessages.ExitDateRequired),
                MinistrySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        /// <summary>
        /// The message of a ministry name that exists for the kind (the legacy "Council Name already exists").
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The catalog message.</returns>
        public static string NameExistsMessage(MinistryKind kind)
        {
            return kind switch
            {
                MinistryKind.Council => ParishMessages.CouncilNameExists,
                MinistryKind.Association => ParishMessages.AssociationNameExists,
                MinistryKind.Community => ParishMessages.CommunityNameExists,
                _ => ParishMessages.CouncilNameExists
            };
        }

        #endregion Helpers
    }
}
