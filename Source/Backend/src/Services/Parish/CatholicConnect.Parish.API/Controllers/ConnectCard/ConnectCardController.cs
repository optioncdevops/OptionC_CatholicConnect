namespace CatholicConnect.Parish.API.Controllers.ConnectCard
{
    /// <summary>
    /// API controller for the connect cards of the Parish microservice (menu "Connect Cards", feature 18, decision P58): Page, Link, Quote and Gallery cards with
    /// their days, the roles they are shown to, a background image and the images of a Gallery Card, stored under the service file root and served through this
    /// controller only. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change; only the author of a
    /// card changes or deletes it.
    /// Service Responsibility:
    /// - IConnectCardService applies the business rules, checks and stores the images and returns ResultArgs; the parish, the user and the role are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.ConnectCards)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ConnectCard.ControllerDescription)]
    public class ConnectCardController(IConnectCardService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the connect cards the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Connect Cards grid (server-side paging, search, sort, the optional card type).
        /// Request Flow: Client API GET -> ConnectCardController.GetConnectCards() -> IConnectCardService.GetConnectCardsAsync() -> Database.
        /// Validation Details: ConnectCardQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.GetConnectCardsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ConnectCardListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional card type.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConnectCards)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardsSummary, Description = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardsDescription)]
        public async Task<IActionResult> GetConnectCards([FromQuery] ConnectCardQueryDTO query)
        {
            return ApiResultArgs(await service.GetConnectCardsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one connect card with its audience and gallery images.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of a card.
        /// Request Flow: Client API GET -> ConnectCardController.GetConnectCard() -> IConnectCardService.GetConnectCardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.GetConnectCardAsync().
        /// Response Details: Standard ResultArgs holding ConnectCardResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>The card.</returns>
        /// <response code="200">The card.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such card the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConnectCard)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardSummary, Description = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardDescription)]
        public async Task<IActionResult> GetConnectCard([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetConnectCardAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the card types and the roles a parish card may be shown to.
        /// </summary>
        /// <remarks>
        /// Purpose: The Card Type and Show To selects of the form and the type filter of the grid.
        /// Request Flow: Client API GET -> ConnectCardController.GetConnectCardOptions() -> IConnectCardService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding ConnectCardOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The card types and the roles.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConnectCardOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardOptionsSummary, Description = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardOptionsDescription)]
        public async Task<IActionResult> GetConnectCardOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the background image of a connect card.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the background of a card; the browser never receives a file path.
        /// Request Flow: Client API GET -> ConnectCardController.GetConnectCardBackground() -> IConnectCardService.GetBackgroundAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.GetBackgroundAsync().
        /// Response Details: The image (image/jpeg or image/png) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such card the caller may see, no background, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConnectCardBackground)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardBackgroundSummary, Description = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardBackgroundDescription)]
        public async Task<IActionResult> GetConnectCardBackground([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBackgroundAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one image of a Gallery Card.
        /// </summary>
        /// <remarks>
        /// Purpose: Show an image of a Gallery Card; the browser never receives a file path.
        /// Request Flow: Client API GET -> ConnectCardController.GetConnectCardImage() -> IConnectCardService.GetImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.GetImageAsync().
        /// Response Details: The image (image/jpeg or image/png) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="cardId">The card.</param>
        /// <param name="id">The image identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such image of a card the caller may see, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetConnectCardImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardImageSummary, Description = ParishSwaggerOperationDocs.ConnectCard.GetConnectCardImageDescription)]
        public async Task<IActionResult> GetConnectCardImage([FromQuery] int cardId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetImageAsync(cardId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a connect card with its background.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST (multipart) -> ConnectCardController.SaveConnectCard() -> IConnectCardService.AddConnectCardAsync() -> File folder and Database.
        /// Validation Details: ConnectCardDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.AddConnectCardAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the optional background.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The background is not a JPEG or PNG image by its content, a role may not be addressed, or the fields do not fit the card type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveConnectCard)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.SaveConnectCardSummary, Description = ParishSwaggerOperationDocs.ConnectCard.SaveConnectCardDescription)]
        public async Task<IActionResult> SaveConnectCard([FromForm] ConnectCardDTO input)
        {
            return ApiResultArgs(await service.AddConnectCardAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds an image to a Gallery Card.
        /// </summary>
        /// <remarks>
        /// Purpose: The image upload of a Gallery Card.
        /// Request Flow: Client API POST (multipart) -> ConnectCardController.SaveConnectCardImage() -> IConnectCardService.AddImageAsync() -> File folder and Database.
        /// Validation Details: ConnectCardImageDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.AddImageAsync().
        /// Response Details: Standard ResultArgs holding the new image id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The card and the image.</param>
        /// <returns>The outcome and the new image identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid: no image, too large, or not a JPEG or PNG extension.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">Not a live Gallery Card of the parish written by the caller.</response>
        /// <response code="409">The card already has the most images.</response>
        /// <response code="422">The image is not a JPEG or PNG image by its content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveConnectCardImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.SaveConnectCardImageSummary, Description = ParishSwaggerOperationDocs.ConnectCard.SaveConnectCardImageDescription)]
        public async Task<IActionResult> SaveConnectCardImage([FromForm] ConnectCardImageDTO input)
        {
            return ApiResultArgs(await service.AddImageAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a connect card, and replaces or removes its background.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT (multipart) -> ConnectCardController.UpdateConnectCard() -> IConnectCardService.UpdateConnectCardAsync() -> File folder and Database.
        /// Validation Details: ConnectCardUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.UpdateConnectCardAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional background.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the caller is neither the author nor the Pastor.</response>
        /// <response code="404">No such card in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The new background is not a JPEG or PNG image by its content, a role may not be addressed, or the fields do not fit the card type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateConnectCard)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.UpdateConnectCardSummary, Description = ParishSwaggerOperationDocs.ConnectCard.UpdateConnectCardDescription)]
        public async Task<IActionResult> UpdateConnectCard([FromForm] ConnectCardUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateConnectCardAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a connect card.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> ConnectCardController.DeleteConnectCard() -> IConnectCardService.DeleteConnectCardAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.DeleteConnectCardAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The card identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature, or the caller is neither the author nor the Pastor.</response>
        /// <response code="404">No such card in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteConnectCard)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.DeleteConnectCardSummary, Description = ParishSwaggerOperationDocs.ConnectCard.DeleteConnectCardDescription)]
        public async Task<IActionResult> DeleteConnectCard([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteConnectCardAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes an image of a Gallery Card.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a gallery image.
        /// Request Flow: Client API DELETE -> ConnectCardController.DeleteConnectCardImage() -> IConnectCardService.RemoveImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IConnectCardService.RemoveImageAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="cardId">The card.</param>
        /// <param name="id">The image identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such image of a Gallery Card written by the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteConnectCardImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ConnectCard.DeleteConnectCardImageSummary, Description = ParishSwaggerOperationDocs.ConnectCard.DeleteConnectCardImageDescription)]
        public async Task<IActionResult> DeleteConnectCardImage([FromQuery] int cardId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.RemoveImageAsync(cardId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
