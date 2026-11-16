namespace CatholicConnect.Diocese.API.Controllers.Priest
{
    /// <summary>
    /// API controller for the pastors (bishop, pastors, associate and assistant pastors) of the signed-in user's diocese in the Diocese microservice
    /// (menu "Members" > "Pastors Details").
    /// Service Responsibility:
    /// - IPriestService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Pastors)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Priest.ControllerDescription)]
    public class PriestController(IPriestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's pastors.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pastors Details list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> PriestController.GetPriests() -> IPriestService.GetPriestListAsync() -> Database.
        /// Validation Details: PriestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.GetPriestListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PriestSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPriests)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.GetPriestsSummary, Description = DioceseSwaggerOperationDocs.Priest.GetPriestsDescription)]
        public async Task<IActionResult> GetPriests([FromQuery] PriestQueryDTO query)
        {
            return ApiResultArgs(await service.GetPriestListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one pastor of the diocese with the sacraments, education, formation and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Pastor form.
        /// Request Flow: Client API GET -> PriestController.GetPriest() -> IPriestService.GetPriestByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.GetPriestByIdAsync().
        /// Response Details: Standard ResultArgs holding a PriestDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The pastor.</returns>
        /// <response code="200">The pastor.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such pastor in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPriest)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.GetPriestSummary, Description = DioceseSwaggerOperationDocs.Priest.GetPriestDescription)]
        public async Task<IActionResult> GetPriest([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetPriestByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Pastor form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: Client API GET -> PriestController.GetPriestOptions() -> IPriestService.GetPriestOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.GetPriestOptionsAsync().
        /// Response Details: Standard ResultArgs holding a PriestOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The form lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPriestOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.GetPriestOptionsSummary, Description = DioceseSwaggerOperationDocs.Priest.GetPriestOptionsDescription)]
        public async Task<IActionResult> GetPriestOptions()
        {
            return ApiResultArgs(await service.GetPriestOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form.
        /// Request Flow: Client API GET -> PriestController.GetPriestPhoto() -> IPriestService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.GetPhotoAsync().
        /// Response Details: The image file with status 200, or ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The photo.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such pastor, or no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPriestPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.GetPriestPhotoSummary, Description = DioceseSwaggerOperationDocs.Priest.GetPriestPhotoDescription)]
        public async Task<IActionResult> GetPriestPhoto([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the signature on the form.
        /// Request Flow: Client API GET -> PriestController.GetPriestSignature() -> IPriestService.GetSignatureAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.GetSignatureAsync().
        /// Response Details: The image file with status 200, or ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The signature.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such pastor, or no signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPriestSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.GetPriestSignatureSummary, Description = DioceseSwaggerOperationDocs.Priest.GetPriestSignatureDescription)]
        public async Task<IActionResult> GetPriestSignature([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetSignatureAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a pastor to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> PriestController.SavePriest() -> IPriestService.AddPriestAsync() -> Database.
        /// Validation Details: PriestDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.AddPriestAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new pastor.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The login e-mail or the contact e-mail is used, or the diocese already has a Bishop.</response>
        /// <response code="422">A parish, state, education row or formation row is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SavePriest)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.SavePriestSummary, Description = DioceseSwaggerOperationDocs.Priest.SavePriestDescription)]
        public async Task<IActionResult> SavePriest([FromBody] PriestDTO input)
        {
            return ApiResultArgs(await service.AddPriestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a pastor of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> PriestController.UpdatePriest() -> IPriestService.UpdatePriestAsync() -> Database.
        /// Validation Details: PriestUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.UpdatePriestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such pastor in the diocese.</response>
        /// <response code="409">The login e-mail or the contact e-mail is used.</response>
        /// <response code="422">A state, education row or formation row is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdatePriest)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.UpdatePriestSummary, Description = DioceseSwaggerOperationDocs.Priest.UpdatePriestDescription)]
        public async Task<IActionResult> UpdatePriest([FromBody] PriestUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdatePriestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the form.
        /// Request Flow: Client API PUT (multipart) -> PriestController.SavePriestPhoto() -> IPriestService.SavePhotoAsync() -> File folder and Database.
        /// Validation Details: PriestPhotoDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.SavePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The pastor and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such pastor in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SavePriestPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.SavePriestPhotoSummary, Description = DioceseSwaggerOperationDocs.Priest.SavePriestPhotoDescription)]
        public async Task<IActionResult> SavePriestPhoto([FromForm] PriestPhotoDTO input)
        {
            return ApiResultArgs(await service.SavePhotoAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of the form.
        /// Request Flow: Client API PUT (multipart) -> PriestController.SavePriestSignature() -> IPriestService.SaveSignatureAsync() -> File folder and Database.
        /// Validation Details: PriestSignatureDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.SaveSignatureAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The pastor and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such pastor in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SavePriestSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.SavePriestSignatureSummary, Description = DioceseSwaggerOperationDocs.Priest.SavePriestSignatureDescription)]
        public async Task<IActionResult> SavePriestSignature([FromForm] PriestSignatureDTO input)
        {
            return ApiResultArgs(await service.SaveSignatureAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a pastor of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> PriestController.DeletePriest() -> IPriestService.DeletePriestAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.DeletePriestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such pastor in the diocese.</response>
        /// <response code="409">The pastor is the pastor or clergy of a parish, or the vicar of a vicariate.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeletePriest)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.DeletePriestSummary, Description = DioceseSwaggerOperationDocs.Priest.DeletePriestDescription)]
        public async Task<IActionResult> DeletePriest([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePriestAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the photo of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo removal of the form.
        /// Request Flow: Client API DELETE -> PriestController.DeletePriestPhoto() -> IPriestService.DeletePhotoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.DeletePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such pastor, or no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeletePriestPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.DeletePriestPhotoSummary, Description = DioceseSwaggerOperationDocs.Priest.DeletePriestPhotoDescription)]
        public async Task<IActionResult> DeletePriestPhoto([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePhotoAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the signature of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature removal of the form.
        /// Request Flow: Client API DELETE -> PriestController.DeletePriestSignature() -> IPriestService.DeleteSignatureAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPriestService.DeleteSignatureAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such pastor, or no signature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeletePriestSignature)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Priest.DeletePriestSignatureSummary, Description = DioceseSwaggerOperationDocs.Priest.DeletePriestSignatureDescription)]
        public async Task<IActionResult> DeletePriestSignature([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSignatureAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
