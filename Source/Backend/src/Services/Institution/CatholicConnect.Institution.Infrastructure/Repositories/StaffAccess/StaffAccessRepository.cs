namespace CatholicConnect.Institution.Infrastructure.Repositories.StaffAccess
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffAccessRepository for the Institution microservice (Institutions phase IN3, item IN3-6).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_StaffAccess_Manage (script 667) through IDapperHandler; the institution and the caller (the Admin check) come from UserContextData.
    /// </summary>
    public class StaffAccessRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffAccessRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the access of a staff person on every grantable feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The Access tab.
        /// Request Flow: StaffAccessService.GetStaffAccessAsync() -> StaffAccessRepository.GetStaffAccessAsync() -> SQL Server.
        /// Validation Details: StaffAccessQueryDTOValidator ran before the action.
        /// Business Logic: The procedure checks the row, the caller's Admin login and the person's login.
        /// Repository Interaction: Runs StoredProcedure.StaffAccessManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the outcome, then the features).
        /// Response Details: The outcome, the role of the person's login and the features.
        /// </remarks>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The outcome, the role and the features.</returns>
        public async Task<StaffAccessResult> GetStaffAccessAsync(int staffId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, staffId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffAccessManage, parameters, async grid => await grid.ReadSingleAsync<StaffAccessResult>() is { } head ? new StaffAccessResult { Result = head.Result, PortalRole = head.PortalRole, Features = [.. await grid.ReadAsync<StaffAccessFeatureResult>()] } : new StaffAccessResult(), CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the access of a staff person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Access tab.
        /// Request Flow: StaffAccessService.SaveStaffAccessAsync() -> StaffAccessRepository.SaveStaffAccessAsync() -> SQL Server.
        /// Validation Details: StaffAccessDTOValidator ran before the action.
        /// Business Logic: The features travel as one JSON array; features that are not grantable are ignored in SQL Server; UpdatedBy / CreatedBy is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.StaffAccessManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome (StaffAccessOutcome).
        /// </remarks>
        /// <param name="input">The staff row and the access per feature.</param>
        /// <returns>The outcome.</returns>
        public async Task<int> SaveStaffAccessAsync(StaffAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, input.StaffId, DbType.Int32);
            parameters.Add(Params.StaffAccess.Access, CommonMethods.SerializeObject(input.Features), DbType.String, size: -1);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffAccessManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
