namespace CatholicConnect.Parish.Application.Services.MyMinistry
{
    /// <summary>
    /// Business-logic implementation of IMyMinistryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Groups page, serves the meeting attachments of the user's ministries from the service file root, and logs
    ///   failures; the parish and the user are the token's (the legacy took the user id from the request and read any ministry by id).
    /// - The edit from Groups (P64): every edit read and change first reads the edit right (Parish.usp_MyMinistry_Get ActionId 7; Forbidden without it), then
    ///   runs IMinistryService with the kind of the right, never a kind of the request, so the rules, messages, status codes, audit stamping and logging of the
    ///   Council, Association and Community pages apply unchanged.
    /// </summary>
    public class MyMinistryService(IMyMinistryRepository repository, IMinistryService ministryService, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MyMinistryService> logger): IMyMinistryService
    {
        #region GET Methods

        /// <summary>
        /// Returns the cards of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Groups page.
        /// Request Flow: MyMinistryController.GetMyMinistries() -> MyMinistryService.GetMyMinistriesAsync() -> IMyMinistryRepository.GetListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The ministries of the parish in which the user holds an active member row; none is an empty list.
        /// Repository Interaction: Calls IMyMinistryRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the cards (each with CanEdit); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the cards.</returns>
        public async Task<ResultArgs> GetMyMinistriesAsync()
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
                    result.ResultData = await repository.GetListAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one of the signed-in user's ministries with its member rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only detail of a card.
        /// Request Flow: MyMinistryController.GetMyMinistry() -> MyMinistryService.GetMyMinistryAsync() -> IMyMinistryRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A ministry that is not the user's is not found.
        /// Repository Interaction: Calls IMyMinistryRepository.GetByIdAsync().
        /// Response Details: Success with the ministry (with CanEdit); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        public async Task<ResultArgs> GetMyMinistryAsync(int id)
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
                    var ministry = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = ministry;
                    (result.StatusCode, result.StatusMessage) = ministry is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the activities of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activities grid of the detail (server-side paging; the legacy loaded every activity).
        /// Request Flow: MyMinistryController.GetMyMinistryActivities() -> MyMinistryService.GetActivitiesAsync() -> IMyMinistryRepository.GetActivitiesAsync().
        /// Validation Details: MyMinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry that is not the user's has an empty page.
        /// Repository Interaction: Calls IMyMinistryRepository.GetActivitiesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetActivitiesAsync(MyMinistryQueryDTO query)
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
                    result.ResultData = await repository.GetActivitiesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the meetings of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes Of Meeting grid of the detail (server-side paging; the legacy loaded every meeting).
        /// Request Flow: MyMinistryController.GetMyMinistryMeetings() -> MyMinistryService.GetMeetingsAsync() -> IMyMinistryRepository.GetMeetingsAsync().
        /// Validation Details: MyMinistryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry that is not the user's has an empty page.
        /// Repository Interaction: Calls IMyMinistryRepository.GetMeetingsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMeetingsAsync(MyMinistryQueryDTO query)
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
                    result.ResultData = await repository.GetMeetingsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one meeting of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only meeting page opened from the detail (legacy View of the minutes grid).
        /// Request Flow: MyMinistryController.GetMyMinistryMeeting() -> MyMinistryService.GetMeetingAsync() -> IMyMinistryRepository.GetMeetingAsync().
        /// Validation Details: Non-positive ids are not found without a database call; the request must carry a user.
        /// Business Logic: A meeting of a ministry that is not the user's, or not of that ministry, is not found.
        /// Repository Interaction: Calls IMyMinistryRepository.GetMeetingAsync().
        /// Response Details: Success with the meeting; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        public async Task<ResultArgs> GetMeetingAsync(int ministryId, int meetingId)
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
                    var meeting = ministryId > 0 && meetingId > 0 ? await repository.GetMeetingAsync(ministryId, meetingId) : null;
                    result.ResultData = meeting;
                    (result.StatusCode, result.StatusMessage) = meeting is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one attachment of a meeting of one of the signed-in user's ministries as a PDF file.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attachment from the read-only meeting page; the browser never receives a path.
        /// Request Flow: MyMinistryController.GetMyMinistryAttachment() -> MyMinistryService.GetAttachmentAsync() -> IMyMinistryRepository.GetAttachmentFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; an attachment the user may not see, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IMyMinistryRepository.GetAttachmentFileAsync().
        /// Response Details: Success with a FileDownloadResult (application/pdf); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> GetAttachmentAsync(int ministryId, int meetingId, int attachmentId)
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
                    var file = ministryId > 0 && meetingId > 0 && attachmentId > 0 ? await repository.GetAttachmentFileAsync(ministryId, meetingId, attachmentId) : null;
                    byte[]? content = file is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.MeetingAttachmentFolder, file.StoredFileName);
                    if (file is not null && content is null)
                    {
                        AppLogger.LogWarning(logger, null, ParishLogMessages.MeetingAttachmentMissing, attachmentId, meetingId);
                    }

