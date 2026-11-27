namespace CatholicConnect.ParishAcutis.API.Controllers.Organization
{
    /// <summary>
    /// API controller of the organisation logo images for Donor's server (owner decision 2026-11-26: the logo is uploaded in the Acutis portal and shown by Donor on its
    /// Subscribe page). The class is [Authorize] so any future action is closed by default; its one action is anonymous on purpose: Donor's server has no Acutis sign-in, and a logo is shown publicly on that page anyway. It returns only the image of
    /// the organisation asked for (or 404), never a file name, a path or other data, and it has no write action. It is not rate limited: Donor's server is one client
    /// that asks for one logo per organisation card.
    /// Service Responsibility:
    /// - IOrganizationService.GetPublicOrganizationLogoAsync reads the file under this service's file root.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.OrganizationLogo.ControllerDescription)]
    public class OrganizationLogoController(IOrganizationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns only the logo image of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor's server fetches the logos uploaded in the Acutis portal to show them on its Subscribe page.
        /// Request Flow: Donor API GET -> OrganizationLogoController.GetOrganizationLogoImage() -> IOrganizationService.GetPublicOrganizationLogoAsync() -> Database (optionccom_ed) and file.
        /// Validation Details: None at the controller level (the service refuses an id that is not positive).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationService.GetPublicOrganizationLogoAsync().
        /// Response Details: The image file with status 200, or 400, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="400">The id is not positive.</response>
        /// <response code="404">The organisation has no logo uploaded in the Acutis portal.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [AllowAnonymous]
        [ActionName(ApiActionName.ParishAcutis.GetOrganizationLogoImage)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationLogo.GetOrganizationLogoImageSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationLogo.GetOrganizationLogoImageDescription)]
        public async Task<IActionResult> GetOrganizationLogoImage([FromQuery] int organizationId)
        {
            return ApiFileResultArgs(await service.GetPublicOrganizationLogoAsync(organizationId), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
