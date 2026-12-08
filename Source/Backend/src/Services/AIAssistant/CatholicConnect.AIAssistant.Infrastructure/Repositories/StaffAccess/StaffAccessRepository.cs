namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.StaffAccess
{
    /// <summary>
    /// Dapper implementation of IStaffAccessRepository: AIAssistant.usp_StaffAccess_Check for the signed-in Acutis staff user (UserContextData), read fresh on every call.
    /// </summary>
    public class StaffAccessRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffAccessRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in staff user to one AI Integration page by AIAssistant.usp_StaffAccess_Check.
        /// </summary>
        /// <param name="featureId">The menu feature (ParishAcutis.ModuleFeature.Id).</param>
        /// <returns>0 no right (or the user is unknown, inactive or locked), 1 Read/Write, 2 Read only.</returns>
        public async Task<int> GetStaffAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.FeatureId, featureId, DbType.Int32);
            int right = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffAccessCheck, parameters, CommandType.StoredProcedure);
            return right;
        }

        #endregion GET Methods
    }
}
