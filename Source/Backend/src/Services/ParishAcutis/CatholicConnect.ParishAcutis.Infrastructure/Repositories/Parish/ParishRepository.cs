namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Parish
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_Parish_Manage through IDapperHandler; the creator and updater columns come from UserContextData; only Result DTOs leave
    ///   this layer and no password or hash is ever read.
    /// </summary>
    public class ParishRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the main parishes of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish list.
        /// Request Flow: IParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the diocese filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishListResult>> GetParishListAsync(ParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CustomersType, (byte?)query.CustomersType, DbType.Byte);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishManage, parameters, async grid => new PagedResult<ParishListResult>
            {
                Items = [.. await grid.ReadAsync<ParishListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one parish with its administrator's name, gender and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form.
        /// Request Flow: IParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted parish and a mission parish are not found; no password, hash or account identifier is read.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The parish, or null.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The parish or null.</returns>
        public async Task<ParishResult?> GetParishByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var parish = await dapperHandler.QueryFirstOrDefaultAsync<ParishResult>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return parish;
        }

        /// <summary>
        /// Reads the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese, country, state, pastor and clergy selects of the parish form.
        /// Request Flow: IParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The dioceses, the active countries and every active state; the free pastors and the possible clergy of the chosen diocese only.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Six (form options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The five lists.
        /// </remarks>
        /// <param name="dioceseId">The diocese whose pastors and clergy are listed, or null for none.</param>
        /// <returns>The form lists.</returns>
        public async Task<ParishOptionsResult> GetParishOptionsAsync(int? dioceseId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, dioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishManage, parameters, async grid => new ParishOptionsResult
            {
                Dioceses = [.. await grid.ReadAsync<ParishDioceseOptionResult>()],
                Countries = [.. await grid.ReadAsync<CountryResult>()],
                States = [.. await grid.ReadAsync<DioceseStateOptionResult>()],
                Pastors = [.. await grid.ReadAsync<ParishPersonOptionResult>()],
                Clergy = [.. await grid.ReadAsync<ParishPersonOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the accounts of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Users list.
        /// Request Flow: IParishService.GetParishUsersAsync() -> IParishRepository.GetParishUsersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, paging, search and sort as given; no password column is read. A parish that does not exist or is deleted gives null.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Seven (users of a parish) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, the total count and the parish and diocese names, or null.
        /// </remarks>
        /// <param name="query">The parish, paging, search and sort values.</param>
        /// <returns>The page or null.</returns>
        public async Task<ParishUserPageResult?> GetParishUsersAsync(ParishUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<ParishNameResult>();
                return header is null ? null : new ParishUserPageResult
                {
                    ParishName = header.ParishName,
                    DioceseName = header.DioceseName,
                    Items = [.. await grid.ReadAsync<ParishUserResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the stored logo file name of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the logo file to hand out.
        /// Request Flow: IParishService.GetParishLogoAsync() -> IParishRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted parish and a parish without a logo give null.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Eight (logo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The file name or null.</returns>
        public async Task<string?> GetLogoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            string? fileName = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish, its administrator account and its clergy in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IParishService.AddParishAsync() -> IParishRepository.AddParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy and the pastor, associate and assistant lists as JSON arrays; the procedure makes the administrator
        /// account (role 1, no Diocese portal access) with the given hash and one dbo.ParishClergy row per pastor (RoleId 6), associate (11) and assistant (12).
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new parish and its administrator.</param>
        /// <param name="password">The administrator's password as typed; the procedure encrypts it (dbo.usp_Password_Encrypt).</param>
        /// <param name="logoFileName">The server-chosen name of the stored logo, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<ParishSaveResult> AddParishAsync(ParishDTO input, string password, string? logoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ParishLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Parish.Patron, input.Patron, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Parish.Landline, input.Landline, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Parish.IsMemberRegistrationEnabled, input.IsMemberRegistrationEnabled, DbType.Boolean);
            parameters.Add(Params.Common.CustomersType, (byte)input.CustomersType, DbType.Byte);
            parameters.Add(Params.Parish.ParishPriest, input.ParishPriest, DbType.String, size: ParishLimits.ParishPriestMaxLength);
            parameters.Add(Params.Common.LogoFileName, logoFileName, DbType.String, size: ParishLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Parish.PastorId, input.PastorId, DbType.Int32);
            parameters.Add(Params.Parish.AssociatePastorIds, CommonMethods.SerializeObject(input.AssociatePastorIds), DbType.String, size: ParishLimits.ClergyIdsSqlSize);
            parameters.Add(Params.Parish.AssistantPastorIds, CommonMethods.SerializeObject(input.AssistantPastorIds), DbType.String, size: ParishLimits.ClergyIdsSqlSize);
            parameters.Add(Params.Parish.PastorIds, CommonMethods.SerializeObject(input.PastorIds), DbType.String, size: ParishLimits.ClergyIdsSqlSize);
            parameters.Add(Params.Common.AdminEmail, input.AdminEmail, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.AdminFirstName, input.AdminFirstName, DbType.String, size: ParishLimits.AdminNameMaxLength);
            parameters.Add(Params.Common.AdminLastName, input.AdminLastName, DbType.String, size: ParishLimits.AdminNameMaxLength);
            parameters.Add(Params.Common.AdminGender, input.AdminGender, DbType.Byte);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishSaveResult>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish in one transaction; the administrator account is not touched.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure changes only what the form edits (the state and the registration switch included)
        /// and no administrator value: the procedure (script 491) keeps dbo.Parish.AdminUserId and the administrator's dbo.UserDetails row as they are.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ParishSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <param name="logoFileName">The server-chosen name of a new stored logo, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<ParishSaveResult> UpdateParishAsync(ParishUpdateDTO input, string? logoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: ParishLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Parish.Patron, input.Patron, DbType.String, size: ParishLimits.NameMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: ParishLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: ParishLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Parish.Landline, input.Landline, DbType.String, size: ParishLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: ParishLimits.TextMaxLength);
            parameters.Add(Params.Parish.IsMemberRegistrationEnabled, input.IsMemberRegistrationEnabled, DbType.Boolean);
            parameters.Add(Params.Common.CustomersType, (byte)input.CustomersType, DbType.Byte);
            parameters.Add(Params.Parish.ParishPriest, input.ParishPriest, DbType.String, size: ParishLimits.ParishPriestMaxLength);
            parameters.Add(Params.Common.LogoFileName, logoFileName, DbType.String, size: ParishLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Common.RemoveLogo, input.RemoveLogo, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishSaveResult>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while mission parishes, a pastor or clergy, other accounts, or families or members exist.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ParishSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<ParishSaveResult> DeleteParishAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishSaveResult>(StoredProcedure.ParishManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
