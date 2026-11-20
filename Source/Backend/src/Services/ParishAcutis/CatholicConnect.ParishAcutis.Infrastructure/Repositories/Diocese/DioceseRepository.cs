namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Diocese
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDioceseRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_Diocese_Manage through IDapperHandler; the creator and updater columns come from UserContextData; only Result DTOs leave
    ///   this layer and no password or hash is ever read.
    /// </summary>
    public class DioceseRepository(IDapperHandler dapperHandler, UserContextData userContext): IDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese list.
        /// Request Flow: IDioceseService.GetDioceseListAsync() -> IDioceseRepository.GetDioceseListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the closed filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DioceseListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<DioceseListResult>> GetDioceseListAsync(DioceseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.Diocese.IsClosed, query.IsClosed, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DioceseManage, parameters, async grid => new PagedResult<DioceseListResult>
            {
                Items = [.. await grid.ReadAsync<DioceseListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one diocese with its administrator's name, gender and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese edit form.
        /// Request Flow: IDioceseService.GetDioceseByIdAsync() -> IDioceseRepository.GetDioceseByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted diocese is not found; no password, hash or account identifier is read.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The diocese, or null.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The diocese or null.</returns>
        public async Task<DioceseResult?> GetDioceseByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var diocese = await dapperHandler.QueryFirstOrDefaultAsync<DioceseResult>(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
            return diocese;
        }

        /// <summary>
        /// Reads the country and state lists of the diocese form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the diocese form.
        /// Request Flow: IDioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries and every active state with its country; bounded lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The form lists.</returns>
        public async Task<DioceseOptionsResult> GetDioceseOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.DioceseManage, parameters, async grid => new DioceseOptionsResult
            {
                Countries = [.. await grid.ReadAsync<CountryResult>()],
                States = [.. await grid.ReadAsync<DioceseStateOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the portal users of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese Users list.
        /// Request Flow: IDioceseService.GetDioceseUsersAsync() -> IDioceseRepository.GetDioceseUsersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the diocese, paging, search and sort as given; no password column is read. A diocese that does not exist or is deleted gives null.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Seven (users of a diocese) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, the total count and the diocese name, or null.
        /// </remarks>
        /// <param name="query">The diocese, paging, search and sort values.</param>
        /// <returns>The page or null.</returns>
        public async Task<DioceseUserPageResult?> GetDioceseUsersAsync(DioceseUserQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync<DioceseUserPageResult?>(StoredProcedure.DioceseManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<DioceseNameResult>();
                return header is null ? null : new DioceseUserPageResult
                {
                    DioceseName = header.DioceseName,
                    Items = [.. await grid.ReadAsync<DioceseUserResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the stored logo file name of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the logo file to hand out.
        /// Request Flow: IDioceseService.GetDioceseLogoAsync() -> IDioceseRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted diocese and a diocese without a logo give null.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Eight (logo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The file name or null.</returns>
        public async Task<string?> GetLogoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            string? fileName = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese, its administrator account, its settings row and its default rights in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IDioceseService.AddDioceseAsync() -> IDioceseRepository.AddDioceseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure makes the administrator account (role 1, Diocese portal access) with the given hash and stores the legacy school system link (both ids or none; -9 when another live diocese has the legacy diocese).
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative DioceseSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new diocese and its administrator.</param>
        /// <param name="password">The administrator's password as typed; the procedure encrypts it (dbo.usp_Password_Encrypt).</param>
        /// <param name="logoFileName">The server-chosen name of the stored logo, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<DioceseSaveResult> AddDioceseAsync(DioceseDTO input, string password, string? logoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: DioceseLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: DioceseLimits.NameMaxLength);
            parameters.Add(Params.Diocese.Motto, input.Motto, DbType.String, size: DioceseLimits.MottoMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: DioceseLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: DioceseLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: DioceseLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: DioceseLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: DioceseLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: DioceseLimits.PhoneMaxLength);
            parameters.Add(Params.Diocese.Phone, input.Phone, DbType.String, size: DioceseLimits.PhoneMaxLength);
            parameters.Add(Params.Diocese.Fax, input.Fax, DbType.String, size: DioceseLimits.FaxMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: DioceseLimits.WebsiteMaxLength);
            parameters.Add(Params.Diocese.IsClosed, input.IsClosed, DbType.Boolean);
            parameters.Add(Params.Common.LogoFileName, logoFileName, DbType.String, size: DioceseLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Common.AdminEmail, input.AdminEmail, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.AdminFirstName, input.AdminFirstName, DbType.String, size: DioceseLimits.AdminNameMaxLength);
            parameters.Add(Params.Common.AdminLastName, input.AdminLastName, DbType.String, size: DioceseLimits.AdminNameMaxLength);
            parameters.Add(Params.Common.AdminGender, input.AdminGender, DbType.Byte);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Diocese.LegacyDioceseId, input.LegacyDioceseId, DbType.Int32);
            parameters.Add(Params.Diocese.LegacyUserId, input.LegacyUserId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseSaveResult>(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese and its administrator account in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IDioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure changes only what the form edits (the legacy school system link included: both ids, or none to remove it; -9 when another live diocese has the legacy diocese) and the password only when a hash is given.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a DioceseSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <param name="password">A new administrator password as typed, or null to keep the current one.</param>
        /// <param name="logoFileName">The server-chosen name of a new stored logo, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<DioceseSaveResult> UpdateDioceseAsync(DioceseUpdateDTO input, string? password, string? logoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: DioceseLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: DioceseLimits.NameMaxLength);
            parameters.Add(Params.Diocese.Motto, input.Motto, DbType.String, size: DioceseLimits.MottoMaxLength);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: DioceseLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: DioceseLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: DioceseLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: DioceseLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: DioceseLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: DioceseLimits.PhoneMaxLength);
            parameters.Add(Params.Diocese.Phone, input.Phone, DbType.String, size: DioceseLimits.PhoneMaxLength);
            parameters.Add(Params.Diocese.Fax, input.Fax, DbType.String, size: DioceseLimits.FaxMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: DioceseLimits.WebsiteMaxLength);
            parameters.Add(Params.Diocese.IsClosed, input.IsClosed, DbType.Boolean);
            parameters.Add(Params.Common.LogoFileName, logoFileName, DbType.String, size: DioceseLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Common.RemoveLogo, input.RemoveLogo, DbType.Boolean);
            parameters.Add(Params.Common.AdminEmail, input.AdminEmail, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.AdminFirstName, input.AdminFirstName, DbType.String, size: DioceseLimits.AdminNameMaxLength);
            parameters.Add(Params.Common.AdminLastName, input.AdminLastName, DbType.String, size: DioceseLimits.AdminNameMaxLength);
            parameters.Add(Params.Common.AdminGender, input.AdminGender, DbType.Byte);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Diocese.LegacyDioceseId, input.LegacyDioceseId, DbType.Int32);
            parameters.Add(Params.Diocese.LegacyUserId, input.LegacyUserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseSaveResult>(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IDioceseService.DeleteDioceseAsync() -> IDioceseRepository.DeleteDioceseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while parishes, vicariates or other users exist.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a DioceseSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<DioceseSaveResult> DeleteDioceseAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DioceseSaveResult>(StoredProcedure.DioceseManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
