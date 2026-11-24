namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Congregation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_Congregation_Manage through IDapperHandler; the creator and updater columns come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the congregation master.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregations list.
        /// Request Flow: ICongregationService.GetCongregationListAsync() -> ICongregationRepository.GetCongregationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the type, right and active filters as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationListResult>> GetCongregationListAsync(CongregationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, query.CongregationType, DbType.Byte);
            parameters.Add(Params.Congregation.CanonicalRight, query.CanonicalRight, DbType.Byte);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationManage, parameters, async grid => new PagedResult<CongregationListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one congregation with the names of its home diocese and generalate country and its counts.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the congregation form.
        /// Request Flow: ICongregationService.GetCongregationByIdAsync() -> ICongregationRepository.GetCongregationByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted congregation is not found; the stored logo file name is not mapped.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The congregation, or null.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The congregation or null.</returns>
        public async Task<CongregationResult?> GetCongregationByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var congregation = await dapperHandler.QueryFirstOrDefaultAsync<CongregationResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return congregation;
        }

        /// <summary>
        /// Reads the matching active congregations and the live dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Link To Existing picker and the home diocese select.
        /// Request Flow: ICongregationService.GetCongregationOptionsAsync() -> ICongregationRepository.GetCongregationOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: At most PageSize congregations whose name or abbreviation starts with the search text, of the type when one is given; the dioceses whole (bounded).
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The congregations and the dioceses.
        /// </remarks>
        /// <param name="query">The type, the search text and the page size.</param>
        /// <returns>The two lists.</returns>
        public async Task<CongregationOptionsResult> GetCongregationOptionsAsync(CongregationOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, query.CongregationType, DbType.Byte);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationManage, parameters, async grid => new CongregationOptionsResult
            {
                Congregations = [.. await grid.ReadAsync<CongregationBaseResult>()],
                Dioceses = [.. await grid.ReadAsync<CongregationDioceseOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored logo file name of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the logo file to hand out.
        /// Request Flow: ICongregationService.GetCongregationLogoAsync() -> ICongregationRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted congregation and a congregation without a logo give null.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync, mapping only LogoFileName.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The file name or null.</returns>
        public async Task<string?> GetLogoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<CongregationLogoFileResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return row?.LogoFileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation to the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ICongregationService.AddCongregationAsync() -> ICongregationRepository.AddCongregationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure checks the name in the type, the home diocese and the country.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative CongregationSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new congregation.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<CongregationSaveResult> AddCongregationAsync(CongregationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, input.CongregationType, DbType.Byte);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.NameMaxLength);
            parameters.Add(Params.Congregation.Abbreviation, input.Abbreviation, DbType.String, size: CongregationLimits.AbbreviationMaxLength);
            parameters.Add(Params.Congregation.CanonicalRight, input.CanonicalRight, DbType.Byte);
            parameters.Add(Params.Congregation.InstituteForm, input.InstituteForm, DbType.Byte);
            parameters.Add(Params.Congregation.IsClerical, input.IsClerical, DbType.Boolean);
            parameters.Add(Params.Congregation.HomeDioceseId, input.HomeDioceseId, DbType.Int32);
            parameters.Add(Params.Congregation.Founder, input.Founder, DbType.String, size: CongregationLimits.FounderMaxLength);
            parameters.Add(Params.Congregation.FoundedPlace, input.FoundedPlace, DbType.String, size: CongregationLimits.FounderMaxLength);
            parameters.Add(Params.Congregation.FoundedYear, input.FoundedYear, DbType.Int16);
            parameters.Add(Params.Congregation.Charism, input.Charism, DbType.String, size: CongregationLimits.CharismMaxLength);
            parameters.Add(Params.Congregation.FeastDay, input.FeastDay, DbType.String, size: CongregationLimits.FeastDayMaxLength);
            parameters.Add(Params.Congregation.GeneralateAddress, input.GeneralateAddress, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Congregation.GeneralateCity, input.GeneralateCity, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Congregation.GeneralateCountryId, input.GeneralateCountryId, DbType.Int32);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: CongregationLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CongregationSaveResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ICongregationService.UpdateCongregationAsync() -> ICongregationRepository.UpdateCongregationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses a type change while the congregation is present in a diocese.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CongregationSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<CongregationSaveResult> UpdateCongregationAsync(CongregationUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, input.CongregationType, DbType.Byte);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.NameMaxLength);
            parameters.Add(Params.Congregation.Abbreviation, input.Abbreviation, DbType.String, size: CongregationLimits.AbbreviationMaxLength);
            parameters.Add(Params.Congregation.CanonicalRight, input.CanonicalRight, DbType.Byte);
            parameters.Add(Params.Congregation.InstituteForm, input.InstituteForm, DbType.Byte);
            parameters.Add(Params.Congregation.IsClerical, input.IsClerical, DbType.Boolean);
            parameters.Add(Params.Congregation.HomeDioceseId, input.HomeDioceseId, DbType.Int32);
            parameters.Add(Params.Congregation.Founder, input.Founder, DbType.String, size: CongregationLimits.FounderMaxLength);
            parameters.Add(Params.Congregation.FoundedPlace, input.FoundedPlace, DbType.String, size: CongregationLimits.FounderMaxLength);
            parameters.Add(Params.Congregation.FoundedYear, input.FoundedYear, DbType.Int16);
            parameters.Add(Params.Congregation.Charism, input.Charism, DbType.String, size: CongregationLimits.CharismMaxLength);
            parameters.Add(Params.Congregation.FeastDay, input.FeastDay, DbType.String, size: CongregationLimits.FeastDayMaxLength);
            parameters.Add(Params.Congregation.GeneralateAddress, input.GeneralateAddress, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Congregation.GeneralateCity, input.GeneralateCity, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Congregation.GeneralateCountryId, input.GeneralateCountryId, DbType.Int32);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: CongregationLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CongregationSaveResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a new logo file for a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload.
        /// Request Flow: ICongregationService.SaveCongregationLogoAsync() -> ICongregationRepository.SetLogoAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure answers the file it replaces.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Seven (set logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Done or NotFound, and the replaced file name.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <param name="logoFileName">The server-chosen name of the stored file.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<CongregationSaveResult> SetLogoAsync(int id, string logoFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.LogoFileName, logoFileName, DbType.String, size: CongregationLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CongregationSaveResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ICongregationService.DeleteCongregationAsync() -> ICongregationRepository.DeleteCongregationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while a diocese or a province uses the congregation.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CongregationSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<CongregationSaveResult> DeleteCongregationAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CongregationSaveResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Clears the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo removal.
        /// Request Flow: ICongregationService.DeleteCongregationLogoAsync() -> ICongregationRepository.ClearLogoAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; a congregation without a logo gives NotFound.
        /// Repository Interaction: Runs StoredProcedure.CongregationManage with ActionId DefaultNumber.Eight (clear logo) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Done or NotFound, and the file to remove.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<CongregationSaveResult> ClearLogoAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CongregationSaveResult>(StoredProcedure.CongregationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
