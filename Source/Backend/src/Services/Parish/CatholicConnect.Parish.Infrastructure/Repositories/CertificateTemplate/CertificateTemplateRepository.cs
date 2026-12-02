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
        /// Reads every active certificate template with IsSelected for the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Report Settings page.
        /// Request Flow: ICertificateTemplateService.GetTemplatesAsync() -> ICertificateTemplateRepository.GetTemplatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure marks the parish's active choice, else the sacrament's default, as selected.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryAsync.
        /// Response Details: The templates by sacrament and sort order (empty when the catalog is empty).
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
        /// Reads the template code the signed-in user's parish prints each sacrament's certificate with.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the certificate pages which layout to ask the Report API for.
        /// Request Flow: ICertificateTemplateService.GetSelectedTemplatesAsync() -> ICertificateTemplateRepository.GetSelectedTemplatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row per sacrament that has a default: the parish's active choice, else the default code.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Three (selected codes) through IDapperHandler.QueryAsync.
        /// Response Details: The codes by sacrament.
        /// </remarks>
        /// <returns>The selected codes.</returns>
        public async Task<List<SelectedCertificateTemplateResult>> GetSelectedTemplatesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<SelectedCertificateTemplateResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the file names of the preview image of a template the signed-in user's parish may use.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the preview image of a template tile.
        /// Request Flow: ICertificateTemplateService.GetTemplateImageAsync() -> ICertificateTemplateRepository.GetTemplateFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A catalog layout without an image, or a custom template of another parish, answers null.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Five (image file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored and original file names, or null.
        /// </remarks>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<CertificateTemplateFileResult?> GetTemplateFileAsync(int templateId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, templateId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<CertificateTemplateFileResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom template of the signed-in user's parish for an image the service has stored.
        /// </summary>
        /// <remarks>
        /// Purpose: Record a custom template created on the Report Settings page.
        /// Request Flow: ICertificateTemplateService.AddCustomTemplateAsync() -> ICertificateTemplateRepository.AddCustomTemplateAsync() -> SQL Server.
        /// Validation Details: CustomCertificateTemplateDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure refuses a name the parish already uses for the sacrament.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Four (add custom) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, 0 or -2.
        /// </remarks>
        /// <param name="input">The sacrament, name and description.</param>
        /// <param name="originalFileName">The name the image was uploaded under.</param>
        /// <param name="storedFileName">The name the service stored the image under.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<CertificateTemplateSaveResult> AddCustomTemplateAsync(CustomCertificateTemplateDTO input, string originalFileName, string storedFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.SacramentType, input.SacramentType, DbType.Byte);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: CertificateTemplateLimits.NameMaxLength);
            parameters.Add(Params.CertificateTemplate.Description, string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(), DbType.String, size: CertificateTemplateLimits.DescriptionMaxLength);
            parameters.Add(Params.CertificateTemplate.OriginalFileName, originalFileName, DbType.String, size: CertificateTemplateLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.CertificateTemplate.StoredFileName, storedFileName, DbType.String, size: CertificateTemplateLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateSaveResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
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
        /// Validation Details: CertificateTemplateDTOValidator ran before the action; the procedure checks the template belongs to the sacrament and is active.
        /// Business Logic: An upsert of the (parish, sacrament) row in one transaction; an insert stamps CreatedBy, an update UpdatedBy, both from UserContextData.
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

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom template of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a custom template tile.
        /// Request Flow: ICertificateTemplateService.DeleteCustomTemplateAsync() -> ICertificateTemplateRepository.DeleteCustomTemplateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.ParishId; the procedure deletes only a custom template of that parish (never a catalog layout), drops the
        /// parish's choice of it in the same transaction (the parish falls back to the default) and returns the stored image name for the file cleanup.
        /// Repository Interaction: Runs StoredProcedure.CertificateTemplateManage with ActionId DefaultNumber.Six (delete custom) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the stored file name, or 0.
        /// </remarks>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<CertificateTemplateDeleteResult> DeleteCustomTemplateAsync(int templateId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CertificateTemplate.TemplateId, templateId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CertificateTemplateDeleteResult>(StoredProcedure.CertificateTemplateManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
