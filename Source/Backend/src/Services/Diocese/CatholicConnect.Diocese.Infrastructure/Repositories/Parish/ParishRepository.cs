namespace CatholicConnect.Diocese.Infrastructure.Repositories.Parish
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Parish_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class ParishRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish list and the parish grid of a vicariate.
        /// Request Flow: IParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the vicariate filter as given; reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishBaseResult>> GetParishListAsync(ParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.VicariateId, query.VicariateId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishManage, parameters, async grid => new PagedResult<ParishBaseResult>
            {
                Items = [.. await grid.ReadAsync<ParishBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one parish of the diocese with its mission parishes, administrator and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form and the parish profile.
        /// Request Flow: IParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the four result sets in one round trip; no row in the first means not found.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The parish details, or null.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The parish details or null.</returns>
        public async Task<ParishDetailResult?> GetParishByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishManage, parameters, async grid =>
            {
                var parish = await grid.ReadFirstOrDefaultAsync<ParishResult>();
                List<MissionParishLinkResult> missionParishes = [.. await grid.ReadAsync<MissionParishLinkResult>()];
                var administrator = await grid.ReadFirstOrDefaultAsync<ParishAdministratorResult>();
                List<ParishClergyResult> clergy = [.. await grid.ReadAsync<ParishClergyResult>()];
                return parish is null ? null : new ParishDetailResult { Parish = parish, MissionParishes = missionParishes, Administrator = administrator, Clergy = clergy };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate, pastor, clergy, country and state lists and the code setting.
        /// Request Flow: IParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the six result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Six (form lists) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists of the form.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        public async Task<ParishOptionsResult> GetParishOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishManage, parameters, async grid =>
            {
                List<LookupResult> vicariates = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> freePastors = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> clergy = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> countries = [.. await grid.ReadAsync<LookupResult>()];
                List<StateLookupResult> states = [.. await grid.ReadAsync<StateLookupResult>()];
                var setting = await grid.ReadSingleAsync<CodeSettingResult>();
                return new ParishOptionsResult { Vicariates = vicariates, FreePastors = freePastors, Clergy = clergy, Countries = countries, States = states, IsAutoCode = setting.IsAutoCode, Prefix = setting.Prefix };
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored logo file name of a parish of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the file of the parish logo image answer.
        /// Request Flow: IParishService.GetParishLogoAsync() -> IParishRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId (never a request value); the procedure reads a live parish (not a mission parish) of that diocese.
        /// Repository Interaction: Runs StoredProcedure.ParishLogoManage with ActionId DefaultNumber.One (get file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name row, or null when the parish is not found.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The file name row, or null.</returns>
        public async Task<ParishLogoFileResult?> GetLogoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ParishLogoFileResult>(StoredProcedure.ParishLogoManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account and clergy.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IParishService.AddParishAsync() -> IParishRepository.AddParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy; the clergy lists (pastors, associate and
        /// assistant pastors) are serialised as JSON arrays of ids with CommonMethods.SerializeObject.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new parish.</param>
        /// <param name="adminPassword">The administrator's password as typed; the procedure encrypts it (dbo.usp_Password_Encrypt).</param>
        /// <returns>The new identifier, or a negative status.</returns>
        public async Task<int> AddParishAsync(ParishDTO input, string adminPassword)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ParishLimits.CodeMaxLength);
            parameters.Add(Params.Parish.PastorId, input.PastorId, DbType.Int32);
            parameters.Add(Params.Parish.AssociatePastorIds, CommonMethods.SerializeObject(input.AssociatePastorIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Parish.AssistantPastorIds, CommonMethods.SerializeObject(input.AssistantPastorIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Parish.PastorIds, CommonMethods.SerializeObject(input.PastorIds), DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.Patron, input.Patron, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.VicariateId, input.VicariateId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Parish.Landmark, input.Landmark, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Parish.AdminFirstName, input.AdminFirstName, DbType.String, size: ParishLimits.PersonNameMaxLength);
            parameters.Add(Params.Parish.AdminLastName, input.AdminLastName, DbType.String, size: ParishLimits.PersonNameMaxLength);
            parameters.Add(Params.Parish.AdminGender, input.AdminGender, DbType.Byte);
            parameters.Add(Params.Parish.AdminEmail, input.AdminEmail, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Parish.AdminPassword, adminPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish of the diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy and no administrator value: the procedure (script 492) keeps dbo.Parish.AdminUserId and the administrator's dbo.UserDetails row as they are.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<ParishSaveStatus> UpdateParishAsync(ParishUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.Patron, input.Patron, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.VicariateId, input.VicariateId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Landline, input.Landline, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Parish.Landmark, input.Landmark, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return (ParishSaveStatus)status;
        }

        /// <summary>
        /// Sets the stored logo file name of a parish of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded parish logo.
        /// Request Flow: IParishService.SaveParishLogoAsync() -> IParishRepository.SetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId, the stored file name and UserContextData.UserId as UpdatedBy; the procedure returns the replaced file.
        /// Repository Interaction: Runs StoredProcedure.ParishLogoManage with ActionId DefaultNumber.Two (set) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous file name.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome with the replaced file to remove.</returns>
        public async Task<ParishLogoOutcomeResult> SetLogoFileNameAsync(int id, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: ParishLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ParishLogoOutcomeResult>(StoredProcedure.ParishLogoManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a parish of the diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: ParishSaveStatus.Done, NotFound or HasMissionParishes.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<ParishSaveStatus> DeleteParishAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return (ParishSaveStatus)status;
        }

        /// <summary>
        /// Clears the stored logo file name of a parish of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove a parish logo.
        /// Request Flow: IParishService.DeleteParishLogoAsync() -> IParishRepository.ClearLogoFileNameAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the procedure returns the cleared file.
        /// Repository Interaction: Runs StoredProcedure.ParishLogoManage with ActionId DefaultNumber.Three (clear) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the cleared file name.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome with the cleared file to remove.</returns>
        public async Task<ParishLogoOutcomeResult> ClearLogoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ParishLogoOutcomeResult>(StoredProcedure.ParishLogoManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
