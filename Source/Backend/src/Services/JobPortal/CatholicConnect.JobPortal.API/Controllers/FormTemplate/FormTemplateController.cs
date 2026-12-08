namespace CatholicConnect.JobPortal.API.Controllers.FormTemplate
{
    /// <summary>
    /// The application form templates of the poster's unit (phase JP1b): the list, one template, add, edit and delete. Every action needs a Job Portal token of a
    /// current Poster (PosterAccessFilter); each procedure action is scoped to the poster's unit.
    /// </summary>
    [Authorize]
    [PosterAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.FormTemplate.ControllerDescription)]
    public class FormTemplateController(IFormTemplateService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the form templates of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Form Templates and the template picker of the Application Form step. Request Flow: FormTemplateController.GetFormTemplates() ->
        /// FormTemplateService.GetFormTemplatesAsync() -> usp_FormTemplate_Manage ActionId 5.
        /// Validation Details: FormTemplateQueryDTOValidator (paging, search, a sort column of Name or UpdatedAt).
        /// </remarks>
        /// <param name="query">The paging, name search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetFormTemplates)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.FormTemplate.GetFormTemplatesSummary, Description = JobPortalSwaggerOperationDocs.FormTemplate.GetFormTemplatesDescription)]
        public async Task<IActionResult> GetFormTemplates([FromQuery] FormTemplateQueryDTO query)
        {
            return ApiResultArgs(await service.GetFormTemplatesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one form template of the poster's unit with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Template and Use Template. Request Flow: FormTemplateController.GetFormTemplate() -> FormTemplateService.GetFormTemplateAsync() ->
        /// usp_FormTemplate_Manage ActionId 4.
        /// </remarks>
        /// <param name="id">The template id.</param>
        /// <returns>The template.</returns>
        /// <response code="200">The template.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such template in the poster's unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetFormTemplate)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.FormTemplate.GetFormTemplateSummary, Description = JobPortalSwaggerOperationDocs.FormTemplate.GetFormTemplateDescription)]
        public async Task<IActionResult> GetFormTemplate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetFormTemplateAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new form template of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Template and Save as Template. Request Flow: FormTemplateController.SaveFormTemplate() -> FormTemplateService.SaveFormTemplateAsync()
        /// -> usp_FormTemplate_Manage ActionId 1.
        /// Validation Details: FormTemplateDTOValidator.
        /// </remarks>
        /// <param name="input">The name, modes and questions.</param>
        /// <returns>The new template id.</returns>
        /// <response code="201">Saved; the new template id.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="409">A template of the unit already has this name.</response>
        /// <response code="413">The body is larger than FormLimits.RequestMaxBytes.</response>
        /// <response code="422">The form breaks a rule checked by the database.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(FormLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveFormTemplate)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.FormTemplate.SaveFormTemplateSummary, Description = JobPortalSwaggerOperationDocs.FormTemplate.SaveFormTemplateDescription)]
        public async Task<IActionResult> SaveFormTemplate([FromBody] FormTemplateDTO input)
        {
            return ApiResultArgs(await service.SaveFormTemplateAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a form template of the poster's unit and replaces its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Edit Template. Request Flow: FormTemplateController.UpdateFormTemplate() -> FormTemplateService.UpdateFormTemplateAsync() ->
        /// usp_FormTemplate_Manage ActionId 2.
        /// Validation Details: FormTemplateUpdateDTOValidator.
        /// </remarks>
        /// <param name="input">The template id, name, modes and questions.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such template in the poster's unit.</response>
        /// <response code="409">Another template of the unit already has this name.</response>
        /// <response code="413">The body is larger than FormLimits.RequestMaxBytes.</response>
        /// <response code="422">The form breaks a rule checked by the database.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(FormLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.UpdateFormTemplate)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.FormTemplate.UpdateFormTemplateSummary, Description = JobPortalSwaggerOperationDocs.FormTemplate.UpdateFormTemplateDescription)]
        public async Task<IActionResult> UpdateFormTemplate([FromBody] FormTemplateUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateFormTemplateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a form template of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of Form Templates. Request Flow: FormTemplateController.DeleteFormTemplate() -> FormTemplateService.DeleteFormTemplateAsync() ->
        /// usp_FormTemplate_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The template id.</param>
        /// <returns>Deleted.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">No such template in the poster's unit.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.DeleteFormTemplate)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.FormTemplate.DeleteFormTemplateSummary, Description = JobPortalSwaggerOperationDocs.FormTemplate.DeleteFormTemplateDescription)]
        public async Task<IActionResult> DeleteFormTemplate([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteFormTemplateAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
