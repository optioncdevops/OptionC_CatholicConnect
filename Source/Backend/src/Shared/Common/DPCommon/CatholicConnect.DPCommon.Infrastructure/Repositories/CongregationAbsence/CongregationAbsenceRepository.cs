namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationAbsence
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationAbsenceRepository for the DPCommon library (the absences of the members of a congregation present in a diocese,
    /// RC8).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationAbsence_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the request;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class CongregationAbsenceRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationAbsenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the absences of a presence or of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Away And Abroad tab of Congregation Details (presence) or of Member Details (member).
        /// Request Flow: ICongregationAbsenceService.GetListAsync() -> ICongregationAbsenceRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence or member of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.Six (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationAbsenceListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and the status filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationAbsenceListResult>> GetListAsync(CongregationType type, CongregationAbsenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, query.MemberId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationAbsenceManage, parameters, async grid => new PagedResult<CongregationAbsenceListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationAbsenceListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one absence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Absence dialog.
        /// Request Flow: ICongregationAbsenceService.GetByIdAsync() -> ICongregationAbsenceRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An absence of another diocese or type, or of an unlinked member, gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.Five (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The absence, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The absence, or null when it is not found.</returns>
        public async Task<CongregationAbsenceDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationAbsenceDetailResult>(StoredProcedure.CongregationAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the purposes, the countries and the diocese's country for the absence dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: The Purpose and Country selects of the absence dialog (no lookup endpoint is reachable with features 71 / 72, RC1 open item 6).
        /// Request Flow: ICongregationAbsenceService.GetOptionsAsync() -> ICongregationAbsenceRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active rows of dbo.AbsencePurpose and dbo.Country, and dbo.Diocese.CountryId of the signed-in user's diocese.
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.Seven (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The purposes, the countries and the diocese's country.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The options.</returns>
        public async Task<CongregationAbsenceOptionsResult> GetOptionsAsync(CongregationType type)
        {
            var parameters = Scope(DefaultNumber.Seven, type);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationAbsenceManage, parameters, async grid => new CongregationAbsenceOptionsResult
            {
                Purposes = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                Countries = [.. await grid.ReadAsync<CongregationLookupOptionResult>()],
                DioceseCountryId = await grid.ReadSingleOrDefaultAsync<int?>()
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an absence to a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Absence dialog.
        /// Request Flow: ICongregationAbsenceService.AddAsync() -> ICongregationAbsenceRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a member of another diocese or type (0), an inactive country (-5) or purpose (-6), return dates before the start (-7) and an
        /// overlap with another absence of the member (-98); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationAbsenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, type, input);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Absence dialog.
        /// Request Flow: ICongregationAbsenceService.UpdateAsync() -> ICongregationAbsenceRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The refusals of the insert; the member never changes; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationAbsenceUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, type, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the return of an absence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Record Return dialog.
        /// Request Flow: ICongregationAbsenceService.RecordReturnAsync() -> ICongregationAbsenceRepository.RecordReturnAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses an absence of another diocese or type (0), a return before the start (-7), a return already recorded (-97) and a return that
        /// makes the absence overlap a later one (-98).
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.Three (record return) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 recorded, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its return date.</param>
        /// <returns>1 recorded, or a refusal code.</returns>
        public async Task<int> RecordReturnAsync(CongregationType type, CongregationAbsenceReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationAbsence.ReturnDate, input.ReturnDate, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an absence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Away And Abroad tabs (an absence entered by mistake).
        /// Request Flow: ICongregationAbsenceService.DeleteAsync() -> ICongregationAbsenceRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An absence of another diocese or type is not found (0).
        /// Repository Interaction: Runs StoredProcedure.CongregationAbsenceManage with ActionId DefaultNumber.Four (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationAbsenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the type of the menu.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, CongregationType type)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of an insert or update with the scope and the absence fields.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationType type, CongregationAbsenceFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action, type);
            parameters.Add(Params.CongregationAbsence.AbsencePurposeId, input.AbsencePurposeId, DbType.Int32);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.CongregationAbsence.HostInstitution, input.HostInstitution, DbType.String, size: CongregationLimits.HostInstitutionMaxLength);
            parameters.Add(Params.CongregationAbsence.AddressAbroad, input.AddressAbroad, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.ContactPhone, input.ContactPhone, DbType.String, size: CongregationLimits.PhoneMaxLength);
            parameters.Add(Params.Common.ContactEmail, input.ContactEmail, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.CongregationAbsence.ExpectedReturnDate, input.ExpectedReturnDate, DbType.Date);
            parameters.Add(Params.CongregationAbsence.ReturnDate, input.ReturnDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
