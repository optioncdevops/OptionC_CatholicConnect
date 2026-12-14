namespace CatholicConnect.Parish.Infrastructure.Repositories.ParishProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishProfileRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ParishProfile_Manage through IDapperHandler for the parish of UserContextData; the clergy lists travel as JSON; only Result DTOs leave this layer.
    /// </summary>
    public class ParishProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the parish of the signed-in user with its clergy, mission parishes, office timings, mass schedule, active ministries, active staff and pastor message.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish page and the edit form.
        /// Request Flow: IParishProfileService.GetProfileAsync() -> IParishProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Eight result sets in one round trip (the office periods since script 863, the mass schedule, ministries and staff since 865, the
        /// pastor message since 868); null when the parish is gone.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parish with the clergy, the mission parishes, the office periods, the mass schedule, the ministries, the staff and the pastor
        /// message (null when none), or null.
        /// </remarks>
        /// <returns>The profile or null.</returns>
        public async Task<ParishProfileDetailResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishProfileManage, parameters, async grid =>
            {
                var parish = await grid.ReadFirstOrDefaultAsync<ParishProfileResult>();
                var clergy = await grid.ReadAsync<ParishClergyResult>();
                var missions = await grid.ReadAsync<MissionParishLinkResult>();
                var officeTimings = await grid.ReadAsync<OfficeTimingResult>();
                var massSchedule = await grid.ReadAsync<ParishProfileMassResult>();
                var ministries = await grid.ReadAsync<ParishProfileMinistryResult>();
                var staff = await grid.ReadAsync<ParishProfileStaffResult>();
                var pastorMessage = await grid.ReadFirstOrDefaultAsync<PastorMessageResult>();
                return parish is null ? null : new ParishProfileDetailResult
                {
                    Parish = parish,
                    Clergy = [.. clergy],
                    MissionParishes = [.. missions],
                    OfficeTimings = [.. officeTimings],
                    MassSchedule = [.. massSchedule],
                    Ministries = [.. ministries],
                    Staff = [.. staff],
                    PastorMessage = pastorMessage
                };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate, Parish Priest, Pastors, clergy, Country and State selects.
        /// Request Flow: IParishProfileService.GetOptionsAsync() -> IParishProfileRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Bounded lists of the diocese returned whole; the pastor candidates feed both the Parish Priest and the Pastors selects.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The five lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<ParishProfileOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishProfileManage, parameters, async grid => new ParishProfileOptionsResult
            {
                Vicariates = [.. await grid.ReadAsync<LookupResult>()],
                Pastors = [.. await grid.ReadAsync<LookupResult>()],
                Clergy = [.. await grid.ReadAsync<LookupResult>()],
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored logo file name of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the logo.
        /// Request Flow: IParishProfileService.GetLogoAsync() -> IParishProfileRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish without a logo gives null.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Four (logo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <returns>The file name or null.</returns>
        public async Task<string?> GetLogoFileNameAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            string? fileName = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.ParishProfileManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        /// <summary>
        /// Reads the current parish priest and clergy of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Our Pastors page.
        /// Request Flow: IParishProfileService.GetPastorsAsync() -> IParishProfileRepository.GetPastorsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish priest first (IsParishPriest, role name "Parish Priest"), then the clergy (pastors, associate and assistant pastors) by role and name; a bounded list.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Five (pastors) through IDapperHandler.QueryAsync.
        /// Response Details: The clergy.
        /// </remarks>
        /// <returns>The clergy.</returns>
        public async Task<List<ParishClergyResult>> GetPastorsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var clergy = await dapperHandler.QueryAsync<ParishClergyResult>(StoredProcedure.ParishProfileManage, parameters, CommandType.StoredProcedure);
            return [.. clergy];
        }

        /// <summary>
        /// Reads the cluster of the parish with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only Cluster card of the Parish page.
        /// Request Flow: IParishProfileService.GetClusterAsync() -> IParishProfileRepository.GetClusterAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets in one round trip; the parish is the signed-in user's; Cluster is null when the parish is in no cluster.
        /// Repository Interaction: Runs StoredProcedure.ParishClusterGet (script 855) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The cluster card.
        /// </remarks>
        /// <returns>The cluster card.</returns>
        public async Task<ParishClusterDetailResult> GetClusterAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishClusterGet, parameters, async grid => new ParishClusterDetailResult
            {
                Cluster = await grid.ReadFirstOrDefaultAsync<ParishClusterResult>(),
                Parishes = [.. await grid.ReadAsync<ParishClusterParishResult>()],
                Clergy = [.. await grid.ReadAsync<ParishClusterClergyResult>()]
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads one page of the pastor history of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor History grid of the Parish page.
        /// Request Flow: IParishProfileService.GetPastorHistoryAsync() -> IParishProfileRepository.GetPastorHistoryAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.ParishId and the paging values as they arrive; the procedure pages, searches and sorts (whitelist) in SQL.
        /// Repository Interaction: Runs StoredProcedure.ParishProfilePastorHistory through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of PastorHistoryResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PastorHistoryResult>> GetPastorHistoryAsync(PastorHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishProfilePastorHistory, parameters, async grid => new PagedResult<PastorHistoryResult>
            {
                Items = [.. await grid.ReadAsync<PastorHistoryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the profile of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishProfileService.UpdateParishAsync() -> IParishProfileRepository.UpdateParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the clergy lists go as JSON arrays.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy and the stored logo name (null keeps the current one; RemoveLogo clears it);
        /// the procedure checks the vicariate, the country and state, the e-mail and the clergy (the parish priest and the pastors free, nobody in two lists) and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ParishProfileManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous logo file name.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="logoFileName">The name the service stored a new logo under, or null.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<ParishProfileSaveResult> UpdateParishAsync(ParishProfileUpdateDTO input, string? logoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishPlaceLimits.NameMaxLength);
            parameters.Add(Params.Common.Patron, input.Patron, DbType.String, size: ParishPlaceLimits.NameMaxLength);
            parameters.Add(Params.ParishProfile.VicariateId, input.VicariateId, DbType.Int32);
            parameters.Add(Params.ParishProfile.PastorId, input.PastorId, DbType.Int32);
            parameters.Add(Params.ParishProfile.PastorIds, CommonMethods.SerializeObject(input.PastorIds), DbType.String);
            parameters.Add(Params.ParishProfile.AssociatePastorIds, CommonMethods.SerializeObject(input.AssociatePastorIds), DbType.String);
            parameters.Add(Params.ParishProfile.AssistantPastorIds, CommonMethods.SerializeObject(input.AssistantPastorIds), DbType.String);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishPlaceLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishPlaceLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishPlaceLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishPlaceLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishPlaceLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: ParishPlaceLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishPlaceLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishPlaceLimits.EmailMaxLength);
            parameters.Add(Params.ParishProfile.Landmark, input.Landmark, DbType.String, size: ParishPlaceLimits.AddressMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: ParishPlaceLimits.UnboundedTextSize);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String);
            parameters.Add(Params.ParishProfile.LogoFileName, logoFileName, DbType.String, size: ParishPlaceLimits.LogoFileNameMaxLength);
            parameters.Add(Params.ParishProfile.RemoveLogo, input.RemoveLogo && logoFileName is null, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishProfileSaveResult>(StoredProcedure.ParishProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
