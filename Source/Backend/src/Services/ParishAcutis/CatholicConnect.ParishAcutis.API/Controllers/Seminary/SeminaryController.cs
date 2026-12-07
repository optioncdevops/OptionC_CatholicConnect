namespace CatholicConnect.ParishAcutis.API.Controllers.Seminary
{
    /// <summary>
    /// API controller of the Acutis Seminaries page (menu feature "Seminaries", URD 1.3 and 7.1): every seminary of every diocese and congregation, added with its first
    /// Administrator, edited, activated or deactivated and transferred to another owner. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change.
    /// Service Responsibility:
    /// - ISeminaryService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Seminaries)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Seminary.ControllerDescription)]
    public class SeminaryController(ISeminaryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminaries of every owner.
        /// </summary>
        /// <remarks>
        /// Purpose: The Acutis Seminaries list (server-side paging, search, sort, owner type and status filters).
        /// Request Flow: Client API GET -> SeminaryController.GetSeminaries() -> ISeminaryService.GetSeminaryListAsync() -> Database.
        /// Validation Details: AcutisSeminaryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.GetSeminaryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AcutisSeminaryListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetSeminaries)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.GetSeminariesSummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.GetSeminariesDescription)]
        public async Task<IActionResult> GetSeminaries([FromQuery] AcutisSeminaryQueryDTO query)
        {
            return ApiResultArgs(await service.GetSeminaryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one seminary with its stages and ownership transfers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Seminary form and the seminary details.
        /// Request Flow: Client API GET -> SeminaryController.GetSeminary() -> ISeminaryService.GetSeminaryByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.GetSeminaryByIdAsync().
        /// Response Details: Standard ResultArgs holding an AcutisSeminaryResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The seminary identifier.</param>
        /// <returns>The seminary.</returns>
        /// <response code="200">The seminary.</response>
        /// <response code="400">The identifier is not positive.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetSeminary)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.GetSeminarySummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.GetSeminaryDescription)]
        public async Task<IActionResult> GetSeminary([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSeminaryByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Add, Edit and Transfer Ownership forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The owner, province, Located In Diocese, State and Country selects.
        /// Request Flow: Client API GET -> SeminaryController.GetSeminaryOptions() -> ISeminaryService.GetSeminaryOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.GetSeminaryOptionsAsync().
        /// Response Details: Standard ResultArgs holding an AcutisSeminaryOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The five lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetSeminaryOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.GetSeminaryOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.GetSeminaryOptionsDescription)]
        public async Task<IActionResult> GetSeminaryOptions()
        {
            return ApiResultArgs(await service.GetSeminaryOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary for a diocese or a congregation with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Seminary form.
        /// Request Flow: Client API POST -> SeminaryController.SaveSeminary() -> ISeminaryService.AddSeminaryAsync() -> Database.
        /// Validation Details: AcutisSeminaryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.AddSeminaryAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The owner, the seminary and its Administrator.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name or the Administrator e-mail is already used.</response>
        /// <response code="422">The stages do not fit the type, or the owner is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveSeminary)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.SaveSeminarySummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.SaveSeminaryDescription)]
        public async Task<IActionResult> SaveSeminary([FromBody] AcutisSeminaryDTO input)
        {
            return ApiResultArgs(await service.AddSeminaryAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Seminary form.
        /// Request Flow: Client API PUT -> SeminaryController.UpdateSeminary() -> ISeminaryService.UpdateSeminaryAsync() -> Database.
        /// Validation Details: AcutisSeminaryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.UpdateSeminaryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such seminary.</response>
        /// <response code="409">The name is already used.</response>
        /// <response code="422">The stages do not fit the type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateSeminary)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.UpdateSeminarySummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.UpdateSeminaryDescription)]
        public async Task<IActionResult> UpdateSeminary([FromBody] AcutisSeminaryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateSeminaryAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Activates or deactivates a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: Client API PUT -> SeminaryController.SetSeminaryStatus() -> ISeminaryService.SetSeminaryStatusAsync() -> Database.
        /// Validation Details: AcutisSeminaryStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.SetSeminaryStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.SetSeminaryStatus)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.SetSeminaryStatusSummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.SetSeminaryStatusDescription)]
        public async Task<IActionResult> SetSeminaryStatus([FromBody] AcutisSeminaryStatusDTO input)
        {
            return ApiResultArgs(await service.SetSeminaryStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Moves a seminary to another diocese or congregation and records the transfer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Transfer Ownership form.
        /// Request Flow: Client API PUT -> SeminaryController.TransferSeminaryOwnership() -> ISeminaryService.TransferSeminaryOwnershipAsync() -> Database.
        /// Validation Details: AcutisSeminaryTransferDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminaryService.TransferSeminaryOwnershipAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The seminary, the new owner, the reason and the effective date.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such seminary.</response>
        /// <response code="409">The seminary already belongs to this owner.</response>
        /// <response code="422">The owner is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.TransferSeminaryOwnership)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Seminary.TransferSeminaryOwnershipSummary, Description = ParishAcutisSwaggerOperationDocs.Seminary.TransferSeminaryOwnershipDescription)]
        public async Task<IActionResult> TransferSeminaryOwnership([FromBody] AcutisSeminaryTransferDTO input)
        {
            return ApiResultArgs(await service.TransferSeminaryOwnershipAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
