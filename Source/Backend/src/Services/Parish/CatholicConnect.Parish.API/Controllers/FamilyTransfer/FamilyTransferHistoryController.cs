namespace CatholicConnect.Parish.API.Controllers.FamilyTransfer
{
    /// <summary>
    /// API controller of the Transfer History of a family (the Family History page of Families, menu feature 5, script 855, phase 16 step E): every transfer
    /// request of the family and every direct transfer made before the workflow. Every action needs a signed-in user with the right on Families; a Member (role
    /// 10) is refused by the service.
    /// Service Responsibility:
    /// - IFamilyTransferRequestService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Families)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyTransferHistory.ControllerDescription)]
    public class FamilyTransferHistoryController(IFamilyTransferRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Transfer History of a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer History section of the Family History page.
        /// Request Flow: Client API GET -> FamilyTransferHistoryController.GetFamilyTransferHistory() -> IFamilyTransferRequestService.GetFamilyHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.GetFamilyHistoryAsync().
        /// Response Details: Standard ResultArgs holding a list of FamilyTransferRecordResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="familyId">The family.</param>
        /// <returns>The movements.</returns>
        /// <response code="200">The movements.</response>
        /// <response code="403">No right on the feature, or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyTransferHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransferHistory.GetFamilyTransferHistorySummary, Description = ParishSwaggerOperationDocs.FamilyTransferHistory.GetFamilyTransferHistoryDescription)]
        public async Task<IActionResult> GetFamilyTransferHistory([FromQuery] int familyId)
        {
            return ApiResultArgs(await service.GetFamilyHistoryAsync(familyId), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
