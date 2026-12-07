namespace CatholicConnect.Parish.API.Controllers.CertificateTemplate
{
    /// <summary>
    /// API controller for the Report Settings page of the Parish microservice (menu feature "Report Settings"): the certificate templates of each sacrament
    /// (the built-in layouts and the parish's own designs), the one the signed-in user's parish prints, and the parish templates created, renamed and deleted
    /// there. A parish template's layout is designed and saved in the Report API designer, not here. The list, the save, the create, the rename and the delete
    /// need the right on Report Settings (Read Only may read, Read/Write may also change); GetCertificateTemplateOptions needs only a signed-in user, because
    /// the certificate pages of users without that right read it (template names and codes, no personal data).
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
        /// Returns every certificate template the parish can use with the one it prints marked.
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
        /// Returns the templates a certificate can be printed with and the one the parish prints by default.
        /// </summary>
        /// <remarks>
        /// Purpose: The template choice of the certificate pages, which preview the person's certificate in the chosen template before it is printed.
        /// Request Flow: Client API GET -> CertificateTemplateController.GetCertificateTemplateOptions() -> ICertificateTemplateService.GetTemplateOptionsAsync() -> Database.
        /// Validation Details: A signed-in user only (deliberately no feature right, see the class comment).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.GetTemplateOptionsAsync().
        /// Response Details: Standard ResultArgs holding a List of CertificateTemplateResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The templates.</returns>
        /// <response code="200">The templates.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateTemplateOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateOptionsSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateOptionsDescription)]
        public async Task<IActionResult> GetCertificateTemplateOptions()
        {
            return ApiResultArgs(await service.GetTemplateOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the banner image of one of the parish's own templates as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The picture of a parish template's tile on the Report Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> CertificateTemplateController.GetCertificateTemplateBanner() -> ICertificateTemplateService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Report Settings (Read Only may read).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such template of the parish, or no banner.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateTemplateBanner)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateBannerSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateBannerDescription)]
        public async Task<IActionResult> GetCertificateTemplateBanner([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a parish template for one sacrament, blank or as an independent copy of a template the parish can use.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the Report Settings page; the page then opens the template in the designer.
        /// Request Flow: Client API POST -> CertificateTemplateController.CreateCertificateTemplate() -> ICertificateTemplateService.CreateTemplateAsync() -> Database.
        /// Validation Details: CertificateTemplateCreateDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a POST needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.CreateTemplateAsync().
        /// Response Details: Standard ResultArgs holding the new template's Id and Code with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The API's message and the new template.</returns>
        /// <response code="201">Saved Successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="409">The name is already used for the sacrament.</response>
        /// <response code="422">The template to copy is not available for the sacrament.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.CreateCertificateTemplate)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.CreateCertificateTemplateSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.CreateCertificateTemplateDescription)]
        public async Task<IActionResult> CreateCertificateTemplate([FromBody] CertificateTemplateCreateDTO input)
        {
            return ApiResultArgs(await service.CreateTemplateAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads the banner image of one of the parish's own templates, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Banner action of a parish template on the Report Settings page.
        /// Request Flow: Client API POST (multipart) -> CertificateTemplateController.UploadCertificateTemplateBanner() -> ICertificateTemplateService.UploadBannerAsync() -> File folder and Database.
        /// Validation Details: CertificateTemplateBannerDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a POST needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.UploadBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The parish template and the image.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Updated Successfully.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the parish (a built-in template has no banner).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadCertificateTemplateBanner)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.UploadCertificateTemplateBannerSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.UploadCertificateTemplateBannerDescription)]
        public async Task<IActionResult> UploadCertificateTemplateBanner([FromForm] CertificateTemplateBannerDTO input)
        {
            return ApiResultArgs(await service.UploadBannerAsync(input), APIHttpType.HttpPost);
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

        /// <summary>
        /// Changes the name and description of one of the parish's own templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a parish template on the Report Settings page.
        /// Request Flow: Client API PUT -> CertificateTemplateController.UpdateCertificateTemplate() -> ICertificateTemplateService.UpdateTemplateAsync() -> Database.
        /// Validation Details: CertificateTemplateUpdateDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a PUT needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.UpdateTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The parish template, its name and description.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Updated Successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the parish (a built-in template cannot be renamed).</response>
        /// <response code="409">The name is already used for the sacrament.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateCertificateTemplate)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.UpdateCertificateTemplateSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.UpdateCertificateTemplateDescription)]
        public async Task<IActionResult> UpdateCertificateTemplate([FromBody] CertificateTemplateUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateTemplateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the parish's own templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of a parish template on the Report Settings page.
        /// Request Flow: Client API DELETE -> CertificateTemplateController.DeleteCertificateTemplate() -> ICertificateTemplateService.DeleteTemplateAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Report Settings (a DELETE needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.DeleteTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Deleted Successfully.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the parish (a built-in template cannot be deleted).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCertificateTemplate)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.DeleteCertificateTemplateSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.DeleteCertificateTemplateDescription)]
        public async Task<IActionResult> DeleteCertificateTemplate([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteTemplateAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the banner image of one of the parish's own templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner action of a parish template on the Report Settings page.
        /// Request Flow: Client API DELETE -> CertificateTemplateController.RemoveCertificateTemplateBanner() -> ICertificateTemplateService.RemoveBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Report Settings (a DELETE needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.RemoveBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Deleted Successfully.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the parish, or no banner.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.RemoveCertificateTemplateBanner)]
        [FeatureAccess(ParishFeature.ReportSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateTemplate.RemoveCertificateTemplateBannerSummary, Description = ParishSwaggerOperationDocs.CertificateTemplate.RemoveCertificateTemplateBannerDescription)]
        public async Task<IActionResult> RemoveCertificateTemplateBanner([FromQuery] int id)
        {
            return ApiResultArgs(await service.RemoveBannerAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