                    if (content is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        result.ResultData = new FileDownloadResult { Content = content, ContentType = ParishFilePaths.PdfContentType };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMeetingAttachmentFailed, attachmentId, meetingId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one of the signed-in office bearer's ministries for the edit form of Groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form of a card (P64; the legacy Groups card opened the ministry form).
        /// Request Flow: MyMinistryController.GetMyMinistryForEdit() -> MyMinistryService.GetMinistryForEditAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.GetMinistryAsync().
        /// Validation Details: A non-positive id is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry (ActionId 7); without it Forbidden, with it the ministry read of the kind of the right (never a kind of the request).
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync(), then IMinistryService.GetMinistryAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.GetMinistryAsync() (MinistryResult); UnAuthorized; Forbidden with "Only An Office Bearer Of This Ministry Can Change It From Groups."; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        public async Task<ResultArgs> GetMinistryForEditAsync(int id)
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
                    var right = id > 0 ? await repository.GetEditRightAsync(id, null) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.GetMinistryAsync((MinistryKind)right.Kind, right.MinistryId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, id, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the member dialog of Groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role and Member Type selects of the member dialog opened from Groups.
        /// Request Flow: MyMinistryController.GetMyMinistryOptions() -> MyMinistryService.GetOptionsAsync() -> IMinistryService.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: No edit right is read: the management roles and the kinds of person are the same for every kind and not secret, so the council kind is
        /// passed (Parish.usp_Ministry_Manage ActionId 6 does not read @Kind).
        /// Repository Interaction: Calls IMinistryService.GetOptionsAsync().
        /// Response Details: The answer of IMinistryService.GetOptionsAsync() (MinistryOptionsResult); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles and the kinds of person.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result = await ministryService.GetOptionsAsync(MinistryKind.Council);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the edit form opened from Groups, bound on the server.
        /// Request Flow: MyMinistryController.GetMyMinistryMembers() -> MyMinistryService.GetMembersAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.GetMembersAsync().
        /// Validation Details: MinistryMemberQueryDTOValidator ran before the action; a non-positive ministry is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry (ActionId 7); without it Forbidden, with it the member page of the kind of the right.
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync(), then IMinistryService.GetMembersAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.GetMembersAsync() (a PagedResult of MinistryMemberResult); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMembersAsync(MinistryMemberQueryDTO query)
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
                    var right = query.MinistryId > 0 ? await repository.GetEditRightAsync(query.MinistryId, null) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.GetMembersAsync((MinistryKind)right.Kind, query);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, query.MinistryId, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one member row of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a member opened from Groups.
        /// Request Flow: MyMinistryController.GetMyMinistryMember() -> MyMinistryService.GetMemberAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.GetMemberAsync().
        /// Validation Details: A non-positive id is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry of the member row (ActionId 7); without it Forbidden, with it the member read of the kind of the right.
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync() by member row, then IMinistryService.GetMemberAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.GetMemberAsync() (MinistryMemberResult); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        public async Task<ResultArgs> GetMemberAsync(int id)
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
                    var right = id > 0 ? await repository.GetEditRightAsync(null, id) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.GetMemberAsync((MinistryKind)right.Kind, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, 0, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the people of one kind an office bearer may add to the ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the member dialog opened from Groups (server-side search).
        /// Request Flow: MyMinistryController.SearchMyMinistryPeople() -> MyMinistryService.SearchPeopleAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.SearchPeopleAsync().
        /// Validation Details: MyMinistryPeopleQueryDTOValidator ran before the action; a non-positive ministry is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry (ActionId 7); without it Forbidden, with it the person search of the ministry pages (it does not depend on the kind).
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync(), then IMinistryService.SearchPeopleAsync().
        /// Response Details: The answer of IMinistryService.SearchPeopleAsync() (a PagedResult of PersonSearchResult); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The ministry, the kind of person, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> SearchPeopleAsync(MyMinistryPeopleQueryDTO query)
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
                    var right = query.MinistryId > 0 ? await repository.GetEditRightAsync(query.MinistryId, null) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.SearchPeopleAsync(query);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, query.MinistryId, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a member opened from Groups.
        /// Request Flow: MyMinistryController.SaveMyMinistryMember() -> MyMinistryService.AddMemberAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.AddMemberAsync().
        /// Validation Details: MinistryMemberDTOValidator ran before the action; a non-positive ministry is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry of the body (ActionId 7); without it Forbidden, with it the member add of the kind of the right (its
        /// rules, audit stamping and messages unchanged).
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync(), then IMinistryService.AddMemberAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.AddMemberAsync() (Created with "Saved Successfully." and the new id, or its refusal); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddMemberAsync(MinistryMemberDTO input)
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
                    var right = input.MinistryId > 0 ? await repository.GetEditRightAsync(input.MinistryId, null) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.AddMemberAsync((MinistryKind)right.Kind, input);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, input.MinistryId, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form opened from Groups.
        /// Request Flow: MyMinistryController.UpdateMyMinistry() -> MyMinistryService.UpdateMinistryAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.UpdateMinistryAsync().
        /// Validation Details: MinistryUpdateDTOValidator ran before the action; a non-positive id is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry (ActionId 7); without it Forbidden, with it the update of the kind of the right (its rules, audit
        /// stamping and messages unchanged).
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync(), then IMinistryService.UpdateMinistryAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.UpdateMinistryAsync() (Success with "Updated Successfully.", or its refusal); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMinistryAsync(MinistryUpdateDTO input)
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
                    var right = input.Id > 0 ? await repository.GetEditRightAsync(input.Id, null) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.UpdateMinistryAsync((MinistryKind)right.Kind, input);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, input.Id, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates a member row of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a member opened from Groups.
        /// Request Flow: MyMinistryController.UpdateMyMinistryMember() -> MyMinistryService.UpdateMemberAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.UpdateMemberAsync().
        /// Validation Details: MinistryMemberUpdateDTOValidator ran before the action; a non-positive id is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry of the member row (ActionId 7); without it Forbidden, with it the member update of the kind of the
        /// right (its rules, audit stamping and messages unchanged).
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync() by member row, then IMinistryService.UpdateMemberAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.UpdateMemberAsync() (Success with "Updated Successfully.", or its refusal); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The dialog values with the member row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateMemberAsync(MinistryMemberUpdateDTO input)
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
                    var right = input.Id > 0 ? await repository.GetEditRightAsync(null, input.Id) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.UpdateMemberAsync((MinistryKind)right.Kind, input);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, 0, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a member row of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card opened from Groups.
        /// Request Flow: MyMinistryController.DeleteMyMinistryMember() -> MyMinistryService.DeleteMemberAsync() -> IMyMinistryRepository.GetEditRightAsync() and IMinistryService.DeleteMemberAsync().
        /// Validation Details: A non-positive id is refused without a database call; the request must carry a user.
        /// Business Logic: Reads the edit right of the ministry of the member row (ActionId 7); without it Forbidden, with it the member removal of the kind of the
        /// right (refused while the ministry is inactive).
        /// Repository Interaction: Calls IMyMinistryRepository.GetEditRightAsync() by member row, then IMinistryService.DeleteMemberAsync() with the kind of the right.
        /// Response Details: The answer of IMinistryService.DeleteMemberAsync() (Success with "Deleted Successfully.", or its refusal); UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The member row identifier.</param>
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
                    var right = id > 0 ? await repository.GetEditRightAsync(null, id) : null;
                    if (right is null)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MinistryNotOfficeBearer;
                    }
                    else
                    {
                        result = await ministryService.DeleteMemberAsync((MinistryKind)right.Kind, id);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyMinistryEditRightFailed, 0, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
