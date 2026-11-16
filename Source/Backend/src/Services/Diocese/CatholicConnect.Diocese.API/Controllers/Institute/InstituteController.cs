namespace CatholicConnect.Diocese.API.Controllers.Institute
{
    /// <summary>
    /// API controller for the institutes of the signed-in user's diocese in the Diocese microservice (menu feature "Institutes").
    /// Service Responsibility:
    /// - IInstituteService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Institutes)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Institute.ControllerDescription)]
    public class InstituteController(IInstituteService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's institutes.
        /// </summary>
        /// <remarks>
        /// Purpose: The institute list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> InstituteController.GetInstitutes() -> IInstituteService.GetInstituteListAsync() -> Database.
        /// Validation Details: InstituteQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstituteService.GetInstituteListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstituteSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitutes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institute.GetInstitutesSummary, Description = DioceseSwaggerOperationDocs.Institute.GetInstitutesDescription)]
        public async Task<IActionResult> GetInstitutes([FromQuery] InstituteQueryDTO query)
        {
            return ApiResultArgs(await service.GetInstituteListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute edit form.
        /// Request Flow: Client API GET -> InstituteController.GetInstitute() -> IInstituteService.GetInstituteByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstituteService.GetInstituteByIdAsync().
        /// Response Details: Standard ResultArgs holding an InstituteResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>The institute.</returns>
        /// <response code="200">The institute.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such institute in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitute)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institute.GetInstituteSummary, Description = DioceseSwaggerOperationDocs.Institute.GetInstituteDescription)]
        public async Task<IActionResult> GetInstitute([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetInstituteByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institute to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> InstituteController.SaveInstitute() -> IInstituteService.AddInstituteAsync() -> Database.
        /// Validation Details: InstituteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstituteService.AddInstituteAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The values of the new institute.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The id or the name is already used in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveInstitute)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institute.SaveInstituteSummary, Description = DioceseSwaggerOperationDocs.Institute.SaveInstituteDescription)]
        public async Task<IActionResult> SaveInstitute([FromBody] InstituteDTO input)
        {
            return ApiResultArgs(await service.AddInstituteAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> InstituteController.UpdateInstitute() -> IInstituteService.UpdateInstituteAsync() -> Database.
        /// Validation Details: InstituteUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstituteService.UpdateInstituteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such institute in the diocese.</response>
        /// <response code="409">The id or the name is already used in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateInstitute)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institute.UpdateInstituteSummary, Description = DioceseSwaggerOperationDocs.Institute.UpdateInstituteDescription)]
        public async Task<IActionResult> UpdateInstitute([FromBody] InstituteUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateInstituteAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> InstituteController.DeleteInstitute() -> IInstituteService.DeleteInstituteAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstituteService.DeleteInstituteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such institute in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteInstitute)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institute.DeleteInstituteSummary, Description = DioceseSwaggerOperationDocs.Institute.DeleteInstituteDescription)]
        public async Task<IActionResult> DeleteInstitute([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteInstituteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
