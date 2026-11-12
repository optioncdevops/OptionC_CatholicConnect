namespace CatholicConnect.Parish.Infrastructure.Repositories.Member
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMemberRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Member_Manage through IDapperHandler for the parish and the caller of UserContextData; only Result DTOs leave this layer; a password
    ///   travels in its parameter and is encrypted by the procedure.
    /// </summary>
    public class MemberRepository(IDapperHandler dapperHandler, UserContextData userContext): IMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live, not archived members of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members grid.
        /// Request Flow: IMemberService.GetMemberListAsync() -> IMemberRepository.GetMemberListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the caller and the role (a Member sees the own family only), the paging, search and sort as given, and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MemberBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MemberBaseResult>> GetMemberListAsync(MemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            AddScope(parameters);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MemberManage, parameters, async grid => new PagedResult<MemberBaseResult>
            {
                Items = [.. await grid.ReadAsync<MemberBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the archived members of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Archived Users grid.
        /// Request Flow: IMemberService.GetArchivedListAsync() -> IMemberRepository.GetArchivedListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The same scope and paging as the members list over the archived rows, latest archived first by default.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Nine (archived list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ArchivedMemberResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ArchivedMemberResult>> GetArchivedListAsync(MemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            AddScope(parameters);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MemberManage, parameters, async grid => new PagedResult<ArchivedMemberResult>
            {
                Items = [.. await grid.ReadAsync<ArchivedMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one member of the signed-in user's parish with its sacrament summary.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IMemberService.GetMemberByIdAsync() -> IMemberRepository.GetMemberByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another parish is not found; the password is never read.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The member and the sacraments, or null.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member and the sacraments, or null.</returns>
        public async Task<MemberDetailResult?> GetMemberByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.MemberManage, parameters, async grid =>
            {
                var member = await grid.ReadFirstOrDefaultAsync<MemberResult>();
                var sacrament = await grid.ReadFirstOrDefaultAsync<MemberSacramentResult>();
                return member is null ? null : new MemberDetailResult { Member = member, Sacrament = sacrament ?? new MemberSacramentResult { MemberId = member.Id } };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family, Prefix, Ethnicity, Blood Group, Relationship, Study Level, Program and Occupation selects and decide whether the Id field is shown.
        /// Request Flow: IMemberService.GetOptionsAsync() -> IMemberRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Nine result sets read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists and the setting.</returns>
        public async Task<MemberOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            AddScope(parameters);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MemberManage, parameters, async grid => new MemberOptionsResult
            {
                Families = [.. await grid.ReadAsync<FamilyOptionResult>()],
                Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                Ethnicities = [.. await grid.ReadAsync<LookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<BloodGroupResult>()],
                RelationshipTypes = [.. await grid.ReadAsync<LookupResult>()],
                StudyLevels = [.. await grid.ReadAsync<LookupResult>()],
                Programs = [.. await grid.ReadAsync<ProgramOptionResult>()],
                Occupations = [.. await grid.ReadAsync<LookupResult>()],
                Setting = await grid.ReadFirstOrDefaultAsync<MemberSettingResult>() ?? new MemberSettingResult()
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored photo file name of a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo.
        /// Request Flow: IMemberService.GetPhotoAsync() -> IMemberRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another parish, or one without a photo, gives null.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Ten (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<string?> GetPhotoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.MemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMemberService.AddMemberAsync() -> IMemberRepository.AddMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId, UserContextData.UserId as CreatedBy and the stored photo name; the procedure checks the family, the code, the lookups and the sign-in data, creates the sign-in account when access is given and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MemberSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The name the service stored the photo under, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<MemberSaveResult> AddMemberAsync(MemberDTO input, string? photoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: MemberLimits.CodeMaxLength);
            AddMemberParameters(parameters, input);
            parameters.Add(Params.Common.PhotoFileName, photoFileName, DbType.String, size: MemberLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MemberSaveResult>(StoredProcedure.MemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMemberService.UpdateMemberAsync() -> IMemberRepository.UpdateMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId, UserContextData.UserId as UpdatedBy and the stored photo name (null keeps the current one; RemovePhoto clears it); the procedure keeps the code, creates or changes the sign-in account and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous photo file name.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="photoFileName">The name the service stored a new photo under, or null.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<MemberSaveResult> UpdateMemberAsync(MemberUpdateDTO input, string? photoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddMemberParameters(parameters, input);
            parameters.Add(Params.Common.PhotoFileName, photoFileName, DbType.String, size: MemberLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Member.RemovePhoto, input.RemovePhoto && photoFileName is null, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MemberSaveResult>(StoredProcedure.MemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Archives a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive action of the Members grid.
        /// Request Flow: IMemberService.ArchiveMemberAsync() -> IMemberRepository.ArchiveMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a member of another parish and the head of a family, and switches the sign-in account off.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Seven (archive) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MemberSaveStatus.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome of the archive.</returns>
        public async Task<MemberSaveResult> ArchiveMemberAsync(int id)
        {
            return await RunByIdAsync(DefaultNumber.Seven, id);
        }

        /// <summary>
        /// Restores an archived member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The restore action of the Archived Users grid.
        /// Request Flow: IMemberService.RestoreMemberAsync() -> IMemberRepository.RestoreMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a member of another parish or one that is not archived, and switches the sign-in account on again when the member and the family are active.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Eight (restore) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MemberSaveStatus.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome of the restore.</returns>
        public async Task<MemberSaveResult> RestoreMemberAsync(int id)
        {
            return await RunByIdAsync(DefaultNumber.Eight, id);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members grid.
        /// Request Flow: IMemberService.DeleteMemberAsync() -> IMemberRepository.DeleteMemberAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a member of another parish and the head of a family, and deletes the sign-in account with the member.
        /// Repository Interaction: Runs StoredProcedure.MemberManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MemberSaveStatus.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<MemberSaveResult> DeleteMemberAsync(int id)
        {
            return await RunByIdAsync(DefaultNumber.Three, id);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Runs an action that takes the identifier only (delete, archive, restore) and returns its outcome row.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<MemberSaveResult> RunByIdAsync(DefaultNumber action, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MemberSaveResult>(StoredProcedure.MemberManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds the parish, the caller and the role of the signed-in user (the scope of every member call).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        public void AddScope(DynamicParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
        }

        /// <summary>
        /// Adds the paging, search and sort parameters of a list.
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
        /// Adds the member columns an add and an update share (the fields of MemberBaseDTO: the profile, the sign-in data and the sacrament summary).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddMemberParameters(DynamicParameters parameters, MemberBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            parameters.Add(Params.Member.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.Member.FirstName, input.FirstName, DbType.String, size: MemberLimits.NameMaxLength);
            parameters.Add(Params.Member.MiddleName, input.MiddleName, DbType.String, size: MemberLimits.NameMaxLength);
            parameters.Add(Params.Member.LastName, input.LastName, DbType.String, size: MemberLimits.NameMaxLength);
            parameters.Add(Params.Member.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Member.Gender, input.Gender, DbType.Byte);
            parameters.Add(Params.Member.IsHispanic, input.IsHispanic, DbType.Boolean);
            parameters.Add(Params.Member.EthnicityId, input.EthnicityId, DbType.Int32);
            parameters.Add(Params.Member.RelationshipTypeId, input.RelationshipTypeId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: MemberLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: MemberLimits.PhoneMaxLength);
            parameters.Add(Params.Member.BloodGroupId, input.BloodGroupId, DbType.Int32);
            parameters.Add(Params.Member.MaritalStatus, input.MaritalStatus, DbType.Byte);
            parameters.Add(Params.Common.StudyLevelId, input.StudyLevelId, DbType.Int32);
            parameters.Add(Params.Member.ProgramId, input.ProgramId, DbType.Int32);
            parameters.Add(Params.Member.OccupationId, input.OccupationId, DbType.Int32);
            parameters.Add(Params.Member.AnnualIncome, input.AnnualIncome, DbType.Decimal);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Member.HasPortalAccess, input.HasPortalAccess, DbType.Boolean);
            parameters.Add(Params.Member.LoginEmail, input.LoginEmail, DbType.String, size: MemberLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.Password, string.IsNullOrWhiteSpace(input.Password) ? null : input.Password, DbType.String, size: MemberLimits.PasswordMaxLength);
            parameters.Add(Params.Member.BaptismDate, input.BaptismDate, DbType.Date);
            parameters.Add(Params.Member.BaptismGodfather, input.BaptismGodfather, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.BaptismGodmother, input.BaptismGodmother, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.BaptismParish, input.BaptismParish, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.BaptismPastor, input.BaptismPastor, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.BaptismPlace, input.BaptismPlace, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.EucharistDate, input.EucharistDate, DbType.Date);
            parameters.Add(Params.Member.EucharistParish, input.EucharistParish, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.EucharistPastor, input.EucharistPastor, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.EucharistPlace, input.EucharistPlace, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.ConfirmationDate, input.ConfirmationDate, DbType.Date);
            parameters.Add(Params.Member.ConfirmationParish, input.ConfirmationParish, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.ConfirmationPastor, input.ConfirmationPastor, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.ConfirmationPlace, input.ConfirmationPlace, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.ConfirmationSponsor, input.ConfirmationSponsor, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.MatrimonyDate, input.MatrimonyDate, DbType.Date);
            parameters.Add(Params.Member.MatrimonyHusband, input.MatrimonyHusband, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.MatrimonyWife, input.MatrimonyWife, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.MatrimonyParish, input.MatrimonyParish, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.MatrimonyPastor, input.MatrimonyPastor, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.MatrimonyPlace, input.MatrimonyPlace, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.MatrimonyWitness1, input.MatrimonyWitness1, DbType.String, size: MemberLimits.WitnessMaxLength);
            parameters.Add(Params.Member.MatrimonyWitness2, input.MatrimonyWitness2, DbType.String, size: MemberLimits.WitnessMaxLength);
            parameters.Add(Params.Member.AnointingDate, input.AnointingDate, DbType.Date);
            parameters.Add(Params.Member.AnointingPlace, input.AnointingPlace, DbType.String, size: MemberLimits.AnointingPlaceMaxLength);
            parameters.Add(Params.Member.AnointingParish, input.AnointingParish, DbType.String, size: MemberLimits.AnointingPlaceMaxLength);
            parameters.Add(Params.Member.AnointingPastor, input.AnointingPastor, DbType.String, size: MemberLimits.SacramentNameMaxLength);
            parameters.Add(Params.Member.BurialPlace, input.BurialPlace, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
            parameters.Add(Params.Member.BurialRites, input.BurialRites, DbType.String, size: MemberLimits.SacramentPlaceMaxLength);
        }

        #endregion Helpers
    }
}
