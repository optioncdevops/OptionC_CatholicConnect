namespace CatholicConnect.Donor.Infrastructure.Repositories.Donor
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonorRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Donor_Manage through IDapperHandler with the names of Params. Every call passes @OrgId = UserContextData.OrganizationId
    ///   and @UserId = UserContextData.UserId; the procedure answers "not found" for anyone who is not a member of that organisation.
    /// </summary>
    public class DonorRepository(IDapperHandler dapperHandler, UserContextData userContext): IDonorRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donor list.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of the Admin.
        /// Request Flow: DonorService.GetListAsync() -> DonorRepository.GetListAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorListQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the join-date filter as dates and paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DonorListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the join-date filter.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<DonorListResult>> GetListAsync(DonorListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo, DbType.Date);
            OrganizationRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorManage, parameters, async grid => new PagedResult<DonorListResult> { Items = [.. await grid.ReadAsync<DonorListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The detail view and the edit form of the Admin.
        /// Request Flow: DonorService.GetByIdAsync() -> DonorRepository.GetByIdAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the member.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 4 (DefaultNumber.Four) with @DonorId.
        /// Response Details: The profile, or null when not a member of the organisation.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The profile, or null.</returns>
        public async Task<DonorProfileResult?> GetByIdAsync(int donorId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, donorId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<DonorProfileResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the stored photo file name of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo download of the Admin.
        /// Request Flow: DonorService.GetPhotoAsync() -> DonorRepository.GetPhotoFileNameAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None.
        /// Business Logic: Reads only the FileName column of the get action; passes the scope of the token.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 4 (DefaultNumber.Four) with @DonorId.
        /// Response Details: The file name row (FileName null when no photo), or null when not a member.
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The file name row, or null.</returns>
        public async Task<StoredFileResult?> GetPhotoFileNameAsync(int donorId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, donorId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<StoredFileResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns one page of the groups of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group Donors tab of the donor list.
        /// Request Flow: DonorService.GetGroupsAsync() -> DonorRepository.GetGroupsAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token and paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 9 (DefaultNumber.Nine) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of GroupListResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<GroupListResult>> GetGroupsAsync(DonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            OrganizationRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorManage, parameters, async grid => new PagedResult<GroupListResult> { Items = [.. await grid.ReadAsync<GroupListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the members of a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group members modal of the donor list.
        /// Request Flow: DonorService.GetGroupMembersAsync() -> DonorRepository.GetGroupMembersAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None.
        /// Business Logic: Result set 1 tells whether the group belongs to the token organisation; result set 2 holds the members.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 10 (DefaultNumber.Ten) with @GroupId through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The members, or null when the group is not one of the organisation.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The members, or null.</returns>
        public async Task<List<GroupMemberResult>?> GetGroupMembersAsync(int groupId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            var members = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorManage, parameters, async grid => await grid.ReadSingleAsync<bool>() ? [.. await grid.ReadAsync<GroupMemberResult>()] : (List<GroupMemberResult>?)null, CommandType.StoredProcedure);
            return members;
        }

        /// <summary>
        /// Returns one page of the donor access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Rights page.
        /// Request Flow: DonorService.GetRightsAsync() -> DonorRepository.GetRightsAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorQueryDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token and paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 7 (DefaultNumber.Seven) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DonorRightResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<DonorRightResult>> GetRightsAsync(DonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            OrganizationRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorManage, parameters, async grid => new PagedResult<DonorRightResult> { Items = [.. await grid.ReadAsync<DonorRightResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the default date range of the donor list: the earliest and latest join date of the listed members.
        /// </summary>
        /// <remarks>
        /// Purpose: The default Date From / Date To of the donor list's join-date filter.
        /// Request Flow: DonorService.GetDateRangeAsync() -> DonorRepository.GetDateRangeAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token; the procedure aggregates MemberSince over the rows ActionId 5 lists with no filter.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 13 (DefaultNumber.Thirteen) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The range; both dates null when the organisation has no listed member.
        /// </remarks>
        /// <returns>The range.</returns>
        public async Task<ListDateRangeResult> GetDateRangeAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Thirteen, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<ListDateRangeResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return row ?? new ListDateRangeResult();
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donor to the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Donor.
        /// Request Flow: DonorService.CreateAsync() -> DonorRepository.CreateAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorCreateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the profile (ProfileRepository.AddProfileParameters), the trimmed e-mail as varchar(50)
        /// and the typed password as nvarchar(50).
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, UserId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<DonorSaveResult> CreateAsync(DonorCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            ProfileRepository.AddProfileParameters(parameters, input);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.AnsiString, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<DonorSaveResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored photo file name of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the Admin.
        /// Request Flow: DonorService.UploadPhotoAsync() -> DonorRepository.SetPhotoAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; the name is generated by the service.
        /// Business Logic: Passes the scope of the token and the member.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 11 (DefaultNumber.Eleven) with @DonorId and @Image.
        /// Response Details: The outcome row (Outcome, UserId, PreviousFileName).
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <param name="fileName">The server-generated file name.</param>
        /// <returns>The outcome.</returns>
        public async Task<DonorPhotoResult> SetPhotoAsync(int donorId, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, donorId, DbType.Int32);
            parameters.Add(Params.Common.Image, fileName, DbType.AnsiString, size: ProfileLimits.ImageFileNameLength);
            var outcome = await dapperHandler.QuerySingleAsync<DonorPhotoResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the profile of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin's donor edit.
        /// Request Flow: DonorService.UpdateAsync() -> DonorRepository.UpdateAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorUpdateDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the member and the profile (ProfileRepository.AddProfileParameters); no e-mail.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, UserId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<DonorSaveResult> UpdateAsync(DonorUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, input.DonorId, DbType.Int32);
            ProfileRepository.AddProfileParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<DonorSaveResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the password of a donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog of the Admin's donor edit.
        /// Request Flow: DonorService.SetPasswordAsync() -> DonorRepository.SetPasswordAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorPasswordDTOValidator ran before the action.
        /// Business Logic: Passes the scope of the token, the donor and the typed password as nvarchar(50).
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 12 (DefaultNumber.Twelve).
        /// Response Details: The outcome row (Outcome, UserId).
        /// </remarks>
        /// <param name="input">The donor and the new password.</param>
        /// <returns>The outcome.</returns>
        public async Task<DonorSaveResult> SetPasswordAsync(DonorPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, input.DonorId, DbType.Int32);
            parameters.Add(Params.Common.Password, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<DonorSaveResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Promotes a donor or demotes an Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Promote / Demote of the donor list.
        /// Request Flow: DonorService.ChangeRoleAsync() -> DonorRepository.ChangeRoleAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorRoleDTOValidator ran before the action (role 2 or 3).
        /// Business Logic: Passes the scope of the token (the caller is the one never demoted), the member and the role.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 6 (DefaultNumber.Six) with @DonorId and @RoleId.
        /// Response Details: The outcome row (Outcome, UserId).
        /// </remarks>
        /// <param name="input">The member and the new role.</param>
        /// <returns>The outcome.</returns>
        public async Task<DonorSaveResult> ChangeRoleAsync(DonorRoleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, input.DonorId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DonorSaveResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the donor access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Donor Rights.
        /// Request Flow: DonorService.SaveRightsAsync() -> DonorRepository.SaveRightsAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None; DonorAccessDTOValidator ran before the action (1 to 100 distinct rows).
        /// Business Logic: Passes the scope of the token; the rows travel as the table type StoredProcedure.DonorAccessListType.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 8 (DefaultNumber.Eight) with @AccessList.
        /// Response Details: The outcome row (Outcome, RowsAffected).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        public async Task<AccessSaveResult> SaveRightsAsync(DonorAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = new DataTable();
            rows.Columns.Add(nameof(DonorAccessItemDTO.UserId), typeof(int));
            rows.Columns.Add(nameof(DonorAccessItemDTO.IsDmsAccess), typeof(bool));
            foreach (var item in input.Items)
            {
                rows.Rows.Add(item.UserId, item.IsDmsAccess);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.AccessList, rows.AsTableValuedParameter(StoredProcedure.DonorAccessListType));
            var outcome = await dapperHandler.QuerySingleAsync<AccessSaveResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a donor from the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Delete of the donor list.
        /// Request Flow: DonorService.DeleteAsync() -> DonorRepository.DeleteAsync() -> Donor.usp_Donor_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the scope of the token and the member; the procedure soft-deletes a role-3 member only.
        /// Repository Interaction: Donor.usp_Donor_Manage ActionId 3 (DefaultNumber.Three) with @DonorId.
        /// Response Details: The outcome row (Outcome, UserId).
        /// </remarks>
        /// <param name="donorId">The member.</param>
        /// <returns>The outcome.</returns>
        public async Task<DonorSaveResult> DeleteAsync(int donorId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, donorId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<DonorSaveResult>(StoredProcedure.DonorManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
