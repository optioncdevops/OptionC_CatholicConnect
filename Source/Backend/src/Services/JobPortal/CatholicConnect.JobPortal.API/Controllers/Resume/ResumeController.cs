namespace CatholicConnect.JobPortal.API.Controllers.Resume
{
    /// <summary>
    /// The résumés of the signed-in Job Seeker (phase JP3, PHASE.md D3-7): up to five PDF, DOC or DOCX files of at most 5 MB, stored under
    /// Doc_BasePath\Seekers\Resumes. Every action needs a Job Portal token of a current Job Seeker (SeekerAccessFilter); a résumé is always one of the token's account.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Resume.ControllerDescription)]
    public class ResumeController(IResumeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the résumés of the signed-in Job Seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: My Résumés. Request Flow: ResumeController.GetResumes() -> ResumeService.GetResumesAsync() -> usp_Resume_Manage ActionId 5.
        /// </remarks>
        /// <returns>The résumés, the default first.</returns>
        /// <response code="200">The list.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetResumes)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Resume.GetResumesSummary, Description = JobPortalSwaggerOperationDocs.Resume.GetResumesDescription)]
        public async Task<IActionResult> GetResumes()
        {
            return ApiResultArgs(await service.GetResumesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one résumé file of the signed-in Job Seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Download of My Résumés. Request Flow: ResumeController.GetResumeFile() -> ResumeService.GetResumeFileAsync() -> usp_Resume_Manage ActionId 4.
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>The file, named "{name}.{ext}".</returns>
        /// <response code="200">The file.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such résumé of the account, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetResumeFile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Resume.GetResumeFileSummary, Description = JobPortalSwaggerOperationDocs.Resume.GetResumeFileDescription)]
        public async Task<IActionResult> GetResumeFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetResumeFileAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new résumé.
        /// </summary>
        /// <remarks>
        /// Purpose: Upload Résumé of My Résumés. Request Flow: ResumeController.UploadResume() -> ResumeService.UploadResumeAsync() -> usp_Resume_Manage ActionId 1.
        /// Validation Details: ResumeUploadDTOValidator (a file that is not empty, the display name); the size and the type by content are checked by the service.
        /// </remarks>
        /// <param name="input">The file and the optional display name.</param>
        /// <returns>The new id.</returns>
        /// <response code="201">Saved, with the new id.</response>
        /// <response code="400">No file, or the name is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="409">The account already keeps five résumés.</response>
        /// <response code="413">The file is larger than 5 MB.</response>
        /// <response code="415">The file is not a PDF, DOC or DOCX by its extension and first bytes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [RequestSizeLimit(ResumeLimits.RequestMaxBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = ResumeLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.UploadResume)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Resume.UploadResumeSummary, Description = JobPortalSwaggerOperationDocs.Resume.UploadResumeDescription)]
        public async Task<IActionResult> UploadResume([FromForm] ResumeUploadDTO input)
        {
            return ApiResultArgs(await service.UploadResumeAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the display name of a résumé.
        /// </summary>
        /// <remarks>
        /// Purpose: Rename of My Résumés. Request Flow: ResumeController.RenameResume() -> ResumeService.RenameResumeAsync() -> usp_Resume_Manage ActionId 2.
        /// Validation Details: ResumeRenameDTOValidator.
        /// </remarks>
        /// <param name="input">The résumé id and the new name.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">No id, or the name is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such résumé of the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ResumeLimits.RenameRequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.RenameResume)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Resume.RenameResumeSummary, Description = JobPortalSwaggerOperationDocs.Resume.RenameResumeDescription)]
        public async Task<IActionResult> RenameResume([FromBody] ResumeRenameDTO input)
        {
            return ApiResultArgs(await service.RenameResumeAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Makes a résumé the default one.
        /// </summary>
        /// <remarks>
        /// Purpose: Set As Default of My Résumés. Request Flow: ResumeController.SetDefaultResume() -> ResumeService.SetDefaultResumeAsync() -> usp_Resume_Manage ActionId 6.
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>Updated.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such résumé of the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.JobPortal.SetDefaultResume)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Resume.SetDefaultResumeSummary, Description = JobPortalSwaggerOperationDocs.Resume.SetDefaultResumeDescription)]
        public async Task<IActionResult> SetDefaultResume([FromQuery] int id)
        {
            return ApiResultArgs(await service.SetDefaultResumeAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a résumé.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of My Résumés. Request Flow: ResumeController.DeleteResume() -> ResumeService.DeleteResumeAsync() -> usp_Resume_Manage ActionId 3.
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>Deleted.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="404">No such résumé of the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.JobPortal.DeleteResume)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Resume.DeleteResumeSummary, Description = JobPortalSwaggerOperationDocs.Resume.DeleteResumeDescription)]
        public async Task<IActionResult> DeleteResume([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteResumeAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
