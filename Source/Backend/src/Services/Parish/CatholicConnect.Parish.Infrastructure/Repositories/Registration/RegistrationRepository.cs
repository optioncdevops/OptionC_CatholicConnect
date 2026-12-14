namespace CatholicConnect.Parish.Infrastructure.Repositories.Registration
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRegistrationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Registration_Manage through IDapperHandler: the public actions by the registration key only (the parish is the key's), the staff actions
    ///   for the parish and the caller of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class RegistrationRepository(IDapperHandler dapperHandler, UserContextData userContext): IRegistrationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the public registration page of a key.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish card and the selects of the public registration page.
        /// Request Flow: IPublicRegistrationService.GetFormAsync() -> IRegistrationRepository.GetFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the key only; the procedure answers one empty card for an unknown key and nothing else; after the card come the countries, states,
        /// prefixes, ethnicities, blood groups, relationship types and the parish's study levels, programs and occupations, read in that order.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Six (public form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The card and the lists, or null.
        /// </remarks>
        /// <param name="key">The registration key.</param>
        /// <returns>The page, or null when the key is unknown.</returns>
        public async Task<RegistrationFormResult?> GetFormAsync(Guid key)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Registration.RegistrationKey, key, DbType.Guid);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationManage, parameters, async grid =>
            {
                var parish = await grid.ReadFirstOrDefaultAsync<RegistrationParishResult>();
                return parish is null ? null : new RegistrationFormResult
                {
                    Parish = parish,
                    Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                    States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                    Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                    Ethnicities = [.. await grid.ReadAsync<LookupResult>()],
                    BloodGroups = [.. await grid.ReadAsync<BloodGroupResult>()],
                    RelationshipTypes = [.. await grid.ReadAsync<LookupResult>()],
                    StudyLevels = [.. await grid.ReadAsync<LookupResult>()],
                    Programs = [.. await grid.ReadAsync<ProgramOptionResult>()],
                    Occupations = [.. await grid.ReadAsync<LookupResult>()]
                };
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads one page of the registrations of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Requests and Member Requests tabs of New Registrations.
        /// Request Flow: IRegistrationService.GetRegistrationsAsync() -> IRegistrationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish of the token, the filters, the search, the sort and the paging; the page and the count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of RegistrationListResult.
        /// </remarks>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<RegistrationListResult>> GetListAsync(RegistrationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Registration.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.Registration.Status, query.Status, DbType.Byte);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationManage, parameters, async grid => new PagedResult<RegistrationListResult>
            {
                Items = [.. await grid.ReadAsync<RegistrationListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one registration of the signed-in user's parish with its people.
        /// </summary>
        /// <remarks>
        /// Purpose: The View dialog of a registration.
        /// Request Flow: IRegistrationService.GetRegistrationAsync() -> IRegistrationRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A registration of another parish is not found; the people come with the head first.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Four (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The registration and its people, or null.
        /// </remarks>
        /// <param name="id">The registration identifier.</param>
        /// <returns>The registration and its people, or null.</returns>
        public async Task<RegistrationDetailResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationManage, parameters, async grid =>
            {
                var registration = await grid.ReadFirstOrDefaultAsync<RegistrationResult>();
                var members = await grid.ReadAsync<RegistrationPersonResult>();
                return registration is null ? null : new RegistrationDetailResult { Registration = registration, Members = [.. members] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the registration key of the signed-in user's parish and its switch.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration link shown on New Registrations.
        /// Request Flow: IRegistrationService.GetLinkAsync() -> IRegistrationRepository.GetLinkAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure creates the setting row with its defaults (and so the key) when the parish has none.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Seven (link) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The key and the switch, or null.
        /// </remarks>
        /// <returns>The key and the switch, or null when the parish is gone.</returns>
        public async Task<RegistrationLinkResult?> GetLinkAsync()
        {
            var parameters = Scope(DefaultNumber.Seven);
            var link = await dapperHandler.QueryFirstOrDefaultAsync<RegistrationLinkResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return link;
        }

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The family picker of the approval of a member registration.
        /// Request Flow: IRegistrationService.SearchFamiliesAsync() -> IRegistrationRepository.SearchFamiliesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live families of the parish by prefix of the name or code, by name; the inactive ones are listed with their state.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Eight (family search) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of RegistrationFamilyResult.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<RegistrationFamilyResult>> SearchFamiliesAsync(RegistrationFamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eight);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationManage, parameters, async grid => new PagedResult<RegistrationFamilyResult>
            {
                Items = [.. await grid.ReadAsync<RegistrationFamilyResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a public family registration.
        /// </summary>
        /// <remarks>
        /// Purpose: The family form of the public registration page.
        /// Request Flow: IPublicRegistrationService.SubmitFamilyAsync() -> IRegistrationRepository.SubmitFamilyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the people go as the table type StoredProcedure.RegistrationMemberType.
        /// Business Logic: No user: the parish is the key's; the procedure refuses a closed parish, a state not of its country, a lookup not valid and an e-mail of a
        /// live family or a waiting registration, and notifies the pastor.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.One (submit) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The key, the family and its people.</param>
        /// <returns>The outcome.</returns>
        public async Task<RegistrationSaveResult> SubmitFamilyAsync(PublicFamilyRegistrationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var members = ToMemberTable(input.Members);
            var parameters = Submission(input.Key, RegistrationKind.Family, members);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: FamilyLimits.NameMaxLength);
            parameters.Add(Params.Common.HomePhone, input.HomePhone, DbType.String, size: FamilyLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: FamilyLimits.EmailMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.IsMailingSameAsPhysical, input.IsMailingSameAsPhysical, DbType.Boolean);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RegistrationSaveResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves a public member registration.
        /// </summary>
        /// <remarks>
        /// Purpose: The member form of the public registration page.
        /// Request Flow: IPublicRegistrationService.SubmitMemberAsync() -> IRegistrationRepository.SubmitMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the person goes as one row of the table type StoredProcedure.RegistrationMemberType with the study level,
        /// program, occupation and annual income; the address goes as the physical address parameters of the family submission (no mailing address).
        /// Business Logic: No user: the parish is the key's; the procedure refuses a closed parish, a lookup not valid (a country, or a study level, program or
        /// occupation not of the parish), a state not of its country or missing, and the e-mail of a waiting member registration, and notifies the pastor.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.One (submit) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The key, the person and the person's address.</param>
        /// <returns>The outcome.</returns>
        public async Task<RegistrationSaveResult> SubmitMemberAsync(PublicMemberRegistrationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var members = ToMemberTable(input);
            var parameters = Submission(input.Key, RegistrationKind.Member, members);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RegistrationSaveResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a waiting registration of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Requests and Member Requests tabs.
        /// Request Flow: IRegistrationService.ApproveAsync() -> IRegistrationRepository.ApproveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the approver; the procedure creates the family and its members (or adds the member to the chosen family,
        /// or, without a family, makes a one-person family from the member's name, contacts and address, P61) with codes from the counters, in one transaction; no
        /// sign-in account is created (P35).
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Two (approve) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The registration and the family of a member.</param>
        /// <returns>The outcome.</returns>
        public async Task<RegistrationSaveResult> ApproveAsync(RegistrationApproveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RegistrationSaveResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Rejects a waiting registration of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Requests and Member Requests tabs.
        /// Request Flow: IRegistrationService.RejectAsync() -> IRegistrationRepository.RejectAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the decider; the reason is stored.
        /// Repository Interaction: Runs StoredProcedure.RegistrationManage with ActionId DefaultNumber.Three (reject) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The registration and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<RegistrationSaveResult> RejectAsync(RegistrationRejectDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Registration.Reason, input.Reason, DbType.String, size: RegistrationLimits.ReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<RegistrationSaveResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Turns the public registration link of the signed-in user's parish on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Enable Registration Link switch of New Registrations (saved on every toggle).
        /// Request Flow: IRegistrationService.SetLinkAsync() -> IRegistrationRepository.SetLinkAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; RegistrationLinkDTOValidator made sure the value is given.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; only dbo.Parish.IsMemberRegistrationEnabled changes. The switch is a
        /// column of the parish that the General Settings procedure owns, so its ActionId 6 is used (script 867) and not Parish.usp_Registration_Manage.
        /// Repository Interaction: Runs StoredProcedure.ParishSettingManage with ActionId DefaultNumber.Six (set registration switch) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 done, 0 the parish is gone or is a mission parish.
        /// </remarks>
        /// <param name="input">The switch value.</param>
        /// <returns>The outcome.</returns>
        public async Task<RegistrationSaveResult> SetLinkAsync(RegistrationLinkDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Registration.IsMemberRegistrationEnabled, input.IsOpen, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<RegistrationSaveResult>(StoredProcedure.ParishSettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a staff call: the action, the parish of the token and the caller.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of a public submission: the action, the key, the kind and the people. No parish and no user: the key decides the parish.
        /// </summary>
        /// <param name="key">The registration key.</param>
        /// <param name="kind">The kind of the registration.</param>
        /// <param name="members">The people as the table type.</param>
        /// <returns>The parameter set.</returns>
        public static DynamicParameters Submission(Guid key, RegistrationKind kind, DataTable members)
        {
            ArgumentNullException.ThrowIfNull(members);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Registration.RegistrationKey, key, DbType.Guid);
            parameters.Add(Params.Registration.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Registration.Members, members.AsTableValuedParameter(StoredProcedure.RegistrationMemberType));
            return parameters;
        }

        /// <summary>
        /// Adds the paging, search and sort of a list query.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Builds the table-valued parameter of the people of a submission (the columns in the order of Parish.RegistrationMemberType; a missing value is DBNull).
        /// The study level, program, occupation and annual income are DBNull here: a family registration does not ask for them.
        /// </summary>
        /// <param name="members">The people of the form.</param>
        /// <returns>The table to pass as StoredProcedure.RegistrationMemberType.</returns>
        public static DataTable ToMemberTable(IReadOnlyList<FamilyMemberProfileDTO> members)
        {
            ArgumentNullException.ThrowIfNull(members);
            var table = new DataTable();
            table.Columns.Add("RowNo", typeof(int));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.PrefixId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.FirstName), typeof(string));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.MiddleName), typeof(string));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.LastName), typeof(string));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.DateOfBirth), typeof(DateTime));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.Gender), typeof(byte));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.IsHispanic), typeof(bool));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.EthnicityId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.RelationshipTypeId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.Email), typeof(string));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.Mobile), typeof(string));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.BloodGroupId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.MaritalStatus), typeof(byte));
            table.Columns.Add(nameof(FamilyMemberProfileDTO.IsHead), typeof(bool));
            table.Columns.Add(nameof(PublicMemberRegistrationDTO.StudyLevelId), typeof(int));
            table.Columns.Add(nameof(PublicMemberRegistrationDTO.ProgramId), typeof(int));
            table.Columns.Add(nameof(PublicMemberRegistrationDTO.OccupationId), typeof(int));
            table.Columns.Add(nameof(PublicMemberRegistrationDTO.AnnualIncome), typeof(decimal));
            for (int index = 0; index < members.Count; index++)
            {
                var member = members[index];
                table.Rows.Add(index + 1, Value(member.PrefixId), member.FirstName, Value(member.MiddleName), member.LastName, Value(member.DateOfBirth), Value(member.Gender), Value(member.IsHispanic),
                    member.EthnicityId, member.RelationshipTypeId, Value(member.Email), member.Mobile, Value(member.BloodGroupId), Value(member.MaritalStatus), member.IsHead, DBNull.Value, DBNull.Value, DBNull.Value,
                    DBNull.Value);
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of a member registration: the one row of the person (ToMemberTable of the profile) with the study level, program,
        /// occupation and annual income of the form filled in (DBNull when not given).
        /// </summary>
        /// <param name="member">The person of the member form.</param>
        /// <returns>The table to pass as StoredProcedure.RegistrationMemberType.</returns>
        public static DataTable ToMemberTable(PublicMemberRegistrationDTO member)
        {
            ArgumentNullException.ThrowIfNull(member);
            var table = ToMemberTable([member]);
            var row = table.Rows[0];
            row[nameof(PublicMemberRegistrationDTO.StudyLevelId)] = Value(member.StudyLevelId);
            row[nameof(PublicMemberRegistrationDTO.ProgramId)] = Value(member.ProgramId);
            row[nameof(PublicMemberRegistrationDTO.OccupationId)] = Value(member.OccupationId);
            row[nameof(PublicMemberRegistrationDTO.AnnualIncome)] = Value(member.AnnualIncome);
            return table;
        }

        /// <summary>
        /// The value of a DataTable cell: DBNull for a missing value, else the value itself.
        /// </summary>
        /// <param name="value">The value of the form.</param>
        /// <returns>The cell value.</returns>
        public static object Value(object? value)
        {
            return value ?? DBNull.Value;
        }

        #endregion Helpers
    }
}
