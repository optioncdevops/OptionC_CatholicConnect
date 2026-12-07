namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Organization
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IOrganizationPaymentRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_OrganizationPayment_Manage in optionccom_ed through IEdDapperHandler (ConnectionStrings:EdConnString), never through the service's own IDapperHandler.
    ///   The keys are encrypted in SQL Server with the passphrase passed as a typed parameter (never in the database, a script or a log); the user who saves is
    ///   UserContextData.UserId.
    /// </summary>
    public class OrganizationPaymentRepository(IEdDapperHandler edDapperHandler, UserContextData userContext): IOrganizationPaymentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the payment settings of an organisation (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings tab.
        /// Request Flow: IOrganizationPaymentService.GetOrganizationPaymentAsync() -> OrganizationPaymentRepository.GetOrganizationPaymentAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the service refused an id that is not positive.
        /// Business Logic: An unknown organisation gives no row; a known one without settings gives a row with no MattMoney id and every flag false.
        /// Repository Interaction: Runs StoredProcedure.OrganizationPaymentManage with ActionId DefaultNumber.Two through IEdDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The settings, or null.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The settings, or null.</returns>
        public async Task<OrganizationPaymentResult?> GetOrganizationPaymentAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, organizationId, DbType.Int32);
            return await edDapperHandler.QueryFirstOrDefaultAsync<OrganizationPaymentResult>(StoredProcedure.OrganizationPaymentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of an organisation (the keys encrypted; dbo.MattMoneyDetails mirrored).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Payment Settings tab.
        /// Request Flow: IOrganizationPaymentService.SaveOrganizationPaymentAsync() -> OrganizationPaymentRepository.SaveOrganizationPaymentAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: OrganizationPaymentDTOValidator ran before the action; a new Organization Key was checked with MattMoney by the service.
        /// Business Logic: A null or empty key keeps the stored one; the user who saves is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.OrganizationPaymentManage with ActionId DefaultNumber.Three through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row (Outcome, OrganizationId, CanPay).
        /// </remarks>
        /// <param name="input">The organisation, the settings and the passphrase.</param>
        /// <returns>The outcome.</returns>
        public async Task<OrganizationPaymentSaveResult> SaveOrganizationPaymentAsync(OrganizationPaymentSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.OrganizationPayment.ProviderOrganizationId, input.ProviderOrganizationId, DbType.Int32);
            parameters.Add(Params.OrganizationPayment.OrgKey, string.IsNullOrWhiteSpace(input.OrgKey) ? null : input.OrgKey.Trim(), DbType.String, size: OrganizationPaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.OrganizationPayment.AppKey, string.IsNullOrWhiteSpace(input.AppKey) ? null : input.AppKey.Trim(), DbType.String, size: OrganizationPaymentLimits.AppKeyParameterLength);
            parameters.Add(Params.OrganizationPayment.EncryptionKey, input.EncryptionKey, DbType.String, size: OrganizationPaymentLimits.EncryptionKeyParameterLength);
            parameters.Add(Params.OrganizationPayment.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.OrganizationPayment.IsCardEnabled, input.IsCardEnabled, DbType.Boolean);
            parameters.Add(Params.OrganizationPayment.IsAchEnabled, input.IsAchEnabled, DbType.Boolean);
            return await edDapperHandler.QuerySingleAsync<OrganizationPaymentSaveResult>(StoredProcedure.OrganizationPaymentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
