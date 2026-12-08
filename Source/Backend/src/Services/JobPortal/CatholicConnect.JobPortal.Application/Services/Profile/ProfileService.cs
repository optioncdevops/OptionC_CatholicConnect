namespace CatholicConnect.JobPortal.Application.Services.Profile
{
    /// <summary>
    /// My Profile of the signed-in Job Seeker (phase JP3, PHASE.md D3-1 to D3-6).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the My Profile page: reads the profile and computes its completeness, saves one section at a time and maps the procedure outcomes
    ///   (SeekerStatus) to catalog messages. Every text is plain text; the procedure trims it and checks every limit again.
    /// </summary>
    public class ProfileService(IProfileRepository repository, UserContextData userContext, ILogger<ProfileService> logger): IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole profile with the completeness.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Profile page.
        /// Request Flow: ProfileController.GetMyProfile() -> ProfileService.GetMyProfileAsync() -> IProfileRepository.GetMyProfileAsync().
        /// Business Logic: The completeness (D3-6) is the share of the eight items the procedure reports as done (rounded down) and the codes of the items missing,
        /// in the procedure's order; it is computed on every read, never stored. No account row means the account is not a current Job Seeker.
        /// Response Details: Success with "Data retrieved successfully." and the ProfileResult; Forbidden with "This page is for job seekers."; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the ProfileResult, or Forbidden.</returns>
        public async Task<ResultArgs> GetMyProfileAsync()
        {
            var result = new ResultArgs();
            try
            {
                var profile = await repository.GetMyProfileAsync();
                profile.Completeness = ProfileCompletenessCalculator.From(profile.CompletenessItems);
                (result.StatusCode, result.StatusMessage) = profile.Account is null ? (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = profile.Account is null ? null : profile;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the options of the profile forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The skill, education level and language level lists of My Profile.
        /// Request Flow: ProfileController.GetProfileOptions() -> ProfileService.GetProfileOptionsAsync() -> IProfileRepository.GetProfileOptionsAsync().
        /// Business Logic: Only active skills are offered; a skill made inactive stays on a profile that has it (JP1c).
        /// Response Details: Success with "Data retrieved successfully." and the ProfileOptionsResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the ProfileOptionsResult.</returns>
        public async Task<ResultArgs> GetProfileOptionsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetProfileOptionsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the headline and the about text.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the summary card of My Profile.
        /// Request Flow: ProfileController.SaveProfileSummary() -> ProfileService.SaveProfileSummaryAsync() -> IProfileRepository.SaveProfileSummaryAsync().
        /// Validation Details: ProfileSummaryDTOValidator ran before the action.
        /// Business Logic: Plain text (D3-4); the procedure trims it and stores empty text as null.
        /// Response Details: Success with "Saved successfully."; Forbidden; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The headline and the about text.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveProfileSummaryAsync(ProfileSummaryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveProfileSummaryAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid or SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the experience list (at most 20; title, organization, months, description).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Experience card of My Profile (D3-5: one section at a time, the whole list replaces the stored one; an empty list clears it).
        /// Request Flow: ProfileController.SaveExperiences() -> ProfileService.SaveExperiencesAsync() -> IProfileRepository.SaveExperiencesAsync() (usp_Profile_Manage ActionId 4).
        /// Validation Details: ExperiencesDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again in one transaction and refuses an entry that breaks a limit (Invalid), or an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveExperiencesAsync(ExperiencesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveExperiencesAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ProfileLookupInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the education list (at most 10; school, level, years).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Education card of My Profile (D3-5: one section at a time, the whole list replaces the stored one; an empty list clears it).
        /// Request Flow: ProfileController.SaveEducation() -> ProfileService.SaveEducationAsync() -> IProfileRepository.SaveEducationAsync() (usp_Profile_Manage ActionId 5).
        /// Validation Details: EducationListDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again in one transaction and refuses an entry that breaks a limit (Invalid) or an education level that does not exist (LookupInvalid), or an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveEducationAsync(EducationListDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveEducationAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ProfileLookupInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the certification list (at most 20; name, issuer, months, https link).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Certifications card of My Profile (D3-5: one section at a time, the whole list replaces the stored one; an empty list clears it).
        /// Request Flow: ProfileController.SaveCertifications() -> ProfileService.SaveCertificationsAsync() -> IProfileRepository.SaveCertificationsAsync() (usp_Profile_Manage ActionId 6).
        /// Validation Details: CertificationsDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again in one transaction and refuses an entry that breaks a limit (Invalid), or an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveCertificationsAsync(CertificationsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveCertificationsAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ProfileLookupInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the skills (at most 50 ids of the fixed list; a skill that became inactive may stay, JP1c).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Skills card of My Profile (D3-5: one section at a time, the whole list replaces the stored one; an empty list clears it).
        /// Request Flow: ProfileController.SaveSkills() -> ProfileService.SaveSkillsAsync() -> IProfileRepository.SaveSkillsAsync() (usp_Profile_Manage ActionId 7).
        /// Validation Details: ProfileSkillsDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again in one transaction and refuses too many or repeated ids (Invalid) or a skill that does not exist or is inactive and was not already kept (LookupInvalid), or an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The skill ids.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveSkillsAsync(ProfileSkillsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveSkillsAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ProfileLookupInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the languages (at most 10, each once, level 1 to 4).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Languages card of My Profile (D3-5: one section at a time, the whole list replaces the stored one; an empty list clears it).
        /// Request Flow: ProfileController.SaveLanguages() -> ProfileService.SaveLanguagesAsync() -> IProfileRepository.SaveLanguagesAsync() (usp_Profile_Manage ActionId 8).
        /// Validation Details: LanguagesDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again in one transaction and refuses an entry that breaks a limit (Invalid) or a level that does not exist (LookupInvalid), or an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveLanguagesAsync(LanguagesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveLanguagesAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ProfileLookupInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Replaces the Show choices of the verified badges (D3-3; a badge is hidden until shown).
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Verified Badges card of My Profile (D3-5: one section at a time, the whole list replaces the stored one; an empty list clears it).
        /// Request Flow: ProfileController.SaveBadges() -> ProfileService.SaveBadgesAsync() -> IProfileRepository.SaveBadgesAsync() (usp_Profile_Manage ActionId 9).
        /// Validation Details: BadgesDTOValidator ran before the action.
        /// Business Logic: The procedure checks every rule again in one transaction and refuses a badge that JobPortal.fn_AccountBadge does not return for the account now (LookupInvalid), or an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The choices.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SaveBadgesAsync(BadgesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SaveBadgesAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.ProfileLookupInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit or SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
                result.ResultData = saved.Result == (int)SeekerStatus.Done ? saved.Result : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
