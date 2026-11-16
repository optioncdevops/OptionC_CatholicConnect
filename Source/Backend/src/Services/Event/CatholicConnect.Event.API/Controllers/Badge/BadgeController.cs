namespace CatholicConnect.Event.API.Controllers.Badge
{
    /// <summary>
    /// API controller for the badges of an event of the signed-in user's parish: the people who can get a badge, the badge templates (system and the event's own, with an
    /// optional background image) and the printable badge documents (decisions P6-8 to P6-10). Every action needs a signed-in staff user with the right on the Badges
    /// feature: Read Only may read and preview, Read/Write may also add and delete templates and print (Print Badges is a POST).
    /// Service Responsibility:
    /// - IBadgeService applies the business rules, builds the document and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Badges)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Badge.ControllerDescription)]
    public class BadgeController(IBadgeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the attendees and speakers of an event who can get a badge.
        /// </summary>
        /// <remarks>
        /// Purpose: The people table of the Badges page (role filter, search, sort and paging).
        /// Request Flow: Client API GET -> BadgeController.GetBadgePeople() -> IBadgeService.GetBadgePeopleAsync() -> Database.
        /// Validation Details: BadgePeopleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.GetBadgePeopleAsync().
        /// Response Details: Standard ResultArgs holding a BadgePeoplePage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search, sort and role values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Badges feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetBadgePeople)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.GetBadgePeopleSummary, Description = EventSwaggerOperationDocs.Badge.GetBadgePeopleDescription)]
        public async Task<IActionResult> GetBadgePeople([FromQuery] BadgePeopleQueryDTO query)
        {
            return ApiResultArgs(await service.GetBadgePeopleAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the system badge templates and the event's own templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The template picker and the Badge Templates page.
        /// Request Flow: Client API GET -> BadgeController.GetBadgeTemplates() -> IBadgeService.GetBadgeTemplatesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.GetBadgeTemplatesAsync().
        /// Response Details: Standard ResultArgs holding the templates and the event header with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The templates.</returns>
        /// <response code="200">The templates.</response>
        /// <response code="403">No right on the Badges feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetBadgeTemplates)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.GetBadgeTemplatesSummary, Description = EventSwaggerOperationDocs.Badge.GetBadgeTemplatesDescription)]
        public async Task<IActionResult> GetBadgeTemplates([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetBadgeTemplatesAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one badge template of the event or a system template.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a template.
        /// Request Flow: Client API GET -> BadgeController.GetBadgeTemplateById() -> IBadgeService.GetBadgeTemplateByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.GetBadgeTemplateByIdAsync().
        /// Response Details: Standard ResultArgs holding the template with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The template.</returns>
        /// <response code="200">The template.</response>
        /// <response code="403">No right on the Badges feature.</response>
        /// <response code="404">No such template for the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetBadgeTemplateById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.GetBadgeTemplateByIdSummary, Description = EventSwaggerOperationDocs.Badge.GetBadgeTemplateByIdDescription)]
        public async Task<IActionResult> GetBadgeTemplateById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetBadgeTemplateByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the background image of a badge template as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The live preview and the template card (the app loads it as a blob).
        /// Request Flow: Client API GET -> BadgeController.GetBadgeTemplateImage() -> IBadgeService.GetBadgeTemplateImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.GetBadgeTemplateImageAsync().
        /// Response Details: The image file (image/png or image/jpeg), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the Badges feature.</response>
        /// <response code="404">The template has no background image or is not of the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetBadgeTemplateImage)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.GetBadgeTemplateImageSummary, Description = EventSwaggerOperationDocs.Badge.GetBadgeTemplateImageDescription)]
        public async Task<IActionResult> GetBadgeTemplateImage([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBadgeTemplateImageAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the printable document of one sample badge made from a template.
        /// </summary>
        /// <remarks>
        /// Purpose: The Preview button (the app opens the document as a blob in a new tab).
        /// Request Flow: Client API GET -> BadgeController.PreviewBadge() -> IBadgeService.PreviewBadgeAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.PreviewBadgeAsync().
        /// Response Details: The HTML document (text/html), or the ResultArgs of 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The HTML document.</returns>
        /// <response code="200">The HTML document.</response>
        /// <response code="403">No right on the Badges feature.</response>
        /// <response code="404">No such event or template in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.PreviewBadge)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.PreviewBadgeSummary, Description = EventSwaggerOperationDocs.Badge.PreviewBadgeDescription)]
        public async Task<IActionResult> PreviewBadge([FromQuery] int eventId, [FromQuery] int templateId)
        {
            return ApiFileResultArgs(await service.PreviewBadgeAsync(eventId, templateId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a badge template with an optional background image to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Badge Template form (multipart: title, bodyText, textColor, fontSize, alignment and the optional part image).
        /// Request Flow: Client API POST (multipart) -> BadgeController.SaveBadgeTemplate() -> IBadgeService.SaveBadgeTemplateAsync() -> Database and file folder.
        /// Validation Details: BadgeTemplateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.SaveBadgeTemplateAsync().
        /// Response Details: Standard ResultArgs holding the new template id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The template and its optional image.</param>
        /// <returns>The new template identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values or the image are invalid.</response>
        /// <response code="403">No Read/Write right on the Badges feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">A template with this title already exists for the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveBadgeTemplate)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.SaveBadgeTemplateSummary, Description = EventSwaggerOperationDocs.Badge.SaveBadgeTemplateDescription)]
        public async Task<IActionResult> SaveBadgeTemplate([FromQuery] int eventId, [FromForm] BadgeTemplateDTO input)
        {
            return ApiResultArgs(await service.SaveBadgeTemplateAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Returns the printable document of the badges of the selected people.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print Badges button (the app opens the document as a blob in a new tab; the event is in the body here).
        /// Request Flow: Client API POST -> BadgeController.PrintBadges() -> IBadgeService.PrintBadgesAsync() -> Database and file folder.
        /// Validation Details: BadgePrintDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.PrintBadgesAsync().
        /// Response Details: The HTML document (text/html), or the ResultArgs of 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The event, the template and the keys of the people.</param>
        /// <returns>The HTML document.</returns>
        /// <response code="200">The HTML document.</response>
        /// <response code="400">The selection is invalid.</response>
        /// <response code="403">No Read/Write right on the Badges feature.</response>
        /// <response code="404">No such event or template, or none of the people is of the event.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.PrintBadges)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.PrintBadgesSummary, Description = EventSwaggerOperationDocs.Badge.PrintBadgesDescription)]
        public async Task<IActionResult> PrintBadges([FromBody] BadgePrintDTO input)
        {
            return ApiFileResultArgs(await service.PrintBadgesAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a badge template of an event and its background image.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a template card (system templates cannot be deleted).
        /// Request Flow: Client API DELETE -> BadgeController.DeleteBadgeTemplate() -> IBadgeService.DeleteBadgeTemplateAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Badges feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBadgeService.DeleteBadgeTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Badges feature.</response>
        /// <response code="404">No such template of the event in the parish.</response>
        /// <response code="409">A system template cannot be deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteBadgeTemplate)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Badge.DeleteBadgeTemplateSummary, Description = EventSwaggerOperationDocs.Badge.DeleteBadgeTemplateDescription)]
        public async Task<IActionResult> DeleteBadgeTemplate([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteBadgeTemplateAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
