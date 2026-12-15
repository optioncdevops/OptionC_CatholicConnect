namespace CatholicConnect.Parish.Infrastructure.Repositories.CertificateTemplate
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICertificateTemplateRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_CertificateTemplate_Manage through IDapperHandler; the parish and the updater come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    /// <param name="dapperHandler">The Dapper handler of the Parish connection.</param>
    /// <param name="userContext">The signed-in user.</param>
    public class CertificateTemplateRepository(IDapperHandler dapperHandler, UserContextData userContext): ICertificateTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every active certificate template the signed-in user's parish sees (the built-in ones, its diocese's and its own) with IsSelected.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Report Settings page and the template choice of the certificate pages.
        /// Request Flow: ICertificateTemplateService.GetTemplatesAsync() -> ICertificateTemplateRepository.GetTemplatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure returns the built-in templates, those of the parish's diocese and the parish's own, and marks the parish's active choice,
        /// else the one its diocese set for all parishes (IsSetByDiocese), else the sacrament's default, as selected.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryAsync.
        /// Response Details: The templates by sacrament and sort order (empty when the catalog is empty); the layout itself is never read here.
        /// </remarks>
        /// <returns>The templates.</returns>
        public async Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<CertificateTemplateResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the banner file name of an active template of the signed-in user's parish or of its diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner image of a parish or diocese template on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.GetBannerAsync() -> ICertificateTemplateRepository.GetBannerFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only an active template of the parish (UserContextData) or of its diocese is read; a built-in template or one of another parish or diocese answers no row.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Nine (banner file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file name, or null (no such template, or no banner).
        /// </remarks>
        /// <param name="id">The template.</param>
        /// <returns>The stored file name, or null.</returns>
        public async Task<string?> GetBannerFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            string? fileName = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a template of the signed-in user's parish, blank or as an independent copy of a template it sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Template and Copy Template actions of the Report Settings page.
        /// Request Flow: ICertificateTemplateService.CreateTemplateAsync() -> ICertificateTemplateRepository.CreateTemplateAsync() -> SQL Server.
        /// Validation Details: CertificateTemplateCreateDTOValidator ran before the action; the procedure checks the source template and the name.
        /// Business Logic: The new row belongs to the parish (UserContextData); a copy takes the source's saved layout, or the code of a built-in source, so later
        /// edits of the copy never change the source; the source may be built-in, the parish's own or one of its diocese. CreatedBy is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Four (create) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 with Id, Code and SourceBannerFileName (the file the service copies), 0 the parish does not exist, -1 the source is not available, -2 the name is used.
        /// </remarks>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The outcome with the new identifier and code.</returns>
        public async Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.SacramentType, input.SacramentType, DbType.Byte);
            parameters.Add(Params.CertificateTemplate.SourceTemplateId, input.SourceTemplateId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CertificateTemplateLimits.NameMaxLength);
            parameters.Add(Params.CertificateTemplate.Description, input.Description, DbType.String, size: CertificateTemplateLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateCreateResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored banner file of a template of the signed-in user's parish, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner of a parish template, chosen on New Template, Copy Template or Edit of the Report Settings page, or copied from the source.
        /// Request Flow: ICertificateTemplateService.CreateTemplateAsync() or UpdateTemplateAsync() -> ICertificateTemplateRepository.SetBannerAsync() -> SQL Server.
        /// Validation Details: The DTO validator ran before the action; the procedure checks the template is an active template of the parish.
        /// Business Logic: UpdatedBy is the signed-in user; the procedure returns the file the row named before, which the service removes.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Ten (set banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done with PreviousBannerFileName, 0 no such parish template.
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <param name="bannerFileName">The server-chosen file name under the banner folder.</param>
        /// <returns>The outcome with the previous file.</returns>
        public async Task<CertificateTemplateBannerResult> SetBannerAsync(int id, string bannerFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.BannerFileName, bannerFileName, DbType.String, size: CertificateTemplateLimits.BannerFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateBannerResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the template the signed-in user's parish prints one sacrament's certificate with.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save action of a sacrament card on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.SaveTemplateAsync() -> ICertificateTemplateRepository.SaveTemplateAsync() -> SQL Server.
        /// Validation Details: CertificateTemplateDTOValidator ran before the action; the procedure checks the template belongs to the sacrament, is active and is
        /// a built-in template, one of the parish's own or one of its diocese.
        /// Business Logic: An upsert of the (parish, sacrament) row in one transaction; an insert stamps CreatedBy, an update UpdatedBy, both from UserContextData.
        /// Choosing the template the diocese set for all parishes removes the row instead, so the parish follows the diocese again.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Two (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done, 0 the parish does not exist, -1 the template is not valid for the sacrament.
        /// </remarks>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateTemplateSaveResult> SaveTemplateAsync(CertificateTemplateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.SacramentType, input.SacramentType, DbType.Byte);
            parameters.Add(Params.CertificateTemplate.TemplateId, input.TemplateId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateSaveResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the name and description of a template of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit action of a parish template on the Report Settings page (the banner is saved after it by SetBannerAsync or RemoveBannerAsync).
        /// Request Flow: ICertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.UpdateTemplateAsync() -> SQL Server.
        /// Validation Details: CertificateTemplateUpdateDTOValidator ran before the action; the procedure checks the template is an active template of the parish
        /// (a built-in one is not found) and that the name is free.
        /// Business Logic: UpdatedBy is the signed-in user; the layout is not touched.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Seven (update details) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done, 0 no such parish template, -2 the name is used.
        /// </remarks>
        /// <param name="input">The parish template, its name and description.</param>
        /// <returns>The outcome.</returns>
        public async Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CertificateTemplateLimits.NameMaxLength);
            parameters.Add(Params.CertificateTemplate.Description, input.Description, DbType.String, size: CertificateTemplateLimits.DescriptionMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateSaveResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template of the signed-in user's parish (soft delete) and the parish's choice of it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of a parish template on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.DeleteTemplateAsync() -> ICertificateTemplateRepository.DeleteTemplateAsync() -> SQL Server.
        /// Validation Details: The procedure checks the template is an active template of the parish (a built-in one is not found).
        /// Business Logic: In one transaction the template is marked inactive (UpdatedBy the signed-in user), its banner is cleared and the parish's choice of
        /// it is removed, so the parish prints its default layout again.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Eight (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done with PreviousBannerFileName (the file the service removes), 0 no such parish template.
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The outcome with the banner file the template held.</returns>
        public async Task<CertificateTemplateBannerResult> DeleteTemplateAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateBannerResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the banner of a template of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The removal of a parish template's banner in its Edit form on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.UpdateTemplateAsync() -> ICertificateTemplateRepository.RemoveBannerAsync() -> SQL Server.
        /// Validation Details: The procedure checks the template is an active template of the parish with a banner.
        /// Business Logic: UpdatedBy is the signed-in user; the procedure returns the file the row named, which the service removes.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Eleven (remove banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: Result 1 done with PreviousBannerFileName, 0 no such parish template or no banner.
        /// </remarks>
        /// <param name="id">The parish template.</param>
        /// <returns>The outcome with the removed file.</returns>
        public async Task<CertificateTemplateBannerResult> RemoveBannerAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateBannerResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
