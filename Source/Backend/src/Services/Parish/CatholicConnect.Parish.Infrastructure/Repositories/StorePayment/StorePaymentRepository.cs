namespace CatholicConnect.Parish.Infrastructure.Repositories.StorePayment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStorePaymentRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StorePayment_Manage (ActionIds 1 to 15) through IDapperHandler; the office and member calls carry the parish and the user of UserContextData, the callback and
    ///   the job carry none; only Result DTOs leave this layer. No card data exists in any parameter or result.
    /// </summary>
    public class StorePaymentRepository(IDapperHandler dapperHandler, UserContextData userContext): IStorePaymentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the payment settings and the account status of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Settings and Account sub-tabs.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentSettingsAsync() -> IStorePaymentRepository.GetSettingsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The defaults (off) when the parish has no row; the merchant key is never read.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings and the account status.</returns>
        public async Task<StorePaymentSettingResult> GetSettingsAsync()
        {
            var settings = await dapperHandler.QuerySingleAsync<StorePaymentSettingResult>(StoredProcedure.StorePaymentManage, Scope(DefaultNumber.One), CommandType.StoredProcedure);
            return settings;
        }

        /// <summary>
        /// Reads the payment status of an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The poll of the return page and My Orders.
        /// Request Flow: IStorePaymentService.GetPaymentStatusAsync() -> IStorePaymentRepository.GetPaymentStatusAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the member's own order; the optional attempt must belong to the order.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The status, or null when the order is not the member's.
        /// </remarks>
        /// <param name="input">The order and the optional attempt.</param>
        /// <returns>The status, or null.</returns>
        public async Task<StorePaymentStatusResult?> GetPaymentStatusAsync(StorePaymentStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StorePayment.AttemptId, input.AttemptId, DbType.Int32);
            var status = await dapperHandler.QueryFirstOrDefaultAsync<StorePaymentStatusResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return status;
        }

        /// <summary>
        /// Reads one page of the payments queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payments sub-tab.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentsAsync() -> IStorePaymentRepository.GetPaymentsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Paging, search and sort happen in SQL.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync (page, total, cards).
        /// Response Details: The page, the total and the cards.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The queue.</returns>
        public async Task<StorePaymentQueueResult> GetPaymentsAsync(StorePaymentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.StorePayment.AttemptStatus, query.AttemptStatus, DbType.Byte);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            StoreInventoryRepository.AddPaging(parameters, query);
            var queue = await dapperHandler.QueryMultipleAsync(StoredProcedure.StorePaymentManage, parameters, async grid => new StorePaymentQueueResult
            {
                Page = new PagedResult<StorePaymentRowResult>
                {
                    Items = [.. await grid.ReadAsync<StorePaymentRowResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                },
                Cards = await grid.ReadSingleAsync<StorePaymentCardsResult>()
            }, CommandType.StoredProcedure);
            return queue;
        }

        /// <summary>
        /// Reads one payment with its events, refunds and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment detail.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentAsync() -> IStorePaymentRepository.GetPaymentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a payment of the signed-in parish.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync (header, events, refunds, history).
        /// Response Details: The payment, or null.
        /// </remarks>
        /// <param name="input">The attempt.</param>
        /// <returns>The payment, or null.</returns>
        public async Task<StorePaymentDetailResult?> GetPaymentAsync(StorePaymentIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.StorePayment.AttemptId, input.AttemptId, DbType.Int32);
            var payment = await dapperHandler.QueryMultipleAsync(StoredProcedure.StorePaymentManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<StorePaymentHeaderResult>();
                return header is null ? null : new StorePaymentDetailResult
                {
                    Header = header,
                    Events = [.. await grid.ReadAsync<StorePaymentEventRowResult>()],
                    Refunds = [.. await grid.ReadAsync<StorePaymentRefundRowResult>()],
                    History = [.. await grid.ReadAsync<StorePaymentHistoryResult>()]
                };
            }, CommandType.StoredProcedure);
            return payment;
        }

        /// <summary>
        /// Reads the payments report by day.
        /// </summary>
        /// <remarks>
        /// Purpose: The Report sub-tab.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentReportAsync() -> IStorePaymentRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure defaults and limits the days.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Thirteen through IDapperHandler.QueryMultipleAsync (days, totals).
        /// Response Details: The days and the totals.
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>The report.</returns>
        public async Task<StorePaymentReportResult> GetReportAsync(StorePaymentReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Thirteen);
            parameters.Add(Params.StoreSale.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.StoreSale.DateTo, query.DateTo, DbType.Date);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.StorePaymentManage, parameters, async grid => new StorePaymentReportResult
            {
                Days = [.. await grid.ReadAsync<StorePaymentReportDayResult>()],
                Totals = await grid.ReadSingleAsync<StorePaymentReportTotalsResult>()
            }, CommandType.StoredProcedure);
            return report;
        }

        /// <summary>
        /// Reads the refunds waiting to be sent after a cancel, a return or a callback.
        /// </summary>
        /// <remarks>
        /// Purpose: Find what to send to the gateway after the commit.
        /// Request Flow: IStoreRefundService.SendRefundsAsync() -> IStorePaymentRepository.GetPendingRefundsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Requested or Sent refunds of the order or the return, in the signed-in parish or the parish of the lookup.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Fifteen through IDapperHandler.QueryAsync.
        /// Response Details: The refunds.
        /// </remarks>
        /// <param name="lookup">The order or the return and the optional parish.</param>
        /// <returns>The refunds to send.</returns>
        public async Task<List<StorePaymentRefundPendingResult>> GetPendingRefundsAsync(StorePaymentRefundLookupDTO lookup)
        {
            ArgumentNullException.ThrowIfNull(lookup);
            var parameters = Scope(DefaultNumber.Fifteen);
            if (lookup.ParishId is not null)
            {
                parameters.Add(Params.Common.ParishId, lookup.ParishId, DbType.Int32);
            }

            parameters.Add(Params.StoreOrder.OrderId, lookup.OrderId, DbType.Int64);
            parameters.Add(Params.StoreSale.ReturnId, lookup.ReturnId, DbType.Int64);
            var refunds = await dapperHandler.QueryAsync<StorePaymentRefundPendingResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return [.. refunds];
        }

        /// <summary>
        /// Reads the MattMoney settings of the signed-in Admin's parish (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings page.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentAccountAsync() -> StorePaymentRepository.GetAccountAsync() -> SQL Server.
        /// Validation Details: None; the parish is UserContextData.ParishId.
        /// Business Logic: The procedure answers flags only (HasOrgKey, HasAppKey), never a key.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentAccountManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The settings, or null for an unknown parish.
        /// </remarks>
        /// <returns>The settings, or null.</returns>
        public async Task<StorePaymentAccountResult?> GetAccountAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var account = await dapperHandler.QueryFirstOrDefaultAsync<StorePaymentAccountResult>(StoredProcedure.StorePaymentAccountManage, parameters, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads the keys of the signed-in member's parish for a provider call.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the gateway the Organization Key and the Application Key of the parish before a charge.
        /// Request Flow: IStorePaymentService.PayOrderAsync() -> StorePaymentRepository.GetProviderKeysAsync() -> SQL Server.
        /// Validation Details: None; the parish is UserContextData.ParishId.
        /// Business Logic: The keys are decrypted by the procedure with the passphrase of the settings; they never leave the server.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentAccountManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The keys and the flags, or null when no Organization Key is saved.
        /// </remarks>
        /// <param name="input">The passphrase.</param>
        /// <returns>The keys, or null.</returns>
        public async Task<StorePaymentProviderKeyResult?> GetProviderKeysAsync(StorePaymentKeyQueryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId ?? userContext.ParishId, DbType.Int32);
            parameters.Add(Params.StorePayment.EncryptionKey, input.EncryptionKey, DbType.String, size: StorePaymentLimits.OrgKeyMaxLength);
            var keys = await dapperHandler.QueryFirstOrDefaultAsync<StorePaymentProviderKeyResult>(StoredProcedure.StorePaymentAccountManage, parameters, CommandType.StoredProcedure);
            return keys;
        }

        /// <summary>
        /// Finds the payment attempts that carry a MattMoney transaction reference.
        /// </summary>
        /// <remarks>
        /// Purpose: The webhook names only MattMoney's reference; the store finds its attempt by it.
        /// Request Flow: IStorePaymentWebhookService.ApplyWebhookAsync() -> StorePaymentRepository.FindByReferenceAsync() -> SQL Server.
        /// Validation Details: None; the service checked the length.
        /// Business Logic: The procedure reads one index; no parish scope (no user is signed in).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentFindByReference through IDapperHandler.QueryAsync.
        /// Response Details: The attempts, empty when the reference is unknown.
        /// </remarks>
        /// <param name="input">The reference.</param>
        /// <returns>The attempts.</returns>
        public async Task<List<StorePaymentReferenceResult>> FindByReferenceAsync(StorePaymentReferenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.StorePayment.GatewayReference, input.GatewayReference, DbType.String, size: StorePaymentLimits.GatewayReferenceMaxLength);
            var found = await dapperHandler.QueryAsync<StorePaymentReferenceResult>(StoredProcedure.StorePaymentFindByReference, parameters, CommandType.StoredProcedure);
            return [.. found];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Settings sub-tab.
        /// Request Flow: IStorePaymentOfficeService.SavePaymentSettingsAsync() -> IStorePaymentRepository.SaveSettingsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Turning online payment on needs a ready merchant account (-47).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> SaveSettingsAsync(StorePaymentSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.StorePayment.OnlinePaymentEnabled, input.OnlinePaymentEnabled, DbType.Boolean);
            parameters.Add(Params.StorePayment.AllowPayAtPickup, input.AllowPayAtPickup, DbType.Boolean);
            parameters.Add(Params.StorePayment.PaymentHoldMinutes, input.PaymentHoldMinutes, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the MattMoney settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Payment Settings (a copy of Donor's).
        /// Request Flow: IStorePaymentOfficeService.SavePaymentAccountAsync() -> StorePaymentRepository.SaveAccountAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The keys are encrypted in SQL Server with the passphrase of the settings; a null key keeps the saved key; only booleans about the keys are answered; a MattMoney id of another parish is refused (-61).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentAccountManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The account and the passphrase.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentAccountOutcomeResult> SaveAccountAsync(StorePaymentAccountSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.StorePayment.ProviderOrganizationId, input.ProviderOrganizationId, DbType.Int32);
            parameters.Add(Params.StorePayment.OrgKey, input.OrgKey, DbType.String, size: StorePaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.StorePayment.AppKey, input.AppKey, DbType.String, size: StorePaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.StorePayment.EncryptionKey, input.EncryptionKey, DbType.String, size: StorePaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.StorePayment.IsCardEnabled, input.IsCardEnabled, DbType.Boolean);
            parameters.Add(Params.StorePayment.IsAchEnabled, input.IsAchEnabled, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentAccountOutcomeResult>(StoredProcedure.StorePaymentAccountManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Starts a payment attempt for an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Create the attempt and read the amount and the merchant key before the gateway call.
        /// Request Flow: IStorePaymentService.StartPaymentAsync() -> IStorePaymentRepository.StartAttemptAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The amount is the stored order total; the same key answers the same attempt; a new key closes the open one.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the attempt and the decrypted key (for the gateway call only).
        /// </remarks>
        /// <param name="input">The order, the key and the passphrase.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentAttemptResult> StartAttemptAsync(StorePaymentAttemptStartDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StorePayment.EncryptionKey, input.EncryptionKey, DbType.String, size: StorePaymentLimits.OrgKeyMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentAttemptResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the answer of the provider to a checkout start.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark the attempt Redirected with the end of its page, or Failed with a fixed code.
        /// Request Flow: IStorePaymentService.StartPaymentAsync() -> IStorePaymentRepository.RecordStartAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A failure code answers -53.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Five through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The attempt and the page expiry or the failure code.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentRecordResult> RecordStartAsync(StorePaymentStartRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.StorePayment.AttemptId, input.AttemptId, DbType.Int32);
            parameters.Add(Params.StorePayment.PageExpiresAt, input.PageExpiresAt, DbType.DateTime2);
            parameters.Add(Params.StorePayment.FailureCode, input.FailureCode, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentRecordResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Writes the payment method and MattMoney's fuzeID on a payment attempt of the signed-in member's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep what a void or a refund through MattMoney needs (TransRefID, FuzeID, Token, the amount), as Donor does.
        /// Request Flow: IStorePaymentService.PayOrderAsync() -> StorePaymentRepository.RecordMethodAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the ranges.
        /// Business Logic: A NULL value keeps the stored one; only the attempt of the signed-in parish is written.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentMethodRecord through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 written, 0 unknown attempt, -11 a value out of range.
        /// </remarks>
        /// <param name="input">The attempt, the method and the fuzeID.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> RecordMethodAsync(StorePaymentMethodRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.StorePayment.AttemptId, input.AttemptId, DbType.Int32);
            parameters.Add(Params.StorePayment.MethodType, input.MethodType, DbType.Byte);
            parameters.Add(Params.StorePayment.CardType, input.CardType, DbType.Byte);
            parameters.Add(Params.StorePayment.Last4, input.Last4, DbType.AnsiStringFixedLength, size: StorePaymentLimits.Last4Length);
            parameters.Add(Params.StorePayment.ExpirationMonth, input.ExpirationMonth, DbType.Byte);
            parameters.Add(Params.StorePayment.ExpirationYear, input.ExpirationYear, DbType.Int16);
            parameters.Add(Params.StorePayment.AchHolderType, input.AchHolderType, DbType.Byte);
            parameters.Add(Params.StorePayment.HolderFirstName, input.HolderFirstName, DbType.String, size: StorePaymentLimits.HolderNameMaxLength);
            parameters.Add(Params.StorePayment.HolderLastName, input.HolderLastName, DbType.String, size: StorePaymentLimits.HolderNameMaxLength);
            parameters.Add(Params.StorePayment.Token, input.Token, DbType.AnsiString, size: StorePaymentLimits.TokenMaxLength);
            parameters.Add(Params.StorePayment.TokenSf, input.TokenSf, DbType.AnsiString, size: StorePaymentLimits.TokenMaxLength);
            parameters.Add(Params.StorePayment.FuzeId, input.FuzeId, DbType.Int64);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StorePaymentMethodRecord, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Applies a verified provider event, the callback.
        /// </summary>
        /// <remarks>
        /// Purpose: The authoritative confirmation of a payment.
        /// Request Flow: IStorePaymentCallbackService.ApplyCallbackAsync() -> IStorePaymentRepository.ApplyEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the signature was checked before.
        /// Business Logic: The procedure is idempotent by reference, status and body hash, checks the amount against the stored one and moves the order in one transaction. No parish or user is passed.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The event and the hash of the raw body.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentEventResult> ApplyEventAsync(StorePaymentEventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.StorePayment.AttemptId, input.AttemptId, DbType.Int32);
            parameters.Add(Params.StorePayment.GatewayReference, input.GatewayReference, DbType.String, size: StorePaymentLimits.GatewayReferenceMaxLength);
            parameters.Add(Params.StorePayment.GatewayStatus, input.GatewayStatus, DbType.Byte);
            parameters.Add(Params.StorePayment.BodyHash, input.BodyHash, DbType.Binary, size: StorePaymentLimits.BodyHashLength);
            parameters.Add(Params.StorePayment.EventKey, input.EventKey, DbType.String, size: StorePaymentLimits.EventKeyMaxLength);
            parameters.Add(Params.StorePayment.Amount, input.Amount, DbType.Decimal);
            parameters.Add(Params.StorePayment.FailureCode, input.FailureCode, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentEventResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Runs one step of the payment job: expires the stale attempts and lists the refunds due.
        /// </summary>
        /// <remarks>
        /// Purpose: Close abandoned payments and find the refunds to send again.
        /// Request Flow: StorePaymentWorker -> IStorePaymentJobService.RunAsync() -> IStorePaymentRepository.ExpireAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Takes no order lock; two instances never take the same row; no parish is passed, so every parish is served.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Ten through IDapperHandler.QueryMultipleAsync (count, attempts, refunds).
        /// Response Details: The count, the attempts and the refunds due.
        /// </remarks>
        /// <param name="batch">The most rows to take.</param>
        /// <returns>The step answer.</returns>
        public async Task<StorePaymentJobResult> ExpireAsync(int batch)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, null, DbType.Int32);
            parameters.Add(Params.StoreOrder.Batch, batch, DbType.Int32);
            var step = await dapperHandler.QueryMultipleAsync(StoredProcedure.StorePaymentManage, parameters, async grid => new StorePaymentJobResult
            {
                Expired = await grid.ReadSingleAsync<int>(),
                Attempts = [.. await grid.ReadAsync<StorePaymentExpiredAttemptResult>()],
                Refunds = [.. await grid.ReadAsync<StorePaymentRefundDueResult>()]
            }, CommandType.StoredProcedure);
            return step;
        }

        /// <summary>
        /// Requests a refund of a cancelled paid order or of a return.
        /// </summary>
        /// <remarks>
        /// Purpose: Create the refund row before it is sent.
        /// Request Flow: IStorePaymentOfficeService.RequestRefundAsync() -> IStorePaymentRepository.RequestRefundAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure caps the refunds at what was paid and keeps one refund per return.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Eleven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and whether the gateway has no refund call.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentRefundOutcomeResult> RequestRefundAsync(StorePaymentRefundCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eleven);
            parameters.Add(Params.StoreOrder.OrderId, input.OrderId, DbType.Int64);
            parameters.Add(Params.StoreSale.ReturnId, input.ReturnId, DbType.Int64);
            parameters.Add(Params.StorePayment.Amount, input.Amount, DbType.Decimal);
            parameters.Add(Params.StoreSale.Reason, input.Reason, DbType.String, size: StorePaymentLimits.RefundReasonMaxLength);
            parameters.Add(Params.StoreSale.IdempotencyKey, input.IdempotencyKey, DbType.String, size: StoreLimits.IdempotencyKeyMaxLength);
            parameters.Add(Params.StorePayment.ManualOnly, input.ManualOnly, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentRefundOutcomeResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the result of a refund call.
        /// </summary>
        /// <remarks>
        /// Purpose: Move the refund to Sent, Done, Failed or Manual Pending.
        /// Request Flow: IStoreRefundService.SendRefundAsync() -> IStorePaymentRepository.RecordRefundAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The parish is the one of the refund; the user is the signed-in user, or none for the job and a callback.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Twelve through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The refund and its result.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentRefundRecordResult> RecordRefundAsync(StorePaymentRefundResultDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId > 0 ? userContext.UserId : null, DbType.Int32);
            parameters.Add(Params.StorePayment.RefundId, input.RefundId, DbType.Int64);
            parameters.Add(Params.StorePayment.RefundStatus, input.RefundStatus, DbType.Byte);
            parameters.Add(Params.StorePayment.GatewayRefundReference, input.GatewayRefundReference, DbType.String, size: StorePaymentLimits.GatewayReferenceMaxLength);
            parameters.Add(Params.StorePayment.FailureCode, input.FailureCode, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentRefundRecordResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Closes a refund the office made by hand in the provider's admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Refund Done button.
        /// Request Flow: IStorePaymentOfficeService.MarkRefundDoneAsync() -> IStorePaymentRepository.MarkRefundDoneAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a Failed or Manual Pending refund is closed; a reference that looks like a card number is refused (-30).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Fourteen through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The refund and the reference.</param>
        /// <returns>The outcome.</returns>
        public async Task<StorePaymentRefundRecordResult> MarkRefundDoneAsync(StorePaymentRefundDoneDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Fourteen);
            parameters.Add(Params.StorePayment.RefundId, input.RefundId, DbType.Int64);
            parameters.Add(Params.StorePayment.GatewayRefundReference, input.GatewayRefundReference, DbType.String, size: StorePaymentLimits.GatewayReferenceMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StorePaymentRefundRecordResult>(StoredProcedure.StorePaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
