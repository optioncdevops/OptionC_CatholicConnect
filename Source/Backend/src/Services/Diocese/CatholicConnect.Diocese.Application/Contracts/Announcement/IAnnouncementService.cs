namespace CatholicConnect.Diocese.Application.Contracts.Announcement
{
    /// <summary>
    /// Service contract for the announcements of the signed-in user's diocese.
    /// Acts as the business-logic layer between AnnouncementController and IAnnouncementRepository.
    /// </summary>
    public interface IAnnouncementService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the announcements the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The announcement list (paged, sorted and searched on the server), current announcements or, with a date range, the previous ones.
        /// Request Flow: AnnouncementController.GetAnnouncements() -> IAnnouncementService.GetAnnouncementListAsync() -> IAnnouncementRepository.GetAnnouncementListAsync().
        /// Validation Details: AnnouncementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A request for a date range is for users who may change announcements (Read/Write on the feature), re-checked here from the database; others answer Forbidden.
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementListAsync().
        /// Response Details: ResultArgs with a PagedResult of AnnouncementSummaryResult, UnAuthorized, Forbidden or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the optional date range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAnnouncementListAsync(AnnouncementQueryDTO query);

        /// <summary>
        /// Returns one announcement with its audience when the signed-in user may see it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement edit form and the read-only dialog.
        /// Request Flow: AnnouncementController.GetAnnouncement() -> IAnnouncementService.GetAnnouncementByIdAsync() -> IAnnouncementRepository.GetAnnouncementByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An announcement of another diocese, a deleted one, or one outside the user's audience answers NotFound.
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementByIdAsync().
        /// Response Details: ResultArgs with an AnnouncementResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs containing the announcement.</returns>
        Task<ResultArgs> GetAnnouncementByIdAsync(int id);

        /// <summary>
        /// Returns the audiences the diocese can address.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Post To select of the form.
        /// Request Flow: AnnouncementController.GetAnnouncementOptions() -> IAnnouncementService.GetAnnouncementOptionsAsync() -> IAnnouncementRepository.GetAnnouncementOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the bounded list is returned whole.
        /// Repository Interaction: Calls IAnnouncementRepository.GetAnnouncementOptionsAsync().
        /// Response Details: ResultArgs with the options, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetAnnouncementOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: AnnouncementController.SaveAnnouncement() -> IAnnouncementService.AddAnnouncementAsync() -> IAnnouncementRepository.AddAnnouncementAsync().
        /// Validation Details: AnnouncementDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); an audience that is not offered is UnprocessableEntity; a duplicate title is Conflict.
        /// Repository Interaction: Calls IAnnouncementRepository.AddAnnouncementAsync().
        /// Response Details: Created with the new id; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new announcement.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddAnnouncementAsync(AnnouncementDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the diocese; only its author can.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: AnnouncementController.UpdateAnnouncement() -> IAnnouncementService.UpdateAnnouncementAsync() -> IAnnouncementRepository.UpdateAnnouncementAsync().
        /// Validation Details: AnnouncementUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; another user's announcement is Forbidden; an audience that is not offered is UnprocessableEntity;
        /// a duplicate title is Conflict.
        /// Repository Interaction: Calls IAnnouncementRepository.UpdateAnnouncementAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; UnprocessableEntity; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAnnouncementAsync(AnnouncementUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement of the diocese (soft delete); only its author can.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: AnnouncementController.DeleteAnnouncement() -> IAnnouncementService.DeleteAnnouncementAsync() -> IAnnouncementRepository.DeleteAnnouncementAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found."; another user's announcement is Forbidden.
        /// Repository Interaction: Calls IAnnouncementRepository.DeleteAnnouncementAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Forbidden; InternalServerError.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAnnouncementAsync(int id);

        #endregion DELETE Methods
    }
}
