namespace CatholicConnect.Institution.API.Controllers.Institution
{
    /// <summary>
    /// API controller of the Institution Profile page of the Institution portal (decision IN22, Institutions phase IN3). Every action needs an Institution token for an institution
    /// and the Institution Profile right (FeatureAccessFilter: GET needs View or Manage, PUT needs Manage); the institution comes from the token, never from the request.
    /// Service Responsibility:
    /// - IInstitutionService reads the profile, its lists and its logo and saves the institution's own fields; it returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.InstitutionProfile)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.Institution.ControllerDescription)]
    public class InstitutionController(IInstitutionService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the institution of the token: the owner fields (read only), the institution's own fields and the supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institution Profile page.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionProfile() -> IInstitutionService.GetProfileAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Institution Profile right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Institution Profile.</response>
        /// <response code="404">The institution was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetInstitutionProfile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Institution.GetInstitutionProfileSummary, Description = InstitutionSwaggerOperationDocs.Institution.GetInstitutionProfileDescription)]
        public async Task<IActionResult> GetInstitutionProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the countries and states of the profile form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Country and State selects of the Institution Profile form.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionOptions() -> IInstitutionService.GetOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Institution Profile right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The countries and states.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Institution Profile.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetInstitutionOptions)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Institution.GetInstitutionOptionsSummary, Description = InstitutionSwaggerOperationDocs.Institution.GetInstitutionOptionsDescription)]
        public async Task<IActionResult> GetInstitutionOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of the institution as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Institution Profile page through an authorized call (the file folder is never a web folder).
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionLogo() -> IInstitutionService.GetLogoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the Institution Profile right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetLogoAsync().
        /// Response Details: The image (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Institution Profile.</response>
        /// <response code="404">No logo is stored.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetInstitutionLogo)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Institution.GetInstitutionLogoSummary, Description = InstitutionSwaggerOperationDocs.Institution.GetInstitutionLogoDescription)]
        public async Task<IActionResult> GetInstitutionLogo()
        {
            return ApiFileResultArgs(await service.GetLogoAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the institution's own fields and its logo (new, kept or removed).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Institution Profile form (multipart: the fields and an optional logo file).
        /// Request Flow: Client API PUT -> InstitutionController.UpdateInstitutionProfile() -> IInstitutionService.UpdateProfileAsync() -> file folder and Database.
        /// Validation Details: InstitutionDTOValidator runs before the action; FeatureAccessFilter checks the Institution Profile right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer. The owner fields are not in the body (IN22).
        /// Service Interaction: Calls IInstitutionService.UpdateProfileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The institution fields and the logo.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Institution Profile.</response>
        /// <response code="404">The institution was not found.</response>
        /// <response code="422">The country or the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateInstitutionProfile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Institution.UpdateInstitutionProfileSummary, Description = InstitutionSwaggerOperationDocs.Institution.UpdateInstitutionProfileDescription)]
        public async Task<IActionResult> UpdateInstitutionProfile([FromForm] InstitutionDTO input)
        {
            return ApiResultArgs(await service.UpdateProfileAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
