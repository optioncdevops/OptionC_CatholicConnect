namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Announcement
{
    /// <summary>
    /// Repository interface for the Announcements pages of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Announcement_Manage calls used by AnnouncementService; the diocese and the user come from UserContextData, never from a request.
    /// </summary>
    public interface IAnnouncementRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the announcements the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement list.
        /// Request Flow: IAnnouncementService.GetAnnouncementListAsync() -> IAnnouncementRepository.GetAnnouncementListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the optional date range as given; the visibility rule is the procedure's, from the user and the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of AnnouncementSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the date range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AnnouncementSummaryResult>> GetAnnouncementListAsync(AnnouncementQueryDTO query);

        /// <summary>
        /// Reads one announcement with its audience when the signed-in user may see it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement edit form and the read-only dialog.
        /// Request Flow: IAnnouncementService.GetAnnouncementByIdAsync() -> IAnnouncementRepository.GetAnnouncementByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the user of the token, so an announcement of another diocese, or one outside the user's audience, is not found.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the row, then the audience).
        /// Response Details: The announcement, or null.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The announcement or null.</returns>
        Task<AnnouncementResult?> GetAnnouncementByIdAsync(int id);

        /// <summary>
        /// Reads the audiences the diocese can address.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Post To select of the form.
        /// Request Flow: IAnnouncementService.GetAnnouncementOptionsAsync() -> IAnnouncementRepository.GetAnnouncementOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token; the list is bounded (a few special audiences and the roles) and is returned whole.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Six (audience options) through IDapperHandler.QueryAsync.
        /// Response Details: The options, specials first, then the roles by name.
        /// </remarks>
        /// <returns>The audience options.</returns>
        Task<List<AnnouncementOptionResult>> GetAnnouncementOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IAnnouncementService.AddAnnouncementAsync() -> IAnnouncementRepository.AddAnnouncementAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the audience and the title.
        /// Business Logic: Passes the diocese of the token, the signed-in user as CreatedBy, and the audience as a JSON array.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -2 (audience), -99 (title exists).
        /// </remarks>
        /// <param name="input">The values of the new announcement.</param>
        /// <returns>The new id or a negative code.</returns>
        Task<int> AddAnnouncementAsync(AnnouncementDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the diocese when the signed-in user is its author.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IAnnouncementService.UpdateAnnouncementAsync() -> IAnnouncementRepository.UpdateAnnouncementAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the user of the token (the author check is the procedure's); DioceseId and CreatedBy are never changed.
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound, NotAuthor, AudienceInvalid or TitleExists.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        Task<AnnouncementSaveStatus> UpdateAnnouncementAsync(AnnouncementUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement of the diocese (soft delete) when the signed-in user is its author.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IAnnouncementService.DeleteAnnouncementAsync() -> IAnnouncementRepository.DeleteAnnouncementAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese and the user of the token (the author check is the procedure's).
        /// Repository Interaction: Runs StoredProcedure.AnnouncementManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or NotAuthor.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The outcome.</returns>
        Task<AnnouncementSaveStatus> DeleteAnnouncementAsync(int id);

        #endregion DELETE Methods
    }
}
