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

        #endregion GET Methods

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
    }
}
