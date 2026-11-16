namespace CatholicConnect.Event.Infrastructure.Interfaces.Badge
{
    /// <summary>
    /// Repository interface for the badge templates and the people of badges of an event in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Badge_Manage used by BadgeService; the parish and the user come from UserContextData, never from the request.
    /// </summary>
    public interface IBadgeRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the people (attendees and speakers) of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The people table of the Badges page.
        /// Request Flow: IBadgeService.GetBadgePeopleAsync() -> IBadgeRepository.GetBadgePeopleAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (people) of Event.usp_Badge_Manage (header, page, total count).
        /// Response Details: The page, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and role values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<BadgePeoplePage?> GetBadgePeopleAsync(BadgePeopleQueryDTO query);

        /// <summary>
        /// Reads the templates of an event (the system ones first) with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The template picker and the Badge Templates page.
        /// Request Flow: IBadgeService.GetBadgeTemplatesAsync() -> IBadgeRepository.GetBadgeTemplatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No header row answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (templates) of Event.usp_Badge_Manage (header, templates).
        /// Response Details: The templates, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The templates, or null when the event is not of the parish.</returns>
        Task<BadgeTemplatePage?> GetBadgeTemplatesAsync(int eventId);

        /// <summary>
        /// Reads one template of an event or a system template.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a template.
        /// Request Flow: IBadgeService.GetBadgeTemplateByIdAsync() -> IBadgeRepository.GetBadgeTemplateByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A template of another event, or of an event of another parish, is not found.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (template by id) of Event.usp_Badge_Manage.
        /// Response Details: The template, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The template, or null.</returns>
        Task<BadgeTemplateResult?> GetBadgeTemplateByIdAsync(int eventId, int id);

        /// <summary>
        /// Reads the stored file name of the background image of a template.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the background image.
        /// Request Flow: IBadgeService.GetBadgeTemplateImageAsync() and PrintBadgesAsync() -> IBadgeRepository.GetBadgeFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result 0 for a template that is neither a system one nor of the event; FileName null when it has no background.
        /// Repository Interaction: Runs ActionId DefaultNumber.Seven (background file) of Event.usp_Badge_Manage.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> GetBadgeFileAsync(int eventId, int id);

        /// <summary>
        /// Reads the print data: the event header with the template and the people of the keys.
        /// </summary>
        /// <remarks>
        /// Purpose: Build the printable document and the preview.
        /// Request Flow: IBadgeService.PrintBadgesAsync() and PreviewBadgeAsync() -> IBadgeRepository.GetBadgePrintDataAsync() -> SQL Server.
        /// Validation Details: None; the keys were validated before the action ran.
        /// Business Logic: No header row (the event or the template is not found) answers null; people of other events are skipped by the procedure.
        /// Repository Interaction: Runs ActionId DefaultNumber.Six (print data) of Event.usp_Badge_Manage (header, people).
        /// Response Details: The print data, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <param name="keys">The keys of the people, in print order.</param>
        /// <returns>The print data, or null.</returns>
        Task<BadgePrintData?> GetBadgePrintDataAsync(int eventId, int templateId, IReadOnlyList<string> keys);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a badge template to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Badge Template form.
        /// Request Flow: IBadgeService.SaveBadgeTemplateAsync() -> IBadgeRepository.AddBadgeTemplateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row is written first, the image second (the service removes the row when the file save fails).
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (add template) of Event.usp_Badge_Manage.
        /// Response Details: The outcome row: the new template identifier, or a BadgeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The template.</param>
        /// <param name="fileName">The server-chosen background file name, or null.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddBadgeTemplateAsync(int eventId, BadgeTemplateDTO input, string? fileName);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a badge template of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a template.
        /// Request Flow: IBadgeService.DeleteBadgeTemplateAsync() -> IBadgeRepository.DeleteBadgeTemplateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A system template is refused; the outcome carries the background file name to remove.
        /// Repository Interaction: Runs ActionId DefaultNumber.Five (delete template) of Event.usp_Badge_Manage.
        /// Response Details: The outcome row: 1 and the file name, or a BadgeSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteBadgeTemplateAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
