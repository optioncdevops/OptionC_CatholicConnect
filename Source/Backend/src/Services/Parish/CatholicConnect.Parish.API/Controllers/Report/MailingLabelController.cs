namespace CatholicConnect.Parish.API.Controllers.Report
{
    /// <summary>
    /// API controller for the mailing labels of the Parish microservice (menu feature "Mailing Labels", 71; decision P75). Every action needs a signed-in user
    /// with a right on the feature (reading is the only action); the parish is the token's (the legacy controller was anonymous, took the parish from the browser
    /// and wrote a PDF of the addresses to a public folder).
    /// Service Responsibility:
    /// - IMailingLabelService returns ResultArgs with the labels; the browser lays them out on Avery 5160 sheets and prints them.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MailingLabels)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MailingLabel.ControllerDescription)]
    public class MailingLabelController(IMailingLabelService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the mailing labels of a target in a format.
        /// </summary>
        /// <remarks>
        /// Purpose: The Generate Labels button of the Mailing Labels page.
        /// Request Flow: Client API GET -> MailingLabelController.GetMailingLabels() -> IMailingLabelService.GetMailingLabelsAsync() -> Database.
        /// Validation Details: MailingLabelQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on feature 71.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMailingLabelService.GetMailingLabelsAsync().
        /// Response Details: Standard ResultArgs holding the list of MailingLabelResult with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="query">The target and the format.</param>
        /// <returns>The labels.</returns>
        /// <response code="200">The labels, sorted by the name.</response>
        /// <response code="400">The target or the format is unknown, or a family format was asked for a target without families.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="422">More labels than one print holds.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMailingLabels)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MailingLabel.GetMailingLabelsSummary, Description = ParishSwaggerOperationDocs.MailingLabel.GetMailingLabelsDescription)]
        public async Task<IActionResult> GetMailingLabels([FromQuery] MailingLabelQueryDTO query)
        {
            return ApiResultArgs(await service.GetMailingLabelsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
