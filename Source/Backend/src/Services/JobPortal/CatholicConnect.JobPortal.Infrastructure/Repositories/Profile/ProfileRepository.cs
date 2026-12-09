namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Profile
{
    /// <summary>
    /// Dapper implementation of IProfileRepository: JobPortal.usp_Profile_Manage on optionccom_parish. The account is always UserContextData.UserId.
    /// </summary>
    public class ProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the whole profile of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the account, the summary, the
        /// experiences, education, certifications, skills, languages, badges and the completeness items, in that order.
        /// </remarks>
        /// <returns>The profile; its Account is null when the account is not a current Job Seeker.</returns>
        public async Task<ProfileResult> GetMyProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ProfileManage, parameters, async grid =>
            {
                var account = await grid.ReadFirstOrDefaultAsync<ProfileAccountResult>();
                var text = await grid.ReadFirstOrDefaultAsync<ProfileTextResult>();
                return new ProfileResult
                {
                    Account = account,
                    Headline = text?.Headline,
                    About = text?.About,
                    Experiences = [.. await grid.ReadAsync<ExperienceResult>()],
                    Education = [.. await grid.ReadAsync<EducationResult>()],
                    Certifications = [.. await grid.ReadAsync<CertificationResult>()],
                    Skills = [.. await grid.ReadAsync<JobSkillResult>()],
                    Languages = [.. await grid.ReadAsync<LanguageResult>()],
                    Badges = [.. await grid.ReadAsync<BadgeResult>()],
                    CompletenessItems = [.. await grid.ReadAsync<CompletenessItemResult>()]
                };
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the options of the profile forms.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 2 (DefaultNumber.Two) through QueryMultipleAsync: skills, education levels, language levels.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<ProfileOptionsResult> GetProfileOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ProfileManage, parameters, async grid => new ProfileOptionsResult
            {
                Skills = [.. await grid.ReadAsync<OptionResult>()],
                EducationLevels = [.. await grid.ReadAsync<OptionResult>()],
                LanguageLevels = [.. await grid.ReadAsync<OptionResult>()]
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the headline and the about text.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 3 (DefaultNumber.Three).
        /// </remarks>
        /// <param name="input">The headline and the about text.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveProfileSummaryAsync(ProfileSummaryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Profile.Headline, input.Headline, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Profile.About, input.About, DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the experience list (at most 20; title, organization, months, description).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 4 (DefaultNumber.Four); the list travels as the JSON array @Items of the token's account.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveExperiencesAsync(ExperiencesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Profile.Items, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the education list (at most 10; school, level, years).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 5 (DefaultNumber.Five); the list travels as the JSON array @Items of the token's account.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveEducationAsync(EducationListDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Profile.Items, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the certification list (at most 20; name, issuer, months, https link).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 6 (DefaultNumber.Six); the list travels as the JSON array @Items of the token's account.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveCertificationsAsync(CertificationsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Profile.Items, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the skills (at most 50 ids of the fixed list; a skill that became inactive may stay, JP1c).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 7 (DefaultNumber.Seven); the list travels as the JSON array @SkillIds of the token's account.
        /// </remarks>
        /// <param name="input">The skill ids.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveSkillsAsync(ProfileSkillsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SkillIds, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the languages (at most 10, each once, level 1 to 4).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 8 (DefaultNumber.Eight); the list travels as the JSON array @Items of the token's account.
        /// </remarks>
        /// <param name="input">The whole list.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveLanguagesAsync(LanguagesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Profile.Items, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the Show choices of the verified badges (D3-3; a badge is hidden until shown).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Profile_Manage with ActionId 9 (DefaultNumber.Nine); the list travels as the JSON array @Items of the token's account.
        /// </remarks>
        /// <param name="input">The choices.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SaveBadgesAsync(BadgesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Profile.Items, input.ToSqlJson(), DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
