namespace CatholicConnect.DPCommon.Infrastructure.Repositories.OwnerSeminary
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IOwnerSeminaryRepository for the DPCommon library.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_OwnerSeminary_Manage through IDapperHandler with the caller's owner scope from UserContextData (a congregation token: owner type 2 with its congregation and
    ///   province; otherwise owner type 1 with its diocese) and the caller as CreatedBy / UpdatedBy; only Result DTOs leave this layer.
    /// </summary>
    public class OwnerSeminaryRepository(IDapperHandler dapperHandler, UserContextData userContext): IOwnerSeminaryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the caller's seminaries (and, for a diocese, those standing in it).
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminaries list.
        /// Request Flow: OwnerSeminaryService.GetListAsync() -> OwnerSeminaryRepository.GetListAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryQueryDTOValidator ran before the action.
        /// Business Logic: Paged, searched and sorted in SQL Server; the page values are passed as given.
        /// Repository Interaction: Runs StoredProcedure.OwnerSeminaryManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<OwnerSeminaryListResult>> GetListAsync(OwnerSeminaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            bool congregation = userContext.CongregationId > 0;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerType, congregation ? OwnerSeminaryLimits.OwnerCongregation : OwnerSeminaryLimits.OwnerDiocese, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.OwnerDioceseId, congregation ? null : userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerCongregationId, congregation ? userContext.CongregationId : null, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.OwnerSeminaryManage, parameters, async grid => new PagedResult<OwnerSeminaryListResult> { Items = [.. await grid.ReadAsync<OwnerSeminaryListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one seminary the caller owns or that stands in the caller's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Seminary form and the seminary details.
        /// Request Flow: OwnerSeminaryService.GetByIdAsync() -> OwnerSeminaryRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Owner scope in SQL Server; result 1 the seminary, result 2 its stage ids.
        /// Repository Interaction: Runs StoredProcedure.OwnerSeminaryManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The seminary with its stages, or null.
        /// </remarks>
        /// <param name="id">The seminary.</param>
        /// <returns>The seminary, or null when the caller may not see it.</returns>
        public async Task<OwnerSeminaryResult?> GetByIdAsync(int id)
        {
            bool congregation = userContext.CongregationId > 0;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerType, congregation ? OwnerSeminaryLimits.OwnerCongregation : OwnerSeminaryLimits.OwnerDiocese, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.OwnerDioceseId, congregation ? null : userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerCongregationId, congregation ? userContext.CongregationId : null, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.OwnerSeminaryManage, parameters, async grid =>
            {
                var seminary = await grid.ReadFirstOrDefaultAsync<OwnerSeminaryResult>();
                var stages = (await grid.ReadAsync<int>()).ToList();
                seminary?.StageIds = stages;
                return seminary;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the lists of the Add and Edit Seminary form: dioceses, states and countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Located In Diocese, State and Country selects.
        /// Request Flow: OwnerSeminaryService.GetOptionsAsync() -> OwnerSeminaryRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only, by name.
        /// Repository Interaction: StoredProcedure.OwnerSeminaryManage, ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (three result sets).
        /// Response Details: The three lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<OwnerSeminaryOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.OwnerSeminaryManage, parameters, async grid => new OwnerSeminaryOptionsResult { Dioceses = [.. await grid.ReadAsync<OwnerSeminaryOptionResult>()], States = [.. await grid.ReadAsync<OwnerSeminaryStateOptionResult>()], Countries = [.. await grid.ReadAsync<OwnerSeminaryCountryOptionResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Seminary.
        /// Request Flow: OwnerSeminaryService.AddAsync() -> OwnerSeminaryRepository.AddAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryDTOValidator ran before the action.
        /// Business Logic: The owner is the caller's diocese or congregation (and province); the password is passed typed (nvarchar(40)) and encrypted in SQL Server; CreatedBy is the caller.
        /// Repository Interaction: Runs StoredProcedure.OwnerSeminaryManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id, or a negative result code.
        /// </remarks>
        /// <param name="input">The seminary and its Administrator.</param>
        /// <returns>The new id or a negative result code.</returns>
        public async Task<int> AddAsync(OwnerSeminaryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool congregation = userContext.CongregationId > 0;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerType, congregation ? OwnerSeminaryLimits.OwnerCongregation : OwnerSeminaryLimits.OwnerDiocese, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.OwnerDioceseId, congregation ? null : userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerCongregationId, congregation ? userContext.CongregationId : null, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerProvinceId, congregation && userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: OwnerSeminaryLimits.NameMaxLength);
            parameters.Add(Params.OwnerSeminary.Abbreviation, input.Abbreviation?.Trim(), DbType.String, size: OwnerSeminaryLimits.AbbreviationMaxLength);
            parameters.Add(Params.OwnerSeminary.SeminaryType, input.SeminaryType, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.StageIds, string.Join(',', input.StageIds), DbType.String, size: OwnerSeminaryLimits.StageIdsMaxLength);
            parameters.Add(Params.OwnerSeminary.LocatedInDioceseId, input.LocatedInDioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: OwnerSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: OwnerSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: OwnerSeminaryLimits.CityMaxLength);
            parameters.Add(Params.OwnerSeminary.County, input.County?.Trim(), DbType.String, size: OwnerSeminaryLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: OwnerSeminaryLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone?.Trim(), DbType.String, size: OwnerSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.OwnerSeminary.Fax, input.Fax?.Trim(), DbType.String, size: OwnerSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: OwnerSeminaryLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website?.Trim(), DbType.String, size: OwnerSeminaryLimits.EmailMaxLength);
            parameters.Add(Params.OwnerSeminary.AdminFirstName, input.AdminFirstName.Trim(), DbType.String, size: OwnerSeminaryLimits.PersonNameMaxLength);
            parameters.Add(Params.OwnerSeminary.AdminLastName, input.AdminLastName.Trim(), DbType.String, size: OwnerSeminaryLimits.PersonNameMaxLength);
            parameters.Add(Params.OwnerSeminary.AdminEmail, input.AdminEmail.Trim(), DbType.String, size: OwnerSeminaryLimits.AdminEmailMaxLength);
            parameters.Add(Params.OwnerSeminary.AdminMobile, input.AdminMobile?.Trim(), DbType.String, size: OwnerSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.OwnerSeminary.AdminPassword, input.AdminPassword, DbType.String, size: ReligiousPersonLimits.PasswordMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.OwnerSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Seminary.
        /// Request Flow: OwnerSeminaryService.UpdateAsync() -> OwnerSeminaryRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryUpdateDTOValidator ran before the action.
        /// Business Logic: Owner scope in SQL Server; UpdatedBy is the caller.
        /// Repository Interaction: Runs StoredProcedure.OwnerSeminaryManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> UpdateAsync(OwnerSeminaryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool congregation = userContext.CongregationId > 0;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerType, congregation ? OwnerSeminaryLimits.OwnerCongregation : OwnerSeminaryLimits.OwnerDiocese, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.OwnerDioceseId, congregation ? null : userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerCongregationId, congregation ? userContext.CongregationId : null, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: OwnerSeminaryLimits.NameMaxLength);
            parameters.Add(Params.OwnerSeminary.Abbreviation, input.Abbreviation?.Trim(), DbType.String, size: OwnerSeminaryLimits.AbbreviationMaxLength);
            parameters.Add(Params.OwnerSeminary.SeminaryType, input.SeminaryType, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.StageIds, string.Join(',', input.StageIds), DbType.String, size: OwnerSeminaryLimits.StageIdsMaxLength);
            parameters.Add(Params.OwnerSeminary.LocatedInDioceseId, input.LocatedInDioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: OwnerSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: OwnerSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: OwnerSeminaryLimits.CityMaxLength);
            parameters.Add(Params.OwnerSeminary.County, input.County?.Trim(), DbType.String, size: OwnerSeminaryLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: OwnerSeminaryLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone?.Trim(), DbType.String, size: OwnerSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.OwnerSeminary.Fax, input.Fax?.Trim(), DbType.String, size: OwnerSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: OwnerSeminaryLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website?.Trim(), DbType.String, size: OwnerSeminaryLimits.EmailMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.OwnerSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Activates or deactivates a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: OwnerSeminaryService.SetStatusAsync() -> OwnerSeminaryRepository.SetStatusAsync() -> SQL Server.
        /// Validation Details: OwnerSeminaryStatusDTOValidator ran before the action.
        /// Business Logic: Owner scope in SQL Server; UpdatedBy is the caller.
        /// Repository Interaction: Runs StoredProcedure.OwnerSeminaryManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or OwnerSeminaryLimits.ResultNotFound.
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>1 or OwnerSeminaryLimits.ResultNotFound.</returns>
        public async Task<int> SetStatusAsync(OwnerSeminaryStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool congregation = userContext.CongregationId > 0;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerType, congregation ? OwnerSeminaryLimits.OwnerCongregation : OwnerSeminaryLimits.OwnerDiocese, DbType.Byte);
            parameters.Add(Params.OwnerSeminary.OwnerDioceseId, congregation ? null : userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.OwnerSeminary.OwnerCongregationId, congregation ? userContext.CongregationId : null, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.OwnerSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
