namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Profile
{
    /// <summary>
    /// Data access of My Profile (phase JP3): JobPortal.usp_Profile_Manage (script 704), always for the signed-in account; the procedure checks that it is a
    /// current Job Seeker.
    /// </summary>
    public interface IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the whole profile of the signed-in account (ActionId 1).
        /// </summary>
        /// <returns>The profile; its Account is null when the account is not a current Job Seeker.</returns>
        Task<ProfileResult> GetMyProfileAsync();

        /// <summary>
        /// Reads the options of the profile forms (ActionId 2).
        /// </summary>
        /// <returns>The active skills, the education levels and the language levels (empty lists for an account that is not a current Job Seeker).</returns>
        Task<ProfileOptionsResult> GetProfileOptionsAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the headline and the about text (ActionId 3).
        /// </summary>
        /// <param name="input">The headline and the about text.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveProfileSummaryAsync(ProfileSummaryDTO input);

        /// <summary>
        /// Replaces the experience list (at most 20; title, organization, months, description).
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveExperiencesAsync(ExperiencesDTO input);

        /// <summary>
        /// Replaces the education list (at most 10; school, level, years).
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveEducationAsync(EducationListDTO input);

        /// <summary>
        /// Replaces the certification list (at most 20; name, issuer, months, https link).
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveCertificationsAsync(CertificationsDTO input);

        /// <summary>
        /// Replaces the skills (at most 50 ids of the fixed list; a skill that became inactive may stay, JP1c).
        /// </summary>
        /// <param name="input">The skill ids.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveSkillsAsync(ProfileSkillsDTO input);

        /// <summary>
        /// Replaces the languages (at most 10, each once, level 1 to 4).
        /// </summary>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveLanguagesAsync(LanguagesDTO input);

        /// <summary>
        /// Replaces the Show choices of the verified badges (D3-3; a badge is hidden until shown).
        /// </summary>
        /// <param name="input">The choices.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SaveBadgesAsync(BadgesDTO input);

        #endregion PUT Methods
    }
}
