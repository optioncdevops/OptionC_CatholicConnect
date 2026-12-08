namespace CatholicConnect.Institution.Infrastructure.Repositories.ComplianceRenewal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IComplianceRenewalRepository for the Institution microservice (Compliance Renewals, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_ComplianceRenewal_Manage through IDapperHandler; the institution comes from UserContextData (the token), never from the request.
    /// </summary>
    public class ComplianceRenewalRepository(IDapperHandler dapperHandler, UserContextData userContext): IComplianceRenewalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the items to renew.
        /// </summary>
        /// <remarks>
        /// Purpose: The Compliance Renewals list (server-side paging, search, sort, window and kind filters).
        /// Request Flow: ComplianceRenewalService.GetListAsync() -> ComplianceRenewalRepository.GetListAsync() -> SQL Server.
        /// Validation Details: ComplianceRenewalQueryDTOValidator ran before the action.
        /// Business Logic: UserContextData.InstitutionId scopes the list; the query is passed on as given.
        /// Repository Interaction: Runs StoredProcedure.ComplianceRenewalManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The window, the kind, paging, search and sort.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<ComplianceRenewalResult>> GetListAsync(ComplianceRenewalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.ComplianceRenewal.Window, query.Window, DbType.Int32);
            parameters.Add(Params.ComplianceRenewal.ItemKind, query.ItemKind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ComplianceRenewalManage, parameters, async grid => new PagedResult<ComplianceRenewalResult> { Items = [.. await grid.ReadAsync<ComplianceRenewalResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the counts of the dashboard card.
        /// </summary>
        /// <remarks>
        /// Purpose: The Compliance Renewals card of the Dashboard.
        /// Request Flow: ComplianceRenewalService.GetSummaryAsync() -> ComplianceRenewalRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.InstitutionId scopes the counts.
        /// Repository Interaction: Runs StoredProcedure.ComplianceRenewalManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The counts (zeros when nothing is read).
        /// </remarks>
        /// <returns>The counts.</returns>
        public async Task<ComplianceSummaryResult> GetSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ComplianceSummaryResult>(StoredProcedure.ComplianceRenewalManage, parameters, CommandType.StoredProcedure) ?? new ComplianceSummaryResult();
        }

        #endregion GET Methods
    }

    /// <summary>
    /// Dapper (SQL Server) implementation of IComplianceReminderRepository for the Institution microservice (the daily reminder job, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_ComplianceReminder_Manage through IDapperHandler; runs without a token (no UserContextData), across institutions.
    /// </summary>
    public class ComplianceReminderRepository(IDapperHandler dapperHandler): IComplianceReminderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every item to remind now.
        /// </summary>
        /// <remarks>
        /// Purpose: One run of the reminder job.
        /// Request Flow: ComplianceReminderService.SendRemindersAsync() -> ComplianceReminderRepository.GetDueItemsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure answers only the thresholds (90, 60, 30, 0 days) not yet recorded.
        /// Repository Interaction: Runs StoredProcedure.ComplianceReminderManage with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: The items.
        /// </remarks>
        /// <returns>The items, by institution and due date.</returns>
        public async Task<List<ComplianceReminderItemResult>> GetDueItemsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<ComplianceReminderItemResult>(StoredProcedure.ComplianceReminderManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the recipients of institutions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admins and the persons with access of the institutions that have items to remind.
        /// Request Flow: ComplianceReminderService.SendRemindersAsync() -> ComplianceReminderRepository.GetRecipientsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The ids travel as one JSON array.
        /// Repository Interaction: Runs StoredProcedure.ComplianceReminderManage with ActionId DefaultNumber.Two through IDapperHandler.QueryAsync.
        /// Response Details: The recipients.
        /// </remarks>
        /// <param name="institutionIds">The institutions.</param>
        /// <returns>The recipients with what each may see.</returns>
        public async Task<List<ComplianceReminderRecipientResult>> GetRecipientsAsync(IReadOnlyCollection<int> institutionIds)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.ComplianceReminder.InstitutionIds, CommonMethods.SerializeObject(institutionIds), DbType.String, size: -1);
            return [.. await dapperHandler.QueryAsync<ComplianceReminderRecipientResult>(StoredProcedure.ComplianceReminderManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the reminders sent.
        /// </summary>
        /// <remarks>
        /// Purpose: A threshold of an item is never mailed twice.
        /// Request Flow: ComplianceReminderService.SendRemindersAsync() -> ComplianceReminderRepository.RecordSentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The rows travel as one JSON array; a row already recorded is skipped by the procedure.
        /// Repository Interaction: Runs StoredProcedure.ComplianceReminderManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The rows added.
        /// </remarks>
        /// <param name="sent">The items and thresholds mailed.</param>
        /// <returns>The rows added.</returns>
        public async Task<int> RecordSentAsync(IReadOnlyCollection<ComplianceReminderSentDTO> sent)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.ComplianceReminder.Items, CommonMethods.SerializeObject(sent), DbType.String, size: -1);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ComplianceReminderManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
