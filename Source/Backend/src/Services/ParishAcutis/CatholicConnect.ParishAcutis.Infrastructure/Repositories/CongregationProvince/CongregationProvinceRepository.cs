namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.CongregationProvince
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationProvinceRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationProvince_Manage through IDapperHandler; the creator and updater columns come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationProvinceRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationProvinceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the provinces of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Provinces tab of the congregation form.
        /// Request Flow: ICongregationProvinceService.GetProvinceListAsync() -> ICongregationProvinceRepository.GetProvinceListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the congregation, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationProvinceListResult.
        /// </remarks>
        /// <param name="query">The congregation, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationProvinceListResult>> GetProvinceListAsync(CongregationProvinceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, query.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationProvinceManage, parameters, async grid => new PagedResult<CongregationProvinceListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationProvinceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one province with the name of its congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the province form.
        /// Request Flow: ICongregationProvinceService.GetProvinceByIdAsync() -> ICongregationProvinceRepository.GetProvinceByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted province, or one of a deleted congregation, is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The province, or null.
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>The province or null.</returns>
        public async Task<CongregationProvinceResult?> GetProvinceByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var province = await dapperHandler.QueryFirstOrDefaultAsync<CongregationProvinceResult>(StoredProcedure.CongregationProvinceManage, parameters, CommandType.StoredProcedure);
            return province;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a province to a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the Provinces tab.
        /// Request Flow: ICongregationProvinceService.AddProvinceAsync() -> ICongregationProvinceRepository.AddProvinceAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure checks the congregation, the name, the country and the state.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or a negative CongregationProvinceSaveStatus.
        /// </remarks>
        /// <param name="input">The congregation and the values of the new province.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<int> AddProvinceAsync(CongregationProvinceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.ProvinceNameMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: CongregationLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.CongregationProvince.ProvincialSuperior, input.ProvincialSuperior, DbType.String, size: CongregationLimits.ProvincialSuperiorMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: CongregationLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationProvinceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a province.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the Provinces tab.
        /// Request Flow: ICongregationProvinceService.UpdateProvinceAsync() -> ICongregationProvinceRepository.UpdateProvinceAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the congregation of a province never changes.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationProvinceSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<int> UpdateProvinceAsync(CongregationProvinceUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: CongregationLimits.ProvinceNameMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: CongregationLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.CongregationProvince.ProvincialSuperior, input.ProvincialSuperior, DbType.String, size: CongregationLimits.ProvincialSuperiorMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: CongregationLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationProvinceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a province.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Provinces tab.
        /// Request Flow: ICongregationProvinceService.DeleteProvinceAsync() -> ICongregationProvinceRepository.DeleteProvinceAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while a diocese uses the province.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationProvinceSaveStatus.
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<int> DeleteProvinceAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationProvinceManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
