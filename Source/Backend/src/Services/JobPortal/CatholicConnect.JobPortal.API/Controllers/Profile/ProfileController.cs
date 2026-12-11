namespace CatholicConnect.JobPortal.API.Controllers.Profile
{
    /// <summary>
    /// The profile of the signed-in Job Seeker (phase JP3, PHASE.md D3-1 to D3-6): summary, experience, education, certifications, skills, languages and verified
    /// badges. Every action needs a Job Portal token of a current Job Seeker (SeekerAccessFilter); the account is the token's, never a value of the request.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Profile.ControllerDescription)]
    public class ProfileController(IProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in Job Seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile. Request Flow: ProfileController.GetMyProfile() -> ProfileService.GetMyProfileAsync() -> usp_Profile_Manage ActionId 1.
        /// </remarks>
        /// <returns>The profile with its badges, completeness and account details.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetMyProfile)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.GetMyProfileSummary, Description = JobPortalSwaggerOperationDocs.Profile.GetMyProfileDescription)]
        public async Task<IActionResult> GetMyProfile()
        {
            return ApiResultArgs(await service.GetMyProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the options of the profile forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The skill, education level and language level lists of My Profile. Request Flow: ProfileController.GetProfileOptions() ->
        /// ProfileService.GetProfileOptionsAsync() -> usp_Profile_Manage ActionId 2.
        /// </remarks>
        /// <returns>The active skills, the education levels and the language levels.</returns>
        /// <response code="200">The options.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetProfileOptions)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.GetProfileOptionsSummary, Description = JobPortalSwaggerOperationDocs.Profile.GetProfileOptionsDescription)]
        public async Task<IActionResult> GetProfileOptions()
        {
            return ApiResultArgs(await service.GetProfileOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the headline and about text.
        /// </summary>
        /// <remarks>
        /// Purpose: Summary of My Profile. Request Flow: ProfileController.SaveProfileSummary() -> ProfileService.SaveProfileSummaryAsync() -> usp_Profile_Manage ActionId 3.
        /// Validation Details: ProfileSummaryDTOValidator.
        /// </remarks>
        /// <param name="input">The headline and about text.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A text is too long.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveProfileSummary)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveProfileSummarySummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveProfileSummaryDescription)]
        public async Task<IActionResult> SaveProfileSummary([FromBody] ProfileSummaryDTO input)
        {
            return ApiResultArgs(await service.SaveProfileSummaryAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the experience list.
        /// </summary>
        /// <remarks>
        /// Purpose: Experience of My Profile. Request Flow: ProfileController.SaveExperiences() -> ProfileService.SaveExperiencesAsync() -> usp_Profile_Manage ActionId 4.
        /// Validation Details: ExperiencesDTOValidator.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A value breaks a rule of the list.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">The procedure refused a value.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveExperiences)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveExperiencesSummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveExperiencesDescription)]
        public async Task<IActionResult> SaveExperiences([FromBody] ExperiencesDTO input)
        {
            return ApiResultArgs(await service.SaveExperiencesAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the education list.
        /// </summary>
        /// <remarks>
        /// Purpose: Education of My Profile. Request Flow: ProfileController.SaveEducation() -> ProfileService.SaveEducationAsync() -> usp_Profile_Manage ActionId 5.
        /// Validation Details: EducationListDTOValidator.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A value breaks a rule of the list.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">The procedure refused a value (for example an unknown education level).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveEducation)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveEducationSummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveEducationDescription)]
        public async Task<IActionResult> SaveEducation([FromBody] EducationListDTO input)
        {
            return ApiResultArgs(await service.SaveEducationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the certification list.
        /// </summary>
        /// <remarks>
        /// Purpose: Certifications of My Profile. Request Flow: ProfileController.SaveCertifications() -> ProfileService.SaveCertificationsAsync() -> usp_Profile_Manage
        /// ActionId 6. Validation Details: CertificationsDTOValidator.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A value breaks a rule of the list.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">The procedure refused a value.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveCertifications)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveCertificationsSummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveCertificationsDescription)]
        public async Task<IActionResult> SaveCertifications([FromBody] CertificationsDTO input)
        {
            return ApiResultArgs(await service.SaveCertificationsAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the skills.
        /// </summary>
        /// <remarks>
        /// Purpose: Skills of My Profile. Request Flow: ProfileController.SaveSkills() -> ProfileService.SaveSkillsAsync() -> usp_Profile_Manage ActionId 7.
        /// Validation Details: ProfileSkillsDTOValidator.
        /// </remarks>
        /// <param name="input">The skill ids.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">Too many skills, an id that is not valid or an id twice.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">A skill that is not available.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveSkills)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveSkillsSummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveSkillsDescription)]
        public async Task<IActionResult> SaveSkills([FromBody] ProfileSkillsDTO input)
        {
            return ApiResultArgs(await service.SaveSkillsAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Replaces the languages.
        /// </summary>
        /// <remarks>
        /// Purpose: Languages of My Profile. Request Flow: ProfileController.SaveLanguages() -> ProfileService.SaveLanguagesAsync() -> usp_Profile_Manage ActionId 8.
        /// Validation Details: LanguagesDTOValidator.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A value breaks a rule of the list.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">The procedure refused a value.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveLanguages)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveLanguagesSummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveLanguagesDescription)]
        public async Task<IActionResult> SaveLanguages([FromBody] LanguagesDTO input)
        {
            return ApiResultArgs(await service.SaveLanguagesAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves which verified badges are shown.
        /// </summary>
        /// <remarks>
        /// Purpose: Verified Badges of My Profile. Request Flow: ProfileController.SaveBadges() -> ProfileService.SaveBadgesAsync() -> usp_Profile_Manage ActionId 9.
        /// Validation Details: BadgesDTOValidator.
        /// </remarks>
        /// <param name="input">The badge choices.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A badge that is not valid or sent twice.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">A badge the account does not have now.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(ProfileLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SaveBadges)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Profile.SaveBadgesSummary, Description = JobPortalSwaggerOperationDocs.Profile.SaveBadgesDescription)]
        public async Task<IActionResult> SaveBadges([FromBody] BadgesDTO input)
        {
            return ApiResultArgs(await service.SaveBadgesAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
