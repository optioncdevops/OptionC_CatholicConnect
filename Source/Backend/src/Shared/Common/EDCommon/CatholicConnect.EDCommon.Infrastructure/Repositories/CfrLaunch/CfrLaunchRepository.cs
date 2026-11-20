namespace CatholicConnect.EDCommon.Infrastructure.Repositories.CfrLaunch
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICfrLaunchRepository, shared by the Event and Donor services.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_UserLastApp_Manage through IDapperHandler with the names of Params.
    /// </summary>
    public class CfrLaunchRepository(IDapperHandler dapperHandler): ICfrLaunchRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the app an account signed in to last.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide at a CFR launch whether the person belongs in the other app.
        /// Request Flow: ICfrLaunchRouter.GetRedirectUrlAsync() -> CfrLaunchRepository.GetLastAppAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.UserLastAppManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Event, 2 Donor, 0 when none was recorded.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <returns>The app identifier, or 0.</returns>
        public async Task<int> GetLastAppAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            int appId = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.UserLastAppManage, parameters, CommandType.StoredProcedure);
            return appId;
        }

        /// <summary>
        /// Redeems a hand-over token: returns what was stored with it and deletes it.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign a person in to the second app after the first app proved them with CFR.
        /// Request Flow: CfrLaunchRouter.RedeemTransferAsync() -> CfrLaunchRepository.RedeemTransferAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the procedure deletes the row as it reads it, so a token works once, and answers nothing for a token older than 2 minutes.
        /// Repository Interaction: Runs StoredProcedure.CfrLaunchTransferManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: What CFR proved, or null when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="transferToken">The hand-over token.</param>
        /// <returns>What CFR proved, or null.</returns>
        public async Task<CfrLaunchExchangeResult?> RedeemTransferAsync(string transferToken)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.CfrLaunchTransfer.TransferToken, transferToken, DbType.AnsiStringFixedLength, size: 64);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<CfrLaunchTransferRowResult>(StoredProcedure.CfrLaunchTransferManage, parameters, CommandType.StoredProcedure);
            return row is null ? null : new CfrLaunchExchangeResult { Email = row.Email, CfrUserId = row.CfrUserId, Token = row.CfrLaunchToken, ProductId = row.CfrProductId };
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records that an account signed in to an app.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember the app for the next CFR launch.
        /// Request Flow: ICfrLaunchRouter -> CfrLaunchRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None; the procedure ignores an app other than 1 or 2.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.UserLastAppManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="appId">The app: 1 Event, 2 Donor.</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> RecordSignInAsync(int userId, int appId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.UserLastApp.AppId, appId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.UserLastAppManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        /// <summary>
        /// Stores what CFR proved, so the other app can sign the person in, and returns the hand-over token.
        /// </summary>
        /// <remarks>
        /// Purpose: Hand a person who opened one app from CFR over to the app they signed in to last, without a second CFR code.
        /// Request Flow: CfrLaunchRouter.GetRedirectUrlAsync() -> CfrLaunchRepository.CreateTransferAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the procedure deletes the expired rows, makes a random token and keeps the row for 2 minutes.
        /// Repository Interaction: Runs StoredProcedure.CfrLaunchTransferManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The hand-over token (64 hexadecimal characters).
        /// </remarks>
        /// <param name="exchange">What CFR proved at the launch.</param>
        /// <returns>The hand-over token.</returns>
        public async Task<string> CreateTransferAsync(CfrLaunchExchangeResult exchange)
        {
            ArgumentNullException.ThrowIfNull(exchange);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.CfrLaunchTransfer.Email, exchange.Email, DbType.String, size: 255);
            parameters.Add(Params.CfrLaunchTransfer.CfrUserId, exchange.CfrUserId, DbType.Guid);
            parameters.Add(Params.CfrLaunchTransfer.CfrLaunchToken, exchange.Token, DbType.String, size: 2000);
            parameters.Add(Params.CfrLaunchTransfer.CfrProductId, exchange.ProductId, DbType.Guid);
            string? token = await dapperHandler.ExecuteScalarAsync<string>(StoredProcedure.CfrLaunchTransferManage, parameters, CommandType.StoredProcedure);
            return token ?? string.Empty;
        }

        #endregion POST Methods
    }
}
