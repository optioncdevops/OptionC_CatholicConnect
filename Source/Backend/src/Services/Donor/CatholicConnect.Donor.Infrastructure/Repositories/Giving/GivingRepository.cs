namespace CatholicConnect.Donor.Infrastructure.Repositories.Giving
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IGivingRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Giving_Manage through IDapperHandler with the names of Params. Every call passes @UserId = UserContextData.UserId (the
    ///   donor); no donor, provider id or return address comes from the body or the query (legacy defect 4).
    /// - Sends only the fields of the chosen frequency (the date of a scheduled donation, the range and days of a recurring one), typed as the
    ///   procedure declares them; the form is read through QueryMultipleAsync.
    /// </summary>
    public class GivingRepository(IDapperHandler dapperHandler, UserContextData userContext): IGivingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the Make Donation form of an event or an organisation of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The header, the payment set-up, the joined groups and the categories of the form (legacy get-event-info and
        /// GetDetailsforDonation, with the donor and the organisation from the browser).
        /// Request Flow: GivingService -> GivingRepository.GetFormAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; DonationTargetDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the event, or the organisation when no event is named; result set 1 tells whether the target is one
        /// of the caller's.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form (with the set-up), or null.
        /// </remarks>
        /// <param name="target">The event or the organisation.</param>
        /// <returns>The form, or null.</returns>
        public async Task<DonationFormResult?> GetFormAsync(DonationTargetDTO target)
        {
            ArgumentNullException.ThrowIfNull(target);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, target.EventId > 0 ? target.EventId : null, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, target.EventId > 0 ? null : target.OrganizationId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.GivingManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                var header = await grid.ReadFirstOrDefaultAsync<DonationFormHeaderResult>();
                var setup = await grid.ReadFirstOrDefaultAsync<PaymentSetupResult>();
                List<PledgeFormGroupResult> groups = [.. await grid.ReadAsync<PledgeFormGroupResult>()];
                List<CategoryPickerResult> categories = [.. await grid.ReadAsync<CategoryPickerResult>()];
                return found && header is not null ? new DonationFormResult { Header = header, Setup = setup ?? new PaymentSetupResult(), Groups = groups, Categories = categories } : null;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Returns a schedule or money pledge of the caller for edit, with the form of its event or organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation in edit mode (legacy get-donation-info and fetch-commitmentamount-details, with any id from the browser).
        /// Request Flow: GivingService -> GivingRepository.GetScheduleAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; ScheduleKeyDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the schedule, or the money pledge when no schedule is named; result set 1 tells whether the
        /// record is the caller's and can still be changed, result sets 2 to 5 are the form of ActionId 4, result set 6 the values.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form with the values, or null.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <returns>The form, or null.</returns>
        public async Task<ScheduleFormResult?> GetScheduleAsync(ScheduleKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Giving.ScheduleId, key.ScheduleId > 0 ? key.ScheduleId : null, DbType.Int32);
            parameters.Add(Params.Common.DonationId, key.ScheduleId > 0 ? null : key.DonationId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.GivingManage, parameters, async grid =>
            {
                var found = await grid.ReadSingleAsync<ScheduleFoundResult>();
                var header = await grid.ReadFirstOrDefaultAsync<DonationFormHeaderResult>();
                var setup = await grid.ReadFirstOrDefaultAsync<PaymentSetupResult>();
                List<PledgeFormGroupResult> groups = [.. await grid.ReadAsync<PledgeFormGroupResult>()];
                List<CategoryPickerResult> categories = [.. await grid.ReadAsync<CategoryPickerResult>()];
                var values = await grid.ReadFirstOrDefaultAsync<ScheduleValuesResult>();
                return found.Found && header is not null && values is not null ? new ScheduleFormResult { Header = header, Setup = setup ?? new PaymentSetupResult(), Groups = groups, Categories = categories, IsEditable = found.IsEditable, Schedule = values } : null;
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Returns one page of My Giving, Single Transaction, with the total amount of the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Single Transaction tab (legacy get-my-giving TransactionType 1 with the donor from the browser).
        /// Request Flow: GivingService -> GivingRepository.GetSingleGivingAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; SingleGivingQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the donor type, the filters (online, type, status), the search, paging and sort.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of SingleGivingResult.
        /// </remarks>
        /// <param name="query">Filters, paging and sort.</param>
        /// <returns>The page.</returns>
        public async Task<DonationPagedResult<SingleGivingResult>> GetSingleGivingAsync(SingleGivingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Giving.IsOnline, query.IsOnline, DbType.Boolean);
            parameters.Add(Params.Giving.DonationTypeId, query.DonationTypeId, DbType.Int32);
            parameters.Add(Params.Giving.StatusGroupId, query.StatusGroupId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.AnsiString, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GivingManage, parameters, async grid =>
            {
                List<SingleGivingResult> items = [.. await grid.ReadAsync<SingleGivingResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return new DonationPagedResult<SingleGivingResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the caller's active or inactive schedules, each with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: The Recurring Transaction tab (legacy get-my-giving TransactionType 2, which hid the funded instalments of a running schedule).
        /// Request Flow: GivingService -> GivingRepository.GetRecurringGivingAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; RecurringGivingQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the donor type, active or inactive, the search, paging and sort; the instalments of result set 3
        /// are attached to their schedule.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 7 (DefaultNumber.Seven) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of RecurringGivingResult.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<RecurringGivingResult>> GetRecurringGivingAsync(RecurringGivingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Giving.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.AnsiString, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GivingManage, parameters, async grid =>
            {
                List<RecurringGivingResult> items = [.. await grid.ReadAsync<RecurringGivingResult>()];
                int total = await grid.ReadSingleAsync<int>();
                List<InstalmentResult> instalments = [.. await grid.ReadAsync<InstalmentResult>()];
                foreach (var item in items)
                {
                    item.Instalments = [.. instalments.Where(instalment => instalment.ScheduleId == item.ScheduleId)];
                }

                return new PagedResult<RecurringGivingResult> { Items = items, TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the caller's rejected online donations or rejected in-hand cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: Failed Donations (legacy FetchAllFailedDonations matched by the shared MM_UserId, defect 16).
        /// Request Flow: GivingService -> GivingRepository.GetFailedDonationsAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; FailedDonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the tab, the search, paging and sort.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 8 (DefaultNumber.Eight) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of FailedDonationResult.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>The page.</returns>
        public async Task<DonationPagedResult<FailedDonationResult>> GetFailedDonationsAsync(FailedDonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Giving.ListKind, query.ListKind, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.AnsiString, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GivingManage, parameters, async grid =>
            {
                List<FailedDonationResult> items = [.. await grid.ReadAsync<FailedDonationResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return new DonationPagedResult<FailedDonationResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = query.PageNumber, PageSize = query.PageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a one-time donation, or a schedule with all its instalments, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of Make Donation (legacy Donor.SaveDonationDetails: no transaction, the donor and the organisation from the browser).
        /// Request Flow: GivingService -> GivingRepository.CreateAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; DonationSaveDTOValidator ran before the action.
        /// Business Logic: Passes the caller; the event, or the organisation and its category; the group of a group donation only; the amount; the
        /// frequency and only its own date fields (2 the date; 3 the range and the weekdays; 4 and 5 the range and the day of month); the prayer
        /// intention.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, DonationId, ScheduleId, InstalmentCount, OrganizationId).
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        public async Task<GivingSaveResult> CreateAsync(DonationSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool isEvent = input.EventId > 0;
            bool isRecurring = input.DonationFrequency is GivingLimits.FrequencyWeekly or GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, isEvent ? input.EventId : null, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, isEvent ? null : input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, isEvent ? null : input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, input.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, input.DonorTypeId == DonationLimits.DonorTypeGroup ? input.GroupId : null, DbType.Int32);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: DonationLimits.MoneyDecimals);
            parameters.Add(Params.Giving.DonationFrequency, (byte)input.DonationFrequency, DbType.Byte);
            parameters.Add(Params.Giving.TransactionOn, input.DonationFrequency == GivingLimits.FrequencyScheduled ? input.TransactionOn?.Date : null, DbType.Date);
            parameters.Add(Params.Giving.EffectiveFrom, isRecurring ? input.EffectiveFrom?.Date : null, DbType.Date);
            parameters.Add(Params.Giving.AuthorizedUntil, isRecurring ? input.AuthorizedUntil?.Date : null, DbType.Date);
            parameters.Add(Params.Giving.RecurringDays, input.DonationFrequency == GivingLimits.FrequencyWeekly ? input.RecurringDays : null, DbType.AnsiStringFixedLength, size: GivingLimits.RecurringDaysLength);
            parameters.Add(Params.Giving.RecurringDate, input.DonationFrequency is GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual ? (byte?)input.RecurringDate : null, DbType.Byte);
            parameters.Add(Params.Giving.PrayerIntention, string.IsNullOrWhiteSpace(input.PrayerIntention) ? null : input.PrayerIntention.Trim(), DbType.AnsiString, size: GivingLimits.PrayerIntentionMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<GivingSaveResult>(StoredProcedure.GivingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule or a money pledge of the caller in place, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Make Donation in edit mode (legacy Update-donation-details: inline SQL, a new schedule, no transaction, defect 10).
        /// Request Flow: GivingService -> GivingRepository.UpdateAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; ScheduleKeyDTOValidator and DonationValuesDTOValidator ran before the action.
        /// Business Logic: Passes the caller; the schedule, or the money pledge when no schedule is named; Pay As, the amount, the frequency and
        /// only its own date fields, and the prayer intention.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, DonationId, ScheduleId, InstalmentCount, OrganizationId).
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <param name="input">The new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<GivingSaveResult> UpdateAsync(ScheduleKeyDTO key, DonationValuesDTO input)
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(input);
            bool isRecurring = input.DonationFrequency is GivingLimits.FrequencyWeekly or GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Giving.ScheduleId, key.ScheduleId > 0 ? key.ScheduleId : null, DbType.Int32);
            parameters.Add(Params.Common.DonationId, key.ScheduleId > 0 ? null : key.DonationId, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, input.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, input.DonorTypeId == DonationLimits.DonorTypeGroup ? input.GroupId : null, DbType.Int32);
            parameters.Add(Params.Common.Amount, input.Amount, DbType.Decimal, precision: 18, scale: DonationLimits.MoneyDecimals);
            parameters.Add(Params.Giving.DonationFrequency, (byte)input.DonationFrequency, DbType.Byte);
            parameters.Add(Params.Giving.TransactionOn, input.DonationFrequency == GivingLimits.FrequencyScheduled ? input.TransactionOn?.Date : null, DbType.Date);
            parameters.Add(Params.Giving.EffectiveFrom, isRecurring ? input.EffectiveFrom?.Date : null, DbType.Date);
            parameters.Add(Params.Giving.AuthorizedUntil, isRecurring ? input.AuthorizedUntil?.Date : null, DbType.Date);
            parameters.Add(Params.Giving.RecurringDays, input.DonationFrequency == GivingLimits.FrequencyWeekly ? input.RecurringDays : null, DbType.AnsiStringFixedLength, size: GivingLimits.RecurringDaysLength);
            parameters.Add(Params.Giving.RecurringDate, input.DonationFrequency is GivingLimits.FrequencyMonthly or GivingLimits.FrequencyAnnual ? (byte?)input.RecurringDate : null, DbType.Byte);
            parameters.Add(Params.Giving.PrayerIntention, string.IsNullOrWhiteSpace(input.PrayerIntention) ? null : input.PrayerIntention.Trim(), DbType.AnsiString, size: GivingLimits.PrayerIntentionMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<GivingSaveResult>(StoredProcedure.GivingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Stops a schedule of the caller: the open instalments dated on or after Stop On are cancelled.
        /// </summary>
        /// <remarks>
        /// Purpose: Stop Recurring (legacy stop-recurring, a GET that cancelled every unpaid instalment of any schedule, defect 12).
        /// Request Flow: GivingService -> GivingRepository.StopAsync() -> Donor.usp_Giving_Manage.
        /// Validation Details: None; ScheduleStopDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the schedule, Stop On and the trimmed comment.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (InstalmentCount = the instalments cancelled).
        /// </remarks>
        /// <param name="input">The schedule, Stop On and the comment.</param>
        /// <returns>The outcome.</returns>
        public async Task<GivingSaveResult> StopAsync(ScheduleStopDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Giving.ScheduleId, input.ScheduleId, DbType.Int32);
            parameters.Add(Params.Giving.StopOn, input.StopOn?.Date, DbType.Date);
            parameters.Add(Params.Giving.Comments, string.IsNullOrWhiteSpace(input.Comments) ? null : input.Comments.Trim(), DbType.AnsiString, size: GivingLimits.StopCommentsMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<GivingSaveResult>(StoredProcedure.GivingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
