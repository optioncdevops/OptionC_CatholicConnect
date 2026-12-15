namespace CatholicConnect.Diocese.API.Controllers.CertificateTemplate
{
    /// <summary>
    /// API controller for the Report Settings page of the Diocese microservice (menu feature "Report Settings", script 910): the certificate templates of each
    /// sacrament (the built-in layouts and the diocese's own designs, with their banners), the diocese templates created, edited and deleted there, and the
    /// template the diocese sets for all its parishes (each parish then prints with it, marked "Set By Diocese", until it picks another one). A diocese
    /// template's layout is designed and saved in the Report API designer, not here. Every action needs the right on Report Settings: Read Only may read,
    /// Read/Write may also change.
    /// Service Responsibility:
    /// - ICertificateTemplateService applies the rules, stores the banner files and returns ResultArgs; the diocese and the user are the signed-in user's, never a value of the request.
    /// </summary>
    /// <param name="service">The certificate template service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReportSettings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CertificateTemplate.ControllerDescription)]
    public class CertificateTemplateController(ICertificateTemplateService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every certificate template the diocese sees with the ones set for all its parishes marked.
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
        [ActionName(ApiActionName.Diocese.GetCertificateTemplates)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplatesSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplatesDescription)]
        public async Task<IActionResult> GetCertificateTemplates()
        {
            return ApiResultArgs(await service.GetTemplatesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the banner image of one of the diocese's own templates as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The picture of a diocese template's tile on the Report Settings page; the browser never receives a file path.
        /// Request Flow: Client API GET -> CertificateTemplateController.GetCertificateTemplateBanner() -> ICertificateTemplateService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Report Settings (Read Only may read).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The diocese template.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such template of the diocese, or no banner.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCertificateTemplateBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateBannerSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.GetCertificateTemplateBannerDescription)]
        public async Task<IActionResult> GetCertificateTemplateBanner([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a diocese template for one sacrament, blank or as an independent copy of a template the diocese sees, with an optional banner.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the Report Settings page; the page then opens the template in the designer.
        /// Request Flow: Client API POST (multipart) -> CertificateTemplateController.CreateCertificateTemplate() -> ICertificateTemplateService.CreateTemplateAsync() -> Database and file folder.
        /// Validation Details: CertificateTemplateCreateDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a POST needs write).
        /// Business Logic: None at the controller level; delegates to the service layer (a copy without an uploaded banner gets a copy of the source's banner).
        /// Service Interaction: Calls ICertificateTemplateService.CreateTemplateAsync().
        /// Response Details: Standard ResultArgs holding the new template's Id and Code with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description, the template to copy (or none) and the banner (or none).</param>
        /// <returns>The API's message and the new template.</returns>
        /// <response code="201">Saved Successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="409">The name is already used for the sacrament.</response>
        /// <response code="422">The template to copy is not available for the sacrament.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.CreateCertificateTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.CreateCertificateTemplateSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.CreateCertificateTemplateDescription)]
        public async Task<IActionResult> CreateCertificateTemplate([FromForm] CertificateTemplateCreateDTO input)
        {
            return ApiResultArgs(await service.CreateTemplateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the name and description of one of the diocese's own templates and replaces or removes its banner.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a diocese template on the Report Settings page (the banner is part of the Edit dialog).
        /// Request Flow: Client API PUT (multipart) -> CertificateTemplateController.UpdateCertificateTemplate() -> ICertificateTemplateService.UpdateTemplateAsync() -> Database and file folder.
        /// Validation Details: CertificateTemplateUpdateDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a PUT needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.UpdateTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The diocese template, its name, description, new banner (or none) and whether the banner is removed.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Updated Successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the diocese (a built-in template cannot be edited).</response>
        /// <response code="409">The name is already used for the sacrament.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCertificateTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.UpdateCertificateTemplateSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.UpdateCertificateTemplateDescription)]
        public async Task<IActionResult> UpdateCertificateTemplate([FromForm] CertificateTemplateUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateTemplateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets a template for all the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set For All Parishes action of a template on the Report Settings page.
        /// Request Flow: Client API PUT -> CertificateTemplateController.SetCertificateTemplateForAllParishes() -> ICertificateTemplateService.SetForAllParishesAsync() -> Database.
        /// Validation Details: CertificateTemplateForAllParishesDTOValidator (400 before the action); FeatureAccessFilter checks Read/Write on Report Settings (a PUT needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.SetForAllParishesAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The template.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Updated Successfully.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The diocese no longer exists.</response>
        /// <response code="422">The template is not available for the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SetCertificateTemplateForAllParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.SetCertificateTemplateForAllParishesSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.SetCertificateTemplateForAllParishesDescription)]
        public async Task<IActionResult> SetCertificateTemplateForAllParishes([FromBody] CertificateTemplateForAllParishesDTO input)
        {
            return ApiResultArgs(await service.SetForAllParishesAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the diocese's own templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of a diocese template on the Report Settings page.
        /// Request Flow: Client API DELETE -> CertificateTemplateController.DeleteCertificateTemplate() -> ICertificateTemplateService.DeleteTemplateAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Report Settings (a DELETE needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.DeleteTemplateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The diocese template.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Deleted Successfully.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such template of the diocese (a built-in template cannot be deleted).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCertificateTemplate)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.DeleteCertificateTemplateSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.DeleteCertificateTemplateDescription)]
        public async Task<IActionResult> DeleteCertificateTemplate([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteTemplateAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Stops setting a template for all the parishes of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stop Setting For All Parishes action of a template on the Report Settings page.
        /// Request Flow: Client API DELETE -> CertificateTemplateController.ClearCertificateTemplateForAllParishes() -> ICertificateTemplateService.ClearForAllParishesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Report Settings (a DELETE needs write).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateTemplateService.ClearForAllParishesAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The template that is set for all parishes.</param>
        /// <returns>The API's message.</returns>
        /// <response code="200">Updated Successfully.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The template is not set for all parishes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.ClearCertificateTemplateForAllParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CertificateTemplate.ClearCertificateTemplateForAllParishesSummary, Description = DioceseSwaggerOperationDocs.CertificateTemplate.ClearCertificateTemplateForAllParishesDescription)]
        public async Task<IActionResult> ClearCertificateTemplateForAllParishes([FromQuery] int id)
        {
            return ApiResultArgs(await service.ClearForAllParishesAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
