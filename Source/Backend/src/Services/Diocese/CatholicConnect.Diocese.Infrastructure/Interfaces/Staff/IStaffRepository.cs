namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Staff
{
    /// <summary>
    /// Repository interface for the staff screens of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Staff_Manage calls used by StaffService; the diocese, the caller and the audit user come from UserContextData.
    /// </summary>
    public interface IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff directory of the signed-in user's diocese: every diocese-portal account (the administrator and the staff) with the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff Details list.
        /// Request Flow: IStaffService.GetStaffListAsync() -> IStaffRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated by the API.
        /// Business Logic: Passes the paging, search and sort values and UserContextData.DioceseId; the procedure pages, sorts and searches in SQL.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page of StaffSummaryResult rows and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<StaffSummaryResult>> GetStaffListAsync(StaffQueryDTO query);

        /// <summary>
        /// Returns one staff member of the diocese with the role ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Staff form.
        /// Request Flow: IStaffService.GetStaffByIdAsync() -> IStaffRepository.GetStaffByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the id and UserContextData.DioceseId; a staff member of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (two result sets).
        /// Response Details: A StaffDetailResult, or null when not found.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The staff member, or null.</returns>
        Task<StaffDetailResult?> GetStaffByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Add and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: IStaffService.GetStaffOptionsAsync() -> IStaffRepository.GetStaffOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The roles, parishes and mission parishes are those of UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (eight result sets, read in order).
        /// Response Details: A StaffOptionsResult.
        /// </remarks>
        /// <returns>The form lists and the code setting.</returns>
        Task<StaffOptionsResult> GetStaffOptionsAsync();

        /// <summary>
        /// Returns the stored photo name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo of a staff member.
        /// Request Flow: IStaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Limited to a live staff member of UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The name, or null when the staff member is not found.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The stored file name holder, or null.</returns>
        Task<StaffFileNameResult?> GetPhotoNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member: the account, the roles, the profile and the staff row in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Add Staff form.
        /// Request Flow: IStaffService.AddStaffAsync() -> IStaffRepository.AddStaffAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated by the API and the procedure checks the database rules.
        /// Business Logic: Passes the fields, the roles as a JSON array, UserContextData.DioceseId and UserContextData.UserId as the creator; the password is encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new account id (above zero), or a negative StaffSaveStatus code.
        /// </remarks>
        /// <param name="input">The staff member to add.</param>
        /// <returns>The new account id, or a negative result code.</returns>
        Task<int> AddStaffAsync(StaffDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member: the account, the roles and the profile in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Edit Staff form.
        /// Request Flow: IStaffService.UpdateStaffAsync() -> IStaffRepository.UpdateStaffAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated by the API and the procedure checks the database rules.
        /// Business Logic: Passes the fields, UserContextData.DioceseId, UserContextData.UserId as the caller and the updater; the password is sent only when one was typed.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A StaffSaveStatus (Done, NotFound or a rule code).
        /// </remarks>
        /// <param name="input">The staff member to update.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<StaffSaveStatus> UpdateStaffAsync(StaffUpdateDTO input);

        /// <summary>
        /// Records the stored photo name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload.
        /// Request Flow: IStaffService.SavePhotoAsync() -> IStaffRepository.SavePhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The previous name is returned so the service can remove the replaced file.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A StaffFileOutcomeResult.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <param name="storedName">The server-chosen file name.</param>
        /// <returns>The outcome and the replaced file name.</returns>
        Task<StaffFileOutcomeResult> SavePhotoNameAsync(int id, string storedName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member (soft delete of the staff row, the person and the account).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of the Staff Details list.
        /// Request Flow: IStaffService.DeleteStaffAsync() -> IStaffRepository.DeleteStaffAsync() -> SQL Server.
        /// Validation Details: None; the procedure refuses the caller's own account.
        /// Business Logic: Passes the id, UserContextData.DioceseId, UserContextData.UserId as the caller and the audit user.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A StaffSaveStatus (Done, NotFound or OwnAccount).
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<StaffSaveStatus> DeleteStaffAsync(int id);

        /// <summary>
        /// Clears the stored photo name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo delete.
        /// Request Flow: IStaffService.DeletePhotoAsync() -> IStaffRepository.ClearPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The removed name is returned so the service can remove the file.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A StaffFileOutcomeResult.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The outcome and the removed file name.</returns>
        Task<StaffFileOutcomeResult> ClearPhotoNameAsync(int id);

        #endregion DELETE Methods
    }
}
