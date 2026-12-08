namespace CatholicConnect.JobPortal.API.Controllers.Employer
{
    /// <summary>
    /// The employer profile of the poster's unit (phase JP1a): about text, website and logo. Every action needs a Job Portal token of a current Poster
    /// (PosterAccessFilter); the unit is the one of the token's account, derived by the procedure.
    /// </summary>
    [Authorize]
    [PosterAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Employer.ControllerDescription)]
    public class EmployerController(IEmployerService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the employer profile of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Employer Profile. Request Flow: EmployerController.GetEmployer() -> EmployerService.GetEmployerAsync() -> usp_Employer_Manage ActionId 1.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetEmployer)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Employer.GetEmployerSummary, Description = JobPortalSwaggerOperationDocs.Employer.GetEmployerDescription)]
        public async Task<IActionResult> GetEmployer()
        {
            return ApiResultArgs(await service.GetEmployerAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo on Employer Profile. Request Flow: EmployerController.GetEmployerLogo() -> EmployerService.GetEmployerLogoAsync().
        /// </remarks>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The unit has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetEmployerLogo)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Employer.GetEmployerLogoSummary, Description = JobPortalSwaggerOperationDocs.Employer.GetEmployerLogoDescription)]
        public async Task<IActionResult> GetEmployerLogo()
        {
            return ApiFileResultArgs(await service.GetEmployerLogoAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the about text and website of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Employer Profile. Request Flow: EmployerController.SaveEmployer() -> EmployerService.SaveEmployerAsync() -> usp_Employer_Manage ActionId 2.
        /// Validation Details: EmployerDTOValidator.
        /// </remarks>
        /// <param name="input">The about text and website.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The about text is too long or the website is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.SaveEmployer)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Employer.SaveEmployerSummary, Description = JobPortalSwaggerOperationDocs.Employer.SaveEmployerDescription)]
        public async Task<IActionResult> SaveEmployer([FromBody] EmployerDTO input)
        {
            return ApiResultArgs(await service.SaveEmployerAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the logo of the poster's unit, replacing the one it had.
        /// </summary>
        /// <remarks>
        /// Purpose: Upload Logo of Employer Profile. Request Flow: EmployerController.SaveEmployerLogo() -> EmployerService.SaveEmployerLogoAsync() -> usp_Employer_Manage ActionId 3.
        /// Validation Details: EmployerLogoDTOValidator (JPEG, PNG or WebP by the first bytes and the extension, at most 2 MB).
        /// </remarks>
        /// <param name="input">The image.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The image is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.SaveEmployerLogo)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Employer.SaveEmployerLogoSummary, Description = JobPortalSwaggerOperationDocs.Employer.SaveEmployerLogoDescription)]
        public async Task<IActionResult> SaveEmployerLogo([FromForm] EmployerLogoDTO input)
        {
            return ApiResultArgs(await service.SaveEmployerLogoAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the logo of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Logo of Employer Profile. Request Flow: EmployerController.DeleteEmployerLogo() -> EmployerService.DeleteEmployerLogoAsync() -> usp_Employer_Manage ActionId 3.
        /// </remarks>
        /// <returns>Removed.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Poster.</response>
        /// <response code="404">The unit has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.DeleteEmployerLogo)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Employer.DeleteEmployerLogoSummary, Description = JobPortalSwaggerOperationDocs.Employer.DeleteEmployerLogoDescription)]
        public async Task<IActionResult> DeleteEmployerLogo()
        {
            return ApiResultArgs(await service.DeleteEmployerLogoAsync(), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
