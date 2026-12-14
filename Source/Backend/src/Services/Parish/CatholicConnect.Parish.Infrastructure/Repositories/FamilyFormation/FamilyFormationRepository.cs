namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyFormation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyFormationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyFormation_Manage through IDapperHandler for the parish, the user and the role of UserContextData; only Result DTOs leave this
    ///   layer.
    /// </summary>
    public class FamilyFormationRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyFormationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests awaiting the signed-in user's parish, or of every request involving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Requests and History tabs of the Family Formations page.
        /// Request Flow: IFamilyFormationService.GetRequestsAsync() -> IFamilyFormationRepository.GetRequestsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Awaiting: Pending Partner at the partner parish, Pending Destination at the destination; every: requesting, partner or destination; none
        /// for role 10.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyFormationListResult.
        /// </remarks>
        /// <param name="query">The list, the status filter, the paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyFormationListResult>> GetRequestsAsync(FamilyFormationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Five);
            parameters.Add(Params.FamilyFormation.Box, (byte)query.Box, DbType.Byte);
            parameters.Add(Params.FamilyFormation.Status, query.Status is null ? null : (byte)query.Status, DbType.Byte);
            return await ReadPageAsync<FamilyFormationListResult>(parameters, query);
        }

        /// <summary>
        /// Reads a request with its two members and its history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details dialog and the approval dialog.
        /// Request Flow: IFamilyFormationService.GetRequestAsync() -> IFamilyFormationRepository.GetRequestAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets in one round trip; rows only for the staff of the requesting, partner or destination parish.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Four (details) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The details, or null.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The details, or null.</returns>
        public async Task<FamilyFormationDetailResult?> GetRequestAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyFormationManage, parameters, async grid =>
            {
                var request = await grid.ReadFirstOrDefaultAsync<FamilyFormationResult>();
                var members = await grid.ReadAsync<FamilyFormationMemberResult>();
                var history = await grid.ReadAsync<FamilyFormationActionResult>();
                return request is null ? null : new FamilyFormationDetailResult { Request = request, Members = [.. members], History = [.. history] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads one page of the members of the signed-in user's parish who may take part in a formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member pickers of the request form.
        /// Request Flow: IFamilyFormationService.GetCandidatesAsync() -> IFamilyFormationRepository.GetCandidatesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Live, active, unarchived members of any age of the caller's parish, with whether each is an adult (script 870); search on reference and name.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Three (candidates) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyFormationCandidateResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyFormationCandidateResult>> GetCandidatesAsync(FamilyFormationPickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return await ReadPageAsync<FamilyFormationCandidateResult>(NewParameters(DefaultNumber.Three), query);
        }

        /// <summary>
        /// Reads one page of the members of the partner parish who may take part in a formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member picker of the other parish on the request form.
        /// Request Flow: IFamilyFormationService.GetPartnerCandidatesAsync() -> IFamilyFormationRepository.GetPartnerCandidatesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Staff only, a live main parish other than the caller's; live, active, unarchived members without the date of birth; every read audited
        /// (script 870).
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Thirteen (partner candidates) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyFormationCandidateResult.
        /// </remarks>
        /// <param name="query">The partner parish and the paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyFormationCandidateResult>> GetPartnerCandidatesAsync(FamilyFormationPartnerCandidateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Thirteen);
            parameters.Add(Params.FamilyFormation.PartnerParishId, query.ParishId, DbType.Int32);
            return await ReadPageAsync<FamilyFormationCandidateResult>(parameters, query);
        }

        /// <summary>
        /// Reads one page of the parishes of every diocese other than the signed-in user's.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the partner parish picker of the request form.
        /// Request Flow: IFamilyFormationService.GetParishesAsync() -> IFamilyFormationRepository.GetParishesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live main parishes of every diocese (F7) other than the caller's; search on parish, diocese and city.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Nine (parishes) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyFormationParishResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyFormationParishResult>> GetParishesAsync(FamilyFormationPickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return await ReadPageAsync<FamilyFormationParishResult>(NewParameters(DefaultNumber.Nine), query);
        }

        /// <summary>
        /// Reads one page of the active households of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the optional household picker of the destination's approval dialog.
        /// Request Flow: IFamilyFormationService.GetHouseholdsAsync() -> IFamilyFormationRepository.GetHouseholdsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The active households of the caller's parish (F12); search on reference and name.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Ten (households) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyFormationHouseholdResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyFormationHouseholdResult>> GetHouseholdsAsync(FamilyFormationPickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return await ReadPageAsync<FamilyFormationHouseholdResult>(NewParameters(DefaultNumber.Ten), query);
        }

        /// <summary>
        /// Reads the formations a family of the signed-in user's parish was a previous family or the new family of.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Formation section of the Family History page.
        /// Request Flow: IFamilyFormationService.GetFamilyFormationsAsync() -> IFamilyFormationRepository.GetFamilyFormationsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Staff of the family's current parish only; latest first.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Eleven (family formations) through IDapperHandler.QueryAsync.
        /// Response Details: The formations.
        /// </remarks>
        /// <param name="familyId">The family.</param>
        /// <returns>The formations.</returns>
        public async Task<List<FamilyFormationListResult>> GetFamilyFormationsAsync(int familyId)
        {
            var parameters = NewParameters(DefaultNumber.Eleven);
            parameters.Add(Params.Common.FamilyId, familyId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<FamilyFormationListResult>(StoredProcedure.FamilyFormationManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the lists of the request form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the relationship, country and state selects of the request form and its address defaults.
        /// Request Flow: IFamilyFormationService.GetOptionsAsync() -> IFamilyFormationRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Four result sets in one round trip; no relationship for role 10.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Twelve (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<FamilyFormationOptionsResult> GetOptionsAsync()
        {
            var parameters = NewParameters(DefaultNumber.Twelve);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyFormationManage, parameters, async grid => new FamilyFormationOptionsResult
            {
                Relationships = [.. await grid.ReadAsync<FamilyFormationRelationshipResult>()],
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                Setting = await grid.ReadFirstOrDefaultAsync<HouseholdSettingResult>() ?? new HouseholdSettingResult()
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family formation request of parish staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the request form of the Family Formations page.
        /// Request Flow: IFamilyFormationService.AddRequestAsync() -> IFamilyFormationRepository.AddRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the members (of the caller's parish or the partner parish), the relationships, the head (an adult), the destination
        /// and the active requests, generates the reference and notifies the parish that must act (script 870).
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.One (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row and the request identifier.
        /// </remarks>
        /// <param name="input">The members and their relationships, the partner parish, the head, the destination and the new family's details.</param>
        /// <returns>The outcome and the request identifier.</returns>
        public async Task<FamilyFormationSaveResult> AddRequestAsync(FamilyFormationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.One);
            parameters.Add(Params.FamilyFormation.Members, ToMemberTable(input.Members).AsTableValuedParameter(StoredProcedure.FamilyFormationMemberType));
            parameters.Add(Params.FamilyFormation.PartnerParishId, input.PartnerParishId, DbType.Int32);
            parameters.Add(Params.FamilyFormation.HeadMemberId, input.HeadMemberId, DbType.Int32);
            parameters.Add(Params.FamilyFormation.DestinationParishId, input.DestinationParishId, DbType.Int32);
            parameters.Add(Params.FamilyFormation.FamilyName, input.FamilyName.Trim(), DbType.String, size: FamilyLimits.NameMaxLength);
            parameters.Add(Params.FamilyFormation.HomePhone, input.HomePhone.Trim(), DbType.String, size: FamilyLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: FamilyLimits.EmailMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1.Trim(), DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, string.IsNullOrWhiteSpace(input.AddressLine2) ? null : input.AddressLine2.Trim(), DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode.Trim(), DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.FamilyFormation.ProposedOn, input.ProposedOn?.Date, DbType.Date);
            parameters.Add(Params.FamilyFormation.Remarks, string.IsNullOrWhiteSpace(input.Remarks) ? null : input.Remarks.Trim(), DbType.String, size: FamilyFormationLimits.RemarksMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyFormationSaveResult>(StoredProcedure.FamilyFormationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending request of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Request action of the Family Formations page.
        /// Request Flow: IFamilyFormationService.CancelRequestAsync() -> IFamilyFormationRepository.CancelRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only the requesting parish, only while Pending Partner or Pending Destination.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Two (cancel) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyFormationSaveResult> CancelRequestAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyFormationSaveResult>(StoredProcedure.FamilyFormationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Approves a request for the partner parish, or for the destination parish, which completes the formation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Formations page.
        /// Request Flow: IFamilyFormationService.ApproveRequestAsync() -> IFamilyFormationRepository.ApproveRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the turn and the members again; the destination's approval creates the family and moves the two members in one
        /// transaction (F23 to F25).
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Six (approve) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request, the note, the new family's code and the household.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyFormationSaveResult> ApproveRequestAsync(FamilyFormationApprovalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewDecisionParameters(DefaultNumber.Six, input);
            parameters.Add(Params.FamilyFormation.NewFamilyCode, string.IsNullOrWhiteSpace(input.NewFamilyCode) ? null : input.NewFamilyCode.Trim(), DbType.String, size: FamilyLimits.CodeMaxLength);
            parameters.Add(Params.Common.HouseholdId, input.HouseholdId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyFormationSaveResult>(StoredProcedure.FamilyFormationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Rejects a request (the parish whose turn it is).
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Formations page.
        /// Request Flow: IFamilyFormationService.RejectRequestAsync() -> IFamilyFormationRepository.RejectRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The partner parish while Pending Partner, the destination while Pending Destination; the requesting parish is notified.
        /// Repository Interaction: Runs StoredProcedure.FamilyFormationManage with ActionId DefaultNumber.Seven (reject) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<FamilyFormationSaveResult> RejectRequestAsync(FamilyFormationRejectDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewDecisionParameters(DefaultNumber.Seven, input);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyFormationSaveResult>(StoredProcedure.FamilyFormationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameters of a call: the action and the signed-in user's parish, user and role.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters NewParameters(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameters of a decision: the request and the trimmed note.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="input">The request and the note.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters NewDecisionParameters(DefaultNumber action, FamilyFormationRejectDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(action);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.FamilyFormation.Note, string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), DbType.String, size: FamilyFormationLimits.NoteMaxLength);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the members of a request (Parish.FamilyFormationMemberType: Seq from 1 in the order of the form, MemberId,
        /// RelationshipTypeId).
        /// </summary>
        /// <param name="members">The members.</param>
        /// <returns>The table to pass as StoredProcedure.FamilyFormationMemberType.</returns>
        public static DataTable ToMemberTable(IEnumerable<FamilyFormationMemberDTO> members)
        {
            ArgumentNullException.ThrowIfNull(members);
            var table = new DataTable();
            table.Columns.Add(nameof(FamilyFormationMemberResult.Seq), typeof(int));
            table.Columns.Add(nameof(FamilyFormationMemberDTO.MemberId), typeof(int));
            table.Columns.Add(nameof(FamilyFormationMemberDTO.RelationshipTypeId), typeof(int));
            int seq = 0;
            foreach (var member in members)
            {
                table.Rows.Add(++seq, member.MemberId, member.RelationshipTypeId);
            }

            return table;
        }

        /// <summary>
        /// Adds the paging, search and sort of a query and reads the page and the total count in one round trip.
        /// </summary>
        /// <typeparam name="T">The row type.</typeparam>
        /// <param name="parameters">The parameters of the call.</param>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<T>> ReadPageAsync<T>(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyFormationManage, parameters, async grid => new PagedResult<T>
            {
                Items = [.. await grid.ReadAsync<T>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion Helpers
    }
}
