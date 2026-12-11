namespace CatholicConnect.JobPortal.Application.Contracts.Profile
{
    /// <summary>
    /// Business contract of My Profile (phase JP3): the sections, the Verified badges and the completeness of the signed-in Job Seeker.
    /// </summary>
    public interface IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the whole profile with the completeness.
        /// </summary>
        /// <returns>ResultArgs with the ProfileResult, or Forbidden.</returns>
        Task<ResultArgs> GetMyProfileAsync();

        /// <summary>
        /// Returns the options of the profile forms.
        /// </summary>
        /// <returns>ResultArgs with the ProfileOptionsResult.</returns>
        Task<ResultArgs> GetProfileOptionsAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the headline and the about text.
        /// </summary>
        /// <param name="input">The headline and the about text.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveProfileSummaryAsync(ProfileSummaryDTO input);

        /// <summary>
        /// Saves the experiences.
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveExperiencesAsync(ExperiencesDTO input);

        /// <summary>
        /// Saves the education entries.
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveEducationAsync(EducationListDTO input);

        /// <summary>
        /// Saves the certifications.
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveCertificationsAsync(CertificationsDTO input);

        /// <summary>
        /// Saves the skills.
        /// </summary>
        /// <param name="input">The skill ids.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveSkillsAsync(ProfileSkillsDTO input);

        /// <summary>
        /// Saves the languages.
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveLanguagesAsync(LanguagesDTO input);

        /// <summary>
        /// Saves the badge choices.
        /// </summary>
        /// <param name="input">The choices.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SaveBadgesAsync(BadgesDTO input);

        #endregion PUT Methods
    }
}
