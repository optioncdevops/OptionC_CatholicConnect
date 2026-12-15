namespace CatholicConnect.Diocese.Infrastructure.Repositories.CertificateTemplate
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICertificateTemplateRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_CertificateTemplate_Manage (script 925) through IDapperHandler; the diocese and the updater come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    /// <param name="dapperHandler">The Dapper handler of the Diocese connection.</param>
    /// <param name="userContext">The signed-in user.</param>
    public class CertificateTemplateRepository(IDapperHandler dapperHandler, UserContextData userContext): ICertificateTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every active certificate template the signed-in user's diocese sees (the built-in ones and its own) with the ones it set for all parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese Report Settings page.
        /// Request Flow: ICertificateTemplateService.GetTemplatesAsync() -> ICertificateTemplateRepository.GetTemplatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the built-in templates and the diocese's own (UserContextData.DioceseId) and marks the one set for all parishes of each sacrament.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryAsync.
        /// Response Details: The templates by sacrament and sort order; the layout itself is never read here.
        /// </remarks>
        /// <returns>The templates.</returns>
        public async Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<CertificateTemplateResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the banner file name of an active template of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner image of a diocese template on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.GetBannerAsync() -> ICertificateTemplateRepository.GetBannerFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only an active template of the diocese (UserContextData) is read; a built-in template or one of another diocese or parish answers no row.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Seven (banner file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file name, or null (no such template, or no banner).
        /// </remarks>
        /// <param name="id">The diocese template.</param>
        /// <returns>The stored file name, or null.</returns>
        public async Task<string?> GetBannerFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            string? fileName = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a template of the signed-in user's diocese, blank or as an independent copy of a template it sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the diocese Report Settings page.
        /// Request Flow: ICertificateTemplateService.CreateTemplateAsync() -> ICertificateTemplateRepository.CreateTemplateAsync() -> SQL Server.
        /// Validation Details: CertificateTemplateCreateDTOValidator ran before the action; the procedure checks the diocese, the source template and the name.
        /// Business Logic: The new row belongs to the diocese (UserContextData); a copy takes the source's saved layout, or the code of a built-in source, so later
        /// edits of the copy never change the source. CreatedBy is the signed-in user. The banner file is not shared: the procedure returns the source's file name and the service copies the file.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Two (create) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 with Id, Code and SourceBannerFileName, 0 the diocese does not exist, -1 the source is not available, -2 the name is used.
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The outcome with the new identifier and code and the source's banner file.</returns>
        public async Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.SacramentType, input.SacramentType, DbType.Byte);
            parameters.Add(Params.CertificateTemplate.SourceTemplateId, input.SourceTemplateId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CertificateTemplateLimits.NameMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: CertificateTemplateLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateCreateResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored banner file of a template of the signed-in user's diocese, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner of a diocese template set by the create (a new or copied banner) or the edit.
        /// Request Flow: ICertificateTemplateService.CreateTemplateAsync() or UpdateTemplateAsync() -> ICertificateTemplateRepository.SetBannerAsync() -> SQL Server.
        /// Validation Details: The banner rules of CertificateTemplateDetailsBaseDTOValidator ran before the action; the procedure checks the template is an active template of the diocese.
        /// Business Logic: UpdatedBy is the signed-in user; the procedure returns the file the row named before, which the service removes.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Eight (set banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done with PreviousBannerFileName, 0 no such diocese template.
        /// </remarks>
        /// <param name="id">The diocese template.</param>
        /// <param name="bannerFileName">The server-chosen file name under the banner folder.</param>
        /// <returns>The outcome with the previous file.</returns>
        public async Task<CertificateTemplateBannerResult> SetBannerAsync(int id, string bannerFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.BannerFileName, bannerFileName, DbType.String, size: CertificateTemplateLimits.BannerFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateBannerResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the name and description of a template of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a diocese template on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.UpdateTemplateAsync() -> SQL Server.
        /// Validation Details: CertificateTemplateUpdateDTOValidator ran before the action; the procedure checks the template is an active template of the diocese
        /// (a built-in one is not found) and that the name is free.
        /// Business Logic: UpdatedBy is the signed-in user; the layout is not touched.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Five (update details) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done, 0 no such diocese template, -2 the name is used.
        /// </remarks>
        /// <param name="input">The diocese template, its name and description.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CertificateTemplateLimits.NameMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: CertificateTemplateLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateSaveResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets a template for all the parishes of the signed-in user's diocese (its sacrament) and removes the parishes' own choice of that sacrament.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set For All Parishes action of the diocese Report Settings page.
        /// Request Flow: ICertificateTemplateService.SetForAllParishesAsync() -> ICertificateTemplateRepository.SetForAllParishesAsync() -> SQL Server.
        /// Validation Details: CertificateTemplateForAllParishesDTOValidator ran before the action; the procedure checks the template is a built-in one or the diocese's own and active.
        /// Business Logic: In one transaction the diocese's row of the sacrament in Parish.DioceseCertificateTemplate is set (CreatedBy or UpdatedBy the signed-in user)
        /// and every parish of the diocese loses its own choice of the sacrament, so all of them print with it until a parish picks another template.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Ten (set for all parishes) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done, 0 no such diocese, -1 the template is not available.
        /// </remarks>
        /// <param name="templateId">The template (built-in or the diocese's own).</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateTemplateSaveResult> SetForAllParishesAsync(int templateId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, templateId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateSaveResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template of the signed-in user's diocese (soft delete), the setting for all parishes and every parish's choice of it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of a diocese template on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.DeleteTemplateAsync() -> ICertificateTemplateRepository.DeleteTemplateAsync() -> SQL Server.
        /// Validation Details: The procedure checks the template is an active template of the diocese (a built-in one is not found).
        /// Business Logic: In one transaction the template is marked inactive (UpdatedBy the signed-in user), its banner is cleared, the diocese's setting for all
        /// parishes and every parish's choice of it are removed, so the parishes print their default layout again.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Six (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done with PreviousBannerFileName (the file the service removes), 0 no such diocese template.
        /// </remarks>
        /// <param name="id">The diocese template.</param>
        /// <returns>The outcome with the banner file the template held.</returns>
        public async Task<CertificateTemplateBannerResult> DeleteTemplateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateBannerResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the banner of a template of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner choice of the Edit dialog of a diocese template.
        /// Request Flow: ICertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.RemoveBannerAsync() -> SQL Server.
        /// Validation Details: The procedure checks the template is an active template of the diocese with a banner.
        /// Business Logic: UpdatedBy is the signed-in user; the procedure returns the file the row named, which the service removes.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Nine (remove banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done with PreviousBannerFileName, 0 no such diocese template or no banner.
        /// </remarks>
        /// <param name="id">The diocese template.</param>
        /// <returns>The outcome with the removed file.</returns>
        public async Task<CertificateTemplateBannerResult> RemoveBannerAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateBannerResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Stops setting a template for all the parishes of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stop Setting For All Parishes action of the diocese Report Settings page.
        /// Request Flow: ICertificateTemplateService.ClearForAllParishesAsync() -> ICertificateTemplateRepository.ClearForAllParishesAsync() -> SQL Server.
        /// Validation Details: None; the procedure removes the diocese's row only when it names this template.
        /// Business Logic: The parishes without a choice of their own print the sacrament's default again; a parish's own choice is not touched.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Eleven (clear for all parishes) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done, 0 the template was not set.
        /// </remarks>
        /// <param name="templateId">The template that is set.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateTemplateSaveResult> ClearForAllParishesAsync(int templateId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, templateId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateSaveResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
