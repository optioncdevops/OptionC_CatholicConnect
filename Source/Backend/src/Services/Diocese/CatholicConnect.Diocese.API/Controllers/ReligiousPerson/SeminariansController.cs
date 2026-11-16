namespace CatholicConnect.Diocese.API.Controllers.ReligiousPerson
{
    /// <summary>
    /// API controller for the Seminarians screens of the Diocese microservice (menu feature "Seminarians"): the seminarians of the signed-in user's diocese with their sacraments,
    /// education, formation, contact details, sign-in account and photo. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change. The type (Seminarian) is fixed by this controller and passed to the shared DPCommon service.
    /// Service Responsibility:
    /// - IReligiousPersonService (DPCommon, shared with the Parish portal) applies the business rules, stores the photo files and returns ResultArgs;
    ///   the diocese is the signed-in user's and the parish is chosen on the form among the main parishes of that diocese; a password never appears in any answer.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Seminarians)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.ReligiousPerson.SeminariansControllerDescription)]
    public class SeminariansController(IReligiousPersonService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live seminarians in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the page (server-side paging, search and sort).
        /// Request Flow: Client API GET -> SeminariansController.GetPeople() -> IReligiousPersonService.GetListAsync() -> Database.
        /// Validation Details: ReligiousPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ReligiousPersonBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPeople)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.GetPeopleSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.GetPeopleDescription)]
        public async Task<IActionResult> GetPeople([FromQuery] ReligiousPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(ReligiousPersonType.Seminarian, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one of the seminarians in the signed-in user's diocese with the sacraments, the education and the formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form; the password is never part of the answer.
        /// Request Flow: Client API GET -> SeminariansController.GetPerson() -> IReligiousPersonService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a ReligiousPersonDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The person identifier.</param>
        /// <returns>The person.</returns>
        /// <response code="200">The person.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such person in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPerson)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.GetPersonSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.GetPersonDescription)]
        public async Task<IActionResult> GetPerson([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(ReligiousPersonType.Seminarian, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the form of the seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and of the education and formation dialogs.
        /// Request Flow: Client API GET -> SeminariansController.GetPersonOptions() -> IReligiousPersonService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ReligiousPersonOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPersonOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.GetPersonOptionsSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.GetPersonOptionsDescription)]
        public async Task<IActionResult> GetPersonOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(ReligiousPersonType.Seminarian), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of one of the seminarians in the signed-in user's diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the form; the browser never receives a file path.
        /// Request Flow: Client API GET -> SeminariansController.GetPhoto() -> IReligiousPersonService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.GetPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The person identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.GetPhotoSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.GetPhotoDescription)]
        public async Task<IActionResult> GetPhoto([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(ReligiousPersonType.Seminarian, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds one of the seminarians.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> SeminariansController.SavePerson() -> IReligiousPersonService.AddAsync() -> Database.
        /// Validation Details: ReligiousPersonDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The contact or sign-in e-mail is used.</response>
        /// <response code="422">A business rule refused the save.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SavePerson)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.SavePersonSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.SavePersonDescription)]
        public async Task<IActionResult> SavePerson([FromBody] ReligiousPersonDTO input)
        {
            return ApiResultArgs(await service.AddAsync(ReligiousPersonType.Seminarian, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the photo of one of the seminarians in the signed-in user's diocese, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Photo button of the edit form.
        /// Request Flow: Client API POST -> SeminariansController.UploadPhoto() -> IReligiousPersonService.UploadPhotoAsync() -> Database and file folder.
        /// Validation Details: ReligiousPersonPhotoDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.UploadPhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The person and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No photo, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such person in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadPhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.UploadPhotoSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.UploadPhotoDescription)]
        public async Task<IActionResult> UploadPhoto([FromForm] ReligiousPersonPhotoDTO input)
        {
            return ApiResultArgs(await service.UploadPhotoAsync(ReligiousPersonType.Seminarian, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates one of the seminarians in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form; an empty password keeps the current one.
        /// Request Flow: Client API PUT -> SeminariansController.UpdatePerson() -> IReligiousPersonService.UpdateAsync() -> Database.
        /// Validation Details: ReligiousPersonUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such person in the scope.</response>
        /// <response code="409">The contact or sign-in e-mail is used.</response>
        /// <response code="422">A business rule refused the save.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdatePerson)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.UpdatePersonSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.UpdatePersonDescription)]
        public async Task<IActionResult> UpdatePerson([FromBody] ReligiousPersonUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(ReligiousPersonType.Seminarian, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the photo of one of the seminarians in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Photo button of the edit form.
        /// Request Flow: Client API DELETE -> SeminariansController.RemovePhoto() -> IReligiousPersonService.RemovePhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.RemovePhotoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The person identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.RemovePhoto)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.RemovePhotoSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.RemovePhotoDescription)]
        public async Task<IActionResult> RemovePhoto([FromQuery] int id)
        {
            return ApiResultArgs(await service.RemovePhotoAsync(ReligiousPersonType.Seminarian, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes one of the seminarians in the signed-in user's diocese with the sign-in account and the photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> SeminariansController.DeletePerson() -> IReligiousPersonService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the type Seminarian and delegates to the service layer.
        /// Service Interaction: Calls IReligiousPersonService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The person identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such person in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeletePerson)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.ReligiousPerson.DeletePersonSummary, Description = DioceseSwaggerOperationDocs.ReligiousPerson.DeletePersonDescription)]
        public async Task<IActionResult> DeletePerson([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(ReligiousPersonType.Seminarian, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
