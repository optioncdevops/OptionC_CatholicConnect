namespace CatholicConnect.Event.Application.Contracts.Badge
{
    /// <summary>
    /// Service contract for the badges of an event in the Event microservice: the people, the templates, the printable document and the preview.
    /// Service Responsibility:
    /// - Applies the rules of decisions P6-8 to P6-10 and P6-12 and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    public interface IBadgeService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the people (attendees and speakers) of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The people table of the Badges page.
        /// Request Flow: BadgeController.GetBadgePeople() -> IBadgeService.GetBadgePeopleAsync() -> IBadgeRepository.GetBadgePeopleAsync().
        /// Validation Details: BadgePeopleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgePeopleAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and role values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetBadgePeopleAsync(BadgePeopleQueryDTO query);

        /// <summary>
        /// Returns the templates of an event (the system ones first).
        /// </summary>
        /// <remarks>
        /// Purpose: The template picker and the Badge Templates page.
        /// Request Flow: BadgeController.GetBadgeTemplates() -> IBadgeService.GetBadgeTemplatesAsync() -> IBadgeRepository.GetBadgeTemplatesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgeTemplatesAsync().
        /// Response Details: Success with the templates; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the templates.</returns>
        Task<ResultArgs> GetBadgeTemplatesAsync(int eventId);

        /// <summary>
        /// Returns one template of an event or a system template.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a template.
        /// Request Flow: BadgeController.GetBadgeTemplateById() -> IBadgeService.GetBadgeTemplateByIdAsync() -> IBadgeRepository.GetBadgeTemplateByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A template of another event answers NotFound.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgeTemplateByIdAsync().
        /// Response Details: Success with the template; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs containing the template.</returns>
        Task<ResultArgs> GetBadgeTemplateByIdAsync(int eventId, int id);

        /// <summary>
        /// Returns the background image of a template as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The live preview and the template card.
        /// Request Flow: BadgeController.GetBadgeTemplateImage() -> IBadgeService.GetBadgeTemplateImageAsync() -> IBadgeRepository.GetBadgeFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads under the service file root only; no image, another event or a missing file answers NotFound.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgeFileAsync().
        /// Response Details: Success with a FileDownloadResult (image/png or image/jpeg); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetBadgeTemplateImageAsync(int eventId, int id);

        /// <summary>
        /// Returns the printable document of one sample badge for a template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Preview button.
        /// Request Flow: BadgeController.PreviewBadge() -> IBadgeService.PreviewBadgeAsync() -> IBadgeRepository.GetBadgePrintDataAsync() and IBadgeHtmlBuilder.BuildDocument().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The template with sample values (the real event name and location); NotFound for an event or template that is not the user's.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgePrintDataAsync() with no keys.
        /// Response Details: Success with a FileDownloadResult (text/html); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>ResultArgs containing the document.</returns>
        Task<ResultArgs> PreviewBadgeAsync(int eventId, int templateId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a badge template to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Badge Template form.
        /// Request Flow: BadgeController.SaveBadgeTemplate() -> IBadgeService.SaveBadgeTemplateAsync() -> IBadgeRepository.AddBadgeTemplateAsync() and IFileHandlerService.SaveFileAsAsync().
        /// Validation Details: BadgeTemplateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The row is written first and the image saved second under a server-chosen name; a failed save removes the row; NotFound; Conflict for a title already used.
        /// Repository Interaction: Calls IBadgeRepository.AddBadgeTemplateAsync() and, after a failed save, DeleteBadgeTemplateAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The template and its optional image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveBadgeTemplateAsync(int eventId, BadgeTemplateDTO input);

        /// <summary>
        /// Returns the printable document of the badges of the selected people.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print Badges button.
        /// Request Flow: BadgeController.PrintBadges() -> IBadgeService.PrintBadgesAsync() -> IBadgeRepository.GetBadgePrintDataAsync() and IBadgeHtmlBuilder.BuildDocument().
        /// Validation Details: BadgePrintDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: NotFound when the event or the template is not the user's, or no selected person belongs to the event; otherwise the document with one A6 page per person.
        /// Repository Interaction: Calls IBadgeRepository.GetBadgePrintDataAsync().
        /// Response Details: Success with a FileDownloadResult (text/html); UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The event, the template and the keys.</param>
        /// <returns>ResultArgs containing the document.</returns>
        Task<ResultArgs> PrintBadgesAsync(BadgePrintDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a badge template of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a template.
        /// Request Flow: BadgeController.DeleteBadgeTemplate() -> IBadgeService.DeleteBadgeTemplateAsync() -> IBadgeRepository.DeleteBadgeTemplateAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Success with "Deleted Successfully."; NotFound; Conflict for a system template; the background file is removed after the row (a failed removal is logged).
        /// Repository Interaction: Calls IBadgeRepository.DeleteBadgeTemplateAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteBadgeTemplateAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
