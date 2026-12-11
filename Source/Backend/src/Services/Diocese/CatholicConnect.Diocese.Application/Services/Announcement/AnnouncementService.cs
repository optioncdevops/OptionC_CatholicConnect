namespace CatholicConnect.Diocese.Application.Services.Announcement
{
    /// <summary>
    /// Business-logic implementation of IAnnouncementService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the announcement screens, maps the procedure results to messages, re-checks the right to ask for the previous announcements and logs failures.
    /// </summary>
    public class AnnouncementService(IAnnouncementRepository repository, IAuthenticationService authentication, UserContextData userContext, ILogger<AnnouncementService> logger): IAnnouncementService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the announcements the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The announcement list, current announcements or, with a date range, the previous ones.
        /// Request Flow: AnnouncementController.GetAnnouncements() -> AnnouncementService.GetAnnouncementListAsync() -> IAnnouncementRepository.GetAnnouncementListAsync().
        /// Validation Details: AnnouncementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A request for a date range asks IAuthenticationService.CheckFeatureAccessAsync for Read/Write on the Announcements feature (read fresh from the database) and is refused
        /// with Forbidden otherwise; paging, search and sort are passed on as given (the validator owns the limits).
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the optional date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAnnouncementListAsync(AnnouncementQueryDTO query)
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
                    bool asksForRange = query.FromDate is not null || query.ToDate is not null;
                    var access = asksForRange ? await authentication.CheckFeatureAccessAsync(DioceseFeature.Announcements, true) : null;
                    if (access is not null && access.StatusCode != ErrorCodes.Success)
                    {
                        AppLogger.LogWarning(logger, null, DioceseLogMessages.AnnouncementRangeDenied, userContext.UserId);
                        result.StatusCode = access.StatusCode;
                        result.StatusMessage = access.StatusCode == ErrorCodes.Forbidden ? DioceseMessages.AnnouncementRangeForbidden : access.StatusMessage;
                    }
                    else
                    {
                        result.ResultData = await repository.GetAnnouncementListAsync(query);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetAnnouncementsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one announcement with its audience when the signed-in user may see it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement edit form and the read-only dialog.
        /// Request Flow: AnnouncementController.GetAnnouncement() -> AnnouncementService.GetAnnouncementByIdAsync() -> IAnnouncementRepository.GetAnnouncementByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An announcement of another diocese, a deleted one, or one outside the user's audience answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs containing the announcement.</returns>
        public async Task<ResultArgs> GetAnnouncementByIdAsync(int id)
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
                    var announcement = await repository.GetAnnouncementByIdAsync(id);
                    result.StatusCode = announcement is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = announcement is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = announcement;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetAnnouncementFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the audiences the diocese can address.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Post To select of the form.
        /// Request Flow: AnnouncementController.GetAnnouncementOptions() -> AnnouncementService.GetAnnouncementOptionsAsync() -> IAnnouncementRepository.GetAnnouncementOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the bounded list is returned whole.
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetAnnouncementOptionsAsync()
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
                    result.ResultData = await repository.GetAnnouncementOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetAnnouncementOptionsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: AnnouncementController.SaveAnnouncement() -> AnnouncementService.AddAnnouncementAsync() -> IAnnouncementRepository.AddAnnouncementAsync().
        /// Validation Details: AnnouncementDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The text is reduced with ConversionHelper.ToSafeRichText before the save (the Parish portal shows a diocese announcement as rich text). A positive result is the new id (Created, "Saved Successfully."); an audience that is not offered is UnprocessableEntity; a duplicate title is Conflict.
        /// Repository Interaction: Calls IAnnouncementRepository.AddAnnouncementAsync().
        /// Response Details: Created with the new id; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new announcement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAnnouncementAsync(AnnouncementDTO input)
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
                    input.Content = ConversionHelper.ToSafeRichText(input.Content) ?? string.Empty;
                    int saved = await repository.AddAnnouncementAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (AnnouncementSaveStatus)saved switch
                    {
                        AnnouncementSaveStatus.TitleExists => (ErrorCodes.Conflict, DioceseMessages.AnnouncementTitleExists),
                        AnnouncementSaveStatus.AudienceInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.AnnouncementAudienceInvalid),
                        AnnouncementSaveStatus.NotAuthor or AnnouncementSaveStatus.NotFound or AnnouncementSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveAnnouncementFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the diocese; only its author can.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: AnnouncementController.UpdateAnnouncement() -> AnnouncementService.UpdateAnnouncementAsync() -> IAnnouncementRepository.UpdateAnnouncementAsync().
        /// Validation Details: AnnouncementUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The text is reduced with ConversionHelper.ToSafeRichText before the save (the Parish portal shows a diocese announcement as rich text). Done is "Updated Successfully."; NotFound is "No Record Found."; another user's announcement is Forbidden; an audience that is not offered is UnprocessableEntity;
        /// a duplicate title is Conflict.
        /// Repository Interaction: Calls IAnnouncementRepository.UpdateAnnouncementAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAnnouncementAsync(AnnouncementUpdateDTO input)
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
                    input.Content = ConversionHelper.ToSafeRichText(input.Content) ?? string.Empty;
                    var status = await repository.UpdateAnnouncementAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        AnnouncementSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AnnouncementSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AnnouncementSaveStatus.NotAuthor => (ErrorCodes.Forbidden, DioceseMessages.AnnouncementNotAuthor),
                        AnnouncementSaveStatus.AudienceInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.AnnouncementAudienceInvalid),
                        AnnouncementSaveStatus.TitleExists => (ErrorCodes.Conflict, DioceseMessages.AnnouncementTitleExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateAnnouncementFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement of the diocese (soft delete); only its author can.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: AnnouncementController.DeleteAnnouncement() -> AnnouncementService.DeleteAnnouncementAsync() -> IAnnouncementRepository.DeleteAnnouncementAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; another user's announcement is Forbidden.
        /// Repository Interaction: Calls IAnnouncementRepository.DeleteAnnouncementAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAnnouncementAsync(int id)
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
                    var status = await repository.DeleteAnnouncementAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        AnnouncementSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        AnnouncementSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        AnnouncementSaveStatus.NotAuthor => (ErrorCodes.Forbidden, DioceseMessages.AnnouncementNotAuthor),
                        AnnouncementSaveStatus.AudienceInvalid or AnnouncementSaveStatus.TitleExists => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteAnnouncementFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
