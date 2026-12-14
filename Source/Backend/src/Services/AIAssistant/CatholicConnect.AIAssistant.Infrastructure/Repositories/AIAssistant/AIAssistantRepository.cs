namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIAssistant
{
    /// <summary>
    /// Dapper implementation of IAIAssistantRepository: AIAssistant.usp_Access_Resolve with the diocese, parish and user the service took from the verified token.
    /// </summary>
    public class AIAssistantRepository(IDapperHandler dapperHandler): IAIAssistantRepository
    {
        #region GET Methods

        /// <summary>
        /// Resolves the access of a portal user by AIAssistant.usp_Access_Resolve (the procedure answers one row, then the budgets, which this call does not read).
        /// </summary>
        /// <param name="access">The diocese, parish and user of the signed-in portal user.</param>
        /// <returns>The reason code and the account texts, or null when the procedure returned no row.</returns>
        public async Task<AIAssistantResult?> ResolveAccessAsync(AIAssistantDTO access)
        {
            ArgumentNullException.ThrowIfNull(access);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, access.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, access.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, access.UserId, DbType.Int32);
            var resolved = await dapperHandler.QueryFirstOrDefaultAsync<AIAssistantResult>(StoredProcedure.AccessResolve, parameters, CommandType.StoredProcedure);
            return resolved;
        }

        #endregion GET Methods
    }
}
