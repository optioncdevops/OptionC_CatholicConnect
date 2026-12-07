namespace CatholicConnect.Seminary.API.Controllers.Seminarian
{
    /// <summary>
    /// API controller of Seminarians (feature 3; URD 4.1, 7.4, 8.5, 8.8, 10.1): the list and profiles of the seminarians the caller may see, the lists of the pages, Change Status and the
    /// papers of a profile. Every action needs a Seminary Portal token with an entered seminary and the right on the feature; Change Status also needs the Formation Decisions group.
    /// Service Responsibility:
    /// - ISeminarianService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Seminarians)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Seminarian.ControllerDescription)]
    public class SeminarianController(ISeminarianService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the seminarians the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminarians list (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> SeminarianController.GetSeminarians() -> ISeminarianService.GetListAsync() -> Database.
        /// Validation Details: SeminarianQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Seminarians.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminarianService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SeminarianListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSeminarians)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Seminarian.GetSeminariansSummary, Description = SeminarySwaggerOperationDocs.Seminarian.GetSeminariansDescription)]
        public async Task<IActionResult> GetSeminarians([FromQuery] SeminarianQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the profile of one seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: The profile page.
        /// Request Flow: Client API GET -> SeminarianController.GetSeminarian() -> ISeminarianService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Seminarians; who sees whom is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminarianService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a SeminarianDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The seminarian.</param>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="403">No right on the feature, or not one of the caller's seminarians.</response>
        /// <response code="404">Not a seminarian of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSeminarian)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Seminarian.GetSeminarianSummary, Description = SeminarySwaggerOperationDocs.Seminarian.GetSeminarianDescription)]
        public async Task<IActionResult> GetSeminarian(int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Seminarians pages.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the Change Status form.
        /// Request Flow: Client API GET -> SeminarianController.GetSeminarianLookups() -> ISeminarianService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Seminarians.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminarianService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding a SeminarianLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSeminarianLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Seminarian.GetSeminarianLookupsSummary, Description = SeminarySwaggerOperationDocs.Seminarian.GetSeminarianLookupsDescription)]
        public async Task<IActionResult> GetSeminarianLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Downloads one paper of a seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download from the profile.
        /// Request Flow: Client API GET -> SeminarianController.GetSeminarianDocument() -> ISeminarianService.GetDocumentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on Seminarians; Full access and the Confidential Documents right are checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminarianService.GetDocumentAsync().
        /// Response Details: The file (its content type and file name) with status 200, or a ResultArgs with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The seminarian.</param>
        /// <param name="documentId">The document.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature, no full access, or a confidential paper without the Confidential Documents right.</response>
        /// <response code="404">Not a paper of the seminarian, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSeminarianDocument)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Seminarian.GetSeminarianDocumentSummary, Description = SeminarySwaggerOperationDocs.Seminarian.GetSeminarianDocumentDescription)]
        public async Task<IActionResult> GetSeminarianDocument(int id, int documentId)
        {
            return ApiFileResultArgs(await service.GetDocumentAsync(id, documentId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Records a change of status of a seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Status.
        /// Request Flow: Client API PUT -> SeminarianController.ChangeSeminarianStatus() -> ISeminarianService.ChangeStatusAsync() -> Database.
        /// Validation Details: ChangeStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Seminarians and the Formation Decisions group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISeminarianService.ChangeStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The change.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The status was changed and the sponsor notified.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Formation Decisions group.</response>
        /// <response code="404">Not a seminarian of the seminary.</response>
        /// <response code="422">The change, date or reason is not possible now.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Seminarians, Group = PermissionGroup.FormationDecisions)]
        [ActionName(ApiActionName.Seminary.ChangeSeminarianStatus)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Seminarian.ChangeSeminarianStatusSummary, Description = SeminarySwaggerOperationDocs.Seminarian.ChangeSeminarianStatusDescription)]
        public async Task<IActionResult> ChangeSeminarianStatus([FromBody] ChangeStatusDTO input)
        {
            return ApiResultArgs(await service.ChangeStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
