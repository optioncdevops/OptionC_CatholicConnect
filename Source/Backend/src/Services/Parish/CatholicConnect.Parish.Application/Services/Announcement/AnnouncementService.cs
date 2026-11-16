namespace CatholicConnect.Parish.Application.Services.Announcement
{
    /// <summary>
    /// Business-logic implementation of IAnnouncementService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the announcements (P54: the parish's own and the diocese's addressed to it; only the author or the Pastor changes or deletes one, P66),
    ///   maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish, the user and the role are the token's.
    /// </summary>
    public class AnnouncementService(IAnnouncementRepository repository, UserContextData userContext, ILogger<AnnouncementService> logger): IAnnouncementService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the announcements the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Announcements grid.
        /// Request Flow: AnnouncementController.GetAnnouncements() -> AnnouncementService.GetAnnouncementsAsync() -> IAnnouncementRepository.GetListAsync().
        /// Validation Details: AnnouncementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the procedure applies the visibility rule of the caller.
        /// Repository Interaction: Calls IAnnouncementRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAnnouncementsAsync(AnnouncementQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAnnouncementsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one announcement the caller may see with its audience.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of an announcement.
        /// Request Flow: AnnouncementController.GetAnnouncement() -> AnnouncementService.GetAnnouncementAsync() -> IAnnouncementRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: An announcement the caller may not see is not found.
        /// Repository Interaction: Calls IAnnouncementRepository.GetByIdAsync().
        /// Response Details: Success with the announcement; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs containing the announcement.</returns>
        public async Task<ResultArgs> GetAnnouncementAsync(int id)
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
                    var announcement = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = announcement;
                    (result.StatusCode, result.StatusMessage) = announcement is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAnnouncementsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the audiences a parish announcement may address.
        /// </summary>
        /// <remarks>
        /// Purpose: The Post To select of the form.
        /// Request Flow: AnnouncementController.GetAnnouncementOptions() -> AnnouncementService.GetOptionsAsync() -> IAnnouncementRepository.GetAudiencesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: All, Family Head, Ministries Head and the roles of the parish other than the Admin and the pastors.
        /// Repository Interaction: Calls IAnnouncementRepository.GetAudiencesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the audiences; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the audiences.</returns>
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
                    result.ResultData = await repository.GetAudiencesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAnnouncementsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: AnnouncementController.SaveAnnouncement() -> AnnouncementService.AddAnnouncementAsync() -> IAnnouncementRepository.AddAsync().
        /// Validation Details: AnnouncementDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The caller becomes the author; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IAnnouncementRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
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
                    var saved = await repository.AddAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((AnnouncementSaveStatus)saved.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveAnnouncementFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: AnnouncementController.UpdateAnnouncement() -> AnnouncementService.UpdateAnnouncementAsync() -> IAnnouncementRepository.UpdateAsync().
        /// Validation Details: AnnouncementUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the author or the Pastor may update; the author never changes; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IAnnouncementRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Forbidden (neither the author nor the Pastor); Conflict; UnprocessableEntity;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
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
                    var status = (AnnouncementSaveStatus)(await repository.UpdateAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == AnnouncementSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveAnnouncementFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: AnnouncementController.DeleteAnnouncement() -> AnnouncementService.DeleteAnnouncementAsync() -> IAnnouncementRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only the author or the Pastor may delete (soft delete); maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IAnnouncementRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Forbidden (neither the author nor the Pastor); InternalServerError (logged).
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
                    var status = id > 0 ? (AnnouncementSaveStatus)(await repository.DeleteAsync(id)).Result : AnnouncementSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == AnnouncementSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteAnnouncementFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Announcement_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(AnnouncementSaveStatus status)
        {
            return status switch
            {
                AnnouncementSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                AnnouncementSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.AnnouncementTitleExists),
                AnnouncementSaveStatus.NotAuthor => (ErrorCodes.Forbidden, ParishMessages.AnnouncementNotAuthor),
                AnnouncementSaveStatus.AudienceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.AnnouncementAudienceInvalid),
                AnnouncementSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
