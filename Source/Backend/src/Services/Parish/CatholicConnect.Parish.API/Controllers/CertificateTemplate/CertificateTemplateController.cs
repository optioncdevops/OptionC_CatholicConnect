namespace CatholicConnect.Parish.API.Controllers.CertificateTemplate
{
    /// <summary>
    /// API controller for the Report Settings page of the Parish microservice (menu feature "Report Settings"): the certificate templates of each sacrament
    /// and the one the signed-in user's parish prints. The list and the save need the right on Report Settings (Read Only may read, Read/Write may also save);
    /// GetSelectedCertificateTemplates needs only a signed-in user, because the certificate pages of users without that right read it (template codes, no personal data).
    /// Service Responsibility:
    /// - ICertificateTemplateService applies the rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    /// <param name="service">The certificate template service.</param>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CertificateTemplate.ControllerDescription)]
    public class CertificateTemplateController(ICertificateTemplateService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every certificate template with the one the parish prints marked.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Report Settings page.
        /// Request Flow: Client API GET -> CertificateTemplateController.GetCertificateTemplates() -> ICertificateTemplateService.GetTemplatesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Report Settings.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.GetTemplatesAsync().
        /// Response Details: Standard ResultArgs holding a List of CertificateTemplateResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The templates.</returns>
        /// <response code="200">The templates.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateTemplates)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplatesSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplatesDescription)]
        public async Task<IActionResult> GetCertificateTemplates()
        {
            return ApiResultArgs(await service.GetTemplatesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the template code the parish prints each sacrament's certificate with.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate pages add the code to the Report API URL.
        /// Request Flow: Client API GET -> CertificateTemplateController.GetSelectedCertificateTemplates() -> ICertificateTemplateService.GetSelectedTemplatesAsync() -> Database.
        /// Validation Details: A signed-in user only (deliberately no feature right, see the class comment).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.GetSelectedTemplatesAsync().
        /// Response Details: Standard ResultArgs holding a List of SelectedCertificateTemplateResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The selected codes.</returns>
        /// <response code="200">The codes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSelectedCertificateTemplates)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.GetSelectedCertificateTemplatesSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.GetSelectedCertificateTemplatesDescription)]
        public async Task<IActionResult> GetSelectedCertificateTemplates()
        {
            return ApiResultArgs(await service.GetSelectedTemplatesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the preview image of a certificate template as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the image on a template tile of the Report Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> CertificateTemplateController.GetCertificateTemplateImage() -> ICertificateTemplateService.GetTemplateImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Report Settings.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.GetTemplateImageAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The template identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No image, or a template of another parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateTemplateImage)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateImageSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateImageDescription)]
        public async Task<IActionResult> GetCertificateTemplateImage([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetTemplateImageAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom certificate template of the parish with its preview image.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save action of the Add Template page of Report Settings.
        /// Request Flow: Client API POST (multipart) -> CertificateTemplateController.SaveCustomCertificateTemplate() -> ICertificateTemplateService.AddCustomTemplateAsync() -> File folder and Database.
        /// Validation Details: CustomCertificateTemplateDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.AddCustomTemplateAsync().
        /// Response Details: Standard ResultArgs holding the new template id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The sacrament, name, description and image.</param>
        /// <returns>The new template identifier.</returns>
        /// <response code="201">Saved Successfully.</response>
        /// <response code="400">The form is invalid or the image is missing, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="409">The parish already has a template of that name for the sacrament.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCustomCertificateTemplate)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.SaveCustomCertificateTemplateSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.SaveCustomCertificateTemplateDescription)]
        public async Task<IActionResult> SaveCustomCertificateTemplate([FromForm] CustomCertificateTemplateDTO input)
        {
            return ApiResultArgs(await service.AddCustomTemplateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the template the parish prints one sacrament's certificate with.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save action of a sacrament card on the Report Settings page.
        /// Request Flow: Client API PUT -> CertificateTemplateController.SaveCertificateTemplate() -> ICertificateTemplateService.SaveTemplateAsync() -> Database.
        /// Validation Details: CertificateTemplateDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a PUT needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.SaveTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Updated Successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="422">The template is not available for the sacrament.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SaveCertificateTemplate)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.SaveCertificateTemplateSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.SaveCertificateTemplateDescription)]
        public async Task<IActionResult> SaveCertificateTemplate([FromBody] CertificateTemplateDTO input)
        {
            return ApiResultArgs(await service.SaveTemplateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom certificate template of the parish and its preview image.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a custom template tile on the Report Settings page.
        /// Request Flow: Client API DELETE -> CertificateTemplateController.DeleteCustomCertificateTemplate() -> ICertificateTemplateService.DeleteCustomTemplateAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Report Settings.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.DeleteCustomTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The template identifier.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Deleted Successfully.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such custom template in the parish (a catalog layout cannot be deleted).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCustomCertificateTemplate)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.DeleteCustomCertificateTemplateSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.DeleteCustomCertificateTemplateDescription)]
        public async Task<IActionResult> DeleteCustomCertificateTemplate([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCustomTemplateAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
