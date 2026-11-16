namespace CatholicConnect.Parish.Infrastructure.Repositories.Baptism
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IBaptismRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Baptism_Manage through IDapperHandler for the parish and the caller of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class BaptismRepository(IDapperHandler dapperHandler, UserContextData userContext): IBaptismRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the baptism register of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid.
        /// Request Flow: IBaptismService.GetBaptismListAsync() -> IBaptismRepository.GetBaptismListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search, sort and date range as given and reads the page and the total count in one round trip; a caller of role 10
        /// sees the own family's entries only (the procedure applies it).
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of BaptismListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<BaptismListResult>> GetBaptismListAsync(SacramentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            parameters.Add(Params.Sacrament.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Sacrament.ToDate, query.ToDate, DbType.Date);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BaptismManage, parameters, async grid => new PagedResult<BaptismListResult>
            {
                Items = [.. await grid.ReadAsync<BaptismListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one baptism entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IBaptismService.GetBaptismByIdAsync() -> IBaptismRepository.GetBaptismByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An entry of another parish (or, for a caller of role 10, of another family) is not found.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The entry, or null.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The entry or null.</returns>
        public async Task<BaptismResult?> GetBaptismByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var baptism = await dapperHandler.QueryFirstOrDefaultAsync<BaptismResult>(StoredProcedure.BaptismManage, parameters, CommandType.StoredProcedure);
            return baptism;
        }

        /// <summary>
        /// Reads the defaults of the baptism form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show or hide the code field and prefill the place and the minister.
        /// Request Flow: IBaptismService.GetOptionsAsync() -> IBaptismRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish without a setting row has automatic codes and no prefix.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The defaults (empty when the parish is gone).
        /// </remarks>
        /// <returns>The defaults.</returns>
        public async Task<SacramentOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six);
            var options = await dapperHandler.QueryFirstOrDefaultAsync<SacramentOptionsResult>(StoredProcedure.BaptismManage, parameters, CommandType.StoredProcedure);
            return options ?? new SacramentOptionsResult { IsAutomaticCode = true };
        }

        /// <summary>
        /// Reads the data of a baptism certificate of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page.
        /// Request Flow: IBaptismService.GetCertificateAsync() -> IBaptismRepository.GetCertificateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The entry as for the edit form, then the parish header; an entry that is not readable gives null.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.Seven (certificate) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The entry and the parish header (with the logo file name, which the service reads), or null.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The certificate data or null.</returns>
        public async Task<SacramentCertificateResult<BaptismResult>?> GetCertificateAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var certificate = await dapperHandler.QueryMultipleAsync(StoredProcedure.BaptismManage, parameters, async grid =>
            {
                var entry = await grid.ReadFirstOrDefaultAsync<BaptismResult>();
                var parish = await grid.ReadFirstOrDefaultAsync<CertificateParishResult>();
                return entry is null ? null : new SacramentCertificateResult<BaptismResult> { Entry = entry, Parish = parish ?? new CertificateParishResult() };
            }, CommandType.StoredProcedure);
            return certificate;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a baptism entry to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IBaptismService.AddBaptismAsync() -> IBaptismRepository.AddBaptismAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the member, the one-baptism rule and the code,
        /// and generates the code from the counter when the parish has automatic codes.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a SacramentSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<SacramentSaveResult> AddBaptismAsync(BaptismDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: SacramentLimits.CodeMaxLength);
            AddBaptismParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentSaveResult>(StoredProcedure.BaptismManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a baptism entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IBaptismService.UpdateBaptismAsync() -> IBaptismRepository.UpdateBaptismAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the code is not sent (it never changes).
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SacramentSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<SacramentSaveResult> UpdateBaptismAsync(BaptismUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddBaptismParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentSaveResult>(StoredProcedure.BaptismManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a baptism entry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IBaptismService.DeleteBaptismAsync() -> IBaptismRepository.DeleteBaptismAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; an entry of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.BaptismManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a SacramentSaveStatus.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<SacramentSaveResult> DeleteBaptismAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentSaveResult>(StoredProcedure.BaptismManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the caller (whose role 10 limits the reads to the own family).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the columns a baptism add and update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddBaptismParameters(DynamicParameters parameters, BaptismDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.Member.FirstName, input.FirstName, DbType.String, size: SacramentLimits.NameMaxLength);
            parameters.Add(Params.Member.MiddleName, input.MiddleName, DbType.String, size: SacramentLimits.NameMaxLength);
            parameters.Add(Params.Member.LastName, input.LastName, DbType.String, size: SacramentLimits.NameMaxLength);
            parameters.Add(Params.Member.Gender, input.Gender, DbType.Byte);
            parameters.Add(Params.Member.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Baptism.PlaceOfBirth, input.PlaceOfBirth, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Sacrament.FatherName, input.FatherName, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Sacrament.MotherName, input.MotherName, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Baptism.BaptismName, input.BaptismName, DbType.String, size: SacramentLimits.NameMaxLength);
            parameters.Add(Params.Baptism.BaptismDate, input.BaptismDate, DbType.Date);
            parameters.Add(Params.Baptism.GodfatherName, input.GodfatherName, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Baptism.GodmotherName, input.GodmotherName, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Sacrament.Place, input.Place, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Sacrament.MinisterName, input.MinisterName, DbType.String, size: SacramentLimits.PersonNameMaxLength);
            parameters.Add(Params.Sacrament.BookNumber, input.BookNumber, DbType.String, size: SacramentLimits.BookMaxLength);
            parameters.Add(Params.Sacrament.BookPage, input.BookPage, DbType.String, size: SacramentLimits.BookMaxLength);
            parameters.Add(Params.Sacrament.EntryNumber, input.EntryNumber, DbType.String, size: SacramentLimits.BookMaxLength);
            parameters.Add(Params.Sacrament.Notations, input.Notations, DbType.String, size: SacramentLimits.NotationsMaxLength);
            parameters.Add(Params.Sacrament.Remarks, input.Remarks, DbType.String, size: SacramentLimits.RemarksMaxLength);
        }

        #endregion Helpers
    }
}
