namespace CatholicConnect.Parish.API.Controllers.FamilyTransfer
{
    /// <summary>
    /// API controller for the Transfer Family dialog and the Family History page of the Parish microservice (part of the menu feature "Families"): a family of
    /// the signed-in user's parish moves to another parish of the diocese. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also transfer.
    /// Service Responsibility:
    /// - IFamilyTransferService applies the business rules and returns ResultArgs; the parish and the diocese are the signed-in user's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Families)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyTransfer.ControllerDescription)]
    public class FamilyTransferController(IFamilyTransferService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the parishes and mission parishes of the diocese a family can move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish and Mission Parish selects of the Transfer Family dialog.
        /// Request Flow: Client API GET -> FamilyTransferController.GetTransferOptions() -> IFamilyTransferService.GetTargetsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferService.GetTargetsAsync().
        /// Response Details: Standard ResultArgs holding a list of TransferTargetResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The targets.</returns>
        /// <response code="200">The targets.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetTransferOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.GetTransferOptionsSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.GetTransferOptionsDescription)]
        public async Task<IActionResult> GetTransferOptions()
        {
            return ApiResultArgs(await service.GetTargetsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the transfers of a family of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family History page.
        /// Request Flow: Client API GET -> FamilyTransferController.GetFamilyHistory() -> IFamilyTransferService.GetHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferService.GetHistoryAsync().
        /// Response Details: Standard ResultArgs holding a list of FamilyTransferHistoryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The transfers.</returns>
        /// <response code="200">The transfers.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyHistorySummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyHistoryDescription)]
        public async Task<IActionResult> GetFamilyHistory([FromQuery] int familyId)
        {
            return ApiResultArgs(await service.GetHistoryAsync(familyId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves a family, its members and their sign-in rows to another parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Transfer Family dialog.
        /// Request Flow: Client API POST -> FamilyTransferController.TransferFamily() -> IFamilyTransferService.TransferAsync() -> Database.
        /// Validation Details: FamilyTransferDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferService.TransferAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The family, the target and the feedback.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Transferred.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such family in the parish.</response>
        /// <response code="409">The family or a member code exists in the target parish.</response>
        /// <response code="422">The target parish or mission parish is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.TransferFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.TransferFamilySummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.TransferFamilyDescription)]
        public async Task<IActionResult> TransferFamily([FromBody] FamilyTransferDTO input)
        {
            return ApiResultArgs(await service.TransferAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
