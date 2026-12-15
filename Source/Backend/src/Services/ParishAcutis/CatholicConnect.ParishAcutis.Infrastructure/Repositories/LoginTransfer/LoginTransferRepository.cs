namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.LoginTransfer
{
    /// <summary>
    /// Dapper implementation of ILoginTransferRepository over dbo.usp_LoginTransfer_Manage. No try/catch, no logging and no ResultArgs: the service owns those.
    /// The creator is the signed-in Acutis user of UserContextData, never a value of the request.
    /// </summary>
    public class LoginTransferRepository(IDapperHandler dapperHandler, UserContextData userContext): ILoginTransferRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates a transfer that signs in as the administrator of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the diocese and parish grids.
        /// Repository Interaction: Calls dbo.usp_LoginTransfer_Manage with ActionId One (diocese) or Two (parish); CreatedBy is the signed-in Acutis user from UserContextData.
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <returns>The new transfer id, or the reason it was refused.</returns>
        public async Task<LoginTransferResult?> CreateAsync(LoginTransferPortal portal, int targetId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, portal == LoginTransferPortal.Diocese ? (int)DefaultNumber.One : (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.TargetId, targetId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.ExpiryMinutes, LoginTransferLimits.ExpiryMinutes, DbType.Int32);
            var transfer = await dapperHandler.QueryFirstOrDefaultAsync<LoginTransferResult>(StoredProcedure.LoginTransferManage, parameters, CommandType.StoredProcedure);
            return transfer;
        }

        /// <summary>
        /// Creates a transfer that signs in as one chosen user of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the Diocese Users and Parish Users pages.
        /// Repository Interaction: Calls dbo.usp_LoginTransfer_Manage with ActionId Four (diocese user) or Five (parish user), the diocese or parish id and the user id; the procedure
        /// checks that the user belongs to that diocese or parish and can sign in. CreatedBy is the signed-in Acutis user from UserContextData.
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <param name="userId">The id of the dbo.UserDetails account to sign in as.</param>
        /// <returns>The new transfer id, or the reason it was refused.</returns>
        public async Task<LoginTransferResult?> CreateForUserAsync(LoginTransferPortal portal, int targetId, int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, portal == LoginTransferPortal.Diocese ? (int)DefaultNumber.Four : (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.TargetId, targetId, DbType.Int32);
            parameters.Add(Params.Common.TargetUserId, userId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.ExpiryMinutes, LoginTransferLimits.ExpiryMinutes, DbType.Int32);
            var transfer = await dapperHandler.QueryFirstOrDefaultAsync<LoginTransferResult>(StoredProcedure.LoginTransferManage, parameters, CommandType.StoredProcedure);
            return transfer;
        }

        #endregion POST Methods
    }
}
