namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Seminary
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISeminaryRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_AcutisSeminary_Manage through IDapperHandler; the signed-in user (UserContextData) is passed as @UserId for the creator and updater columns; the
    ///   stages are passed as a comma list; only Result DTOs and procedure outcomes leave this layer.
    /// </summary>
    public class SeminaryRepository(IDapperHandler dapperHandler, UserContextData userContext): ISeminaryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the seminaries of every owner.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Acutis Seminaries list.
        /// Request Flow: ISeminaryService.GetSeminaryListAsync() -> SeminaryRepository.GetSeminaryListAsync() -> SQL Server.
        /// Validation Details: None; AcutisSeminaryQueryDTOValidator ran before the action.
        /// Business Logic: Passes paging, search, sort and the owner type and status filters as given; the procedure pages, searches and sorts in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync: the rows, then TotalCount.
        /// Response Details: A PagedResult of AcutisSeminaryListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<AcutisSeminaryListResult>> GetSeminaryListAsync(AcutisSeminaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerType, query.OwnerType, DbType.Byte);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcutisSeminaryManage, parameters, async grid => new PagedResult<AcutisSeminaryListResult> { Items = [.. await grid.ReadAsync<AcutisSeminaryListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one seminary with its stages and its ownership transfers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Seminary form and the seminary details.
        /// Request Flow: ISeminaryService.GetSeminaryByIdAsync() -> SeminaryRepository.GetSeminaryByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result 1 is the seminary (no row when deleted or unknown), result 2 its stage ids, result 3 its transfers newest first; the lists are set on the seminary.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The seminary with its stage ids and transfers, or null.
        /// </remarks>
        /// <param name="id">The seminary identifier.</param>
        /// <returns>The seminary or null.</returns>
        public async Task<AcutisSeminaryResult?> GetSeminaryByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcutisSeminaryManage, parameters, async grid =>
            {
                var seminary = await grid.ReadFirstOrDefaultAsync<AcutisSeminaryResult>();
                var stages = (await grid.ReadAsync<int>()).ToList();
                var transfers = (await grid.ReadAsync<AcutisSeminaryTransferResult>()).ToList();
                if (seminary is not null)
                {
                    seminary.StageIds = stages;
                    seminary.Transfers = transfers;
                }

                return seminary;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the lists of the Add, Edit and Transfer Ownership forms.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the owner, province, Located In Diocese, State and Country selects.
        /// Request Flow: ISeminaryService.GetSeminaryOptionsAsync() -> SeminaryRepository.GetSeminaryOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read only, each list by name: dioceses not deleted or closed, active congregations, provinces, states and countries.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Seven (options) through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The five lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<AcutisSeminaryOptionsResult> GetSeminaryOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcutisSeminaryManage, parameters, async grid => new AcutisSeminaryOptionsResult { Dioceses = [.. await grid.ReadAsync<AcutisSeminaryOptionResult>()], Congregations = [.. await grid.ReadAsync<AcutisSeminaryOptionResult>()], Provinces = [.. await grid.ReadAsync<AcutisSeminaryProvinceOptionResult>()], States = [.. await grid.ReadAsync<AcutisSeminaryStateOptionResult>()], Countries = [.. await grid.ReadAsync<AcutisSeminaryCountryOptionResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary for the owner chosen on the form, with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add Seminary form.
        /// Request Flow: ISeminaryService.AddSeminaryAsync() -> SeminaryRepository.AddSeminaryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (CreatedBy); only the owner id that fits the owner type is sent (the diocese for 1, the congregation and province
        /// for 2); the texts are trimmed; the password is passed typed (nvarchar(40)) and encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Three (add) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or -1, -2, -3 or -6 (AcutisSeminaryLimits).
        /// </remarks>
        /// <param name="input">The owner, the seminary and its Administrator.</param>
        /// <returns>The new identifier or a negative result code.</returns>
        public async Task<int> AddSeminaryAsync(AcutisSeminaryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool congregation = input.OwnerType == AcutisSeminaryLimits.OwnerCongregation;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerType, input.OwnerType, DbType.Byte);
            parameters.Add(Params.Seminary.OwnerDioceseId, congregation ? null : input.OwnerDioceseId, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerCongregationId, congregation ? input.OwnerCongregationId : null, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerProvinceId, congregation ? input.OwnerProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: AcutisSeminaryLimits.NameMaxLength);
            parameters.Add(Params.Common.Abbreviation, input.Abbreviation?.Trim(), DbType.String, size: AcutisSeminaryLimits.AbbreviationMaxLength);
            parameters.Add(Params.Seminary.SeminaryType, input.SeminaryType, DbType.Byte);
            parameters.Add(Params.Seminary.StageIds, string.Join(',', input.StageIds), DbType.String, size: AcutisSeminaryLimits.StageIdsMaxLength);
            parameters.Add(Params.Seminary.LocatedInDioceseId, input.LocatedInDioceseId, DbType.Int32);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: AcutisSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: AcutisSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: AcutisSeminaryLimits.CityMaxLength);
            parameters.Add(Params.Seminary.County, input.County?.Trim(), DbType.String, size: AcutisSeminaryLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: AcutisSeminaryLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone?.Trim(), DbType.String, size: AcutisSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Fax, input.Fax?.Trim(), DbType.String, size: AcutisSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: AcutisSeminaryLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website?.Trim(), DbType.String, size: AcutisSeminaryLimits.EmailMaxLength);
            parameters.Add(Params.Common.AdminFirstName, input.AdminFirstName.Trim(), DbType.String, size: AcutisSeminaryLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.AdminLastName, input.AdminLastName.Trim(), DbType.String, size: AcutisSeminaryLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.AdminEmail, input.AdminEmail.Trim(), DbType.String, size: AcutisSeminaryLimits.AdminEmailMaxLength);
            parameters.Add(Params.Seminary.AdminMobile, input.AdminMobile?.Trim(), DbType.String, size: AcutisSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Seminary.AdminPassword, input.AdminPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcutisSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details and stages of a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit Seminary form.
        /// Request Flow: ISeminaryService.UpdateSeminaryAsync() -> SeminaryRepository.UpdateSeminaryAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryUpdateDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (UpdatedBy); the texts are trimmed; owner, Administrator and status are not sent.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Four (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or -1, -3 or -4 (AcutisSeminaryLimits).
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> UpdateSeminaryAsync(AcutisSeminaryUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: AcutisSeminaryLimits.NameMaxLength);
            parameters.Add(Params.Common.Abbreviation, input.Abbreviation?.Trim(), DbType.String, size: AcutisSeminaryLimits.AbbreviationMaxLength);
            parameters.Add(Params.Seminary.SeminaryType, input.SeminaryType, DbType.Byte);
            parameters.Add(Params.Seminary.StageIds, string.Join(',', input.StageIds), DbType.String, size: AcutisSeminaryLimits.StageIdsMaxLength);
            parameters.Add(Params.Seminary.LocatedInDioceseId, input.LocatedInDioceseId, DbType.Int32);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: AcutisSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: AcutisSeminaryLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: AcutisSeminaryLimits.CityMaxLength);
            parameters.Add(Params.Seminary.County, input.County?.Trim(), DbType.String, size: AcutisSeminaryLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: AcutisSeminaryLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone?.Trim(), DbType.String, size: AcutisSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Fax, input.Fax?.Trim(), DbType.String, size: AcutisSeminaryLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: AcutisSeminaryLimits.EmailMaxLength);
            parameters.Add(Params.Common.Website, input.Website?.Trim(), DbType.String, size: AcutisSeminaryLimits.EmailMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcutisSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Activates or deactivates a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list.
        /// Request Flow: ISeminaryService.SetSeminaryStatusAsync() -> SeminaryRepository.SetSeminaryStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryStatusDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId (UpdatedBy).
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Five (set status) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or -4 (AcutisSeminaryLimits.ResultNotFound).
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> SetSeminaryStatusAsync(AcutisSeminaryStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcutisSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Moves a seminary to a new owner and records the transfer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Transfer Ownership form.
        /// Request Flow: ISeminaryService.TransferSeminaryOwnershipAsync() -> SeminaryRepository.TransferSeminaryOwnershipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; AcutisSeminaryTransferDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.UserId as @UserId; only the owner id that fits the owner type is sent; the reason is trimmed; the procedure writes
        /// Seminary.OwnershipTransfer and moves the seminary in one transaction.
        /// Repository Interaction: Runs StoredProcedure.AcutisSeminaryManage with ActionId DefaultNumber.Six (transfer) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or -4, -5 or -6 (AcutisSeminaryLimits).
        /// </remarks>
        /// <param name="input">The seminary, the new owner, the reason and the effective date.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> TransferSeminaryOwnershipAsync(AcutisSeminaryTransferDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool congregation = input.OwnerType == AcutisSeminaryLimits.OwnerCongregation;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerType, input.OwnerType, DbType.Byte);
            parameters.Add(Params.Seminary.OwnerDioceseId, congregation ? null : input.OwnerDioceseId, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerCongregationId, congregation ? input.OwnerCongregationId : null, DbType.Int32);
            parameters.Add(Params.Seminary.OwnerProvinceId, congregation ? input.OwnerProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.Reason, input.Reason.Trim(), DbType.String, size: AcutisSeminaryLimits.ReasonMaxLength);
            parameters.Add(Params.Seminary.EffectiveDate, input.EffectiveDate, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcutisSeminaryManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
