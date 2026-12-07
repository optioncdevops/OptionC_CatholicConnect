namespace CatholicConnect.DPCommon.Infrastructure.Repositories.UserSignature
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IUserSignatureRepository for the DPCommon library (the signature of a sign-in account, shared by the Diocese and
    /// Parish portals).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_UserSignature_Manage through IDapperHandler with the scope taken from UserContextData: the own scope passes the signed-in user's id and no
    ///   diocese or parish; the diocese scope passes UserContextData.DioceseId; the parish scope passes UserContextData.ParishId (0 when the token has none, which
    ///   matches no account). Only Result DTOs leave this layer.
    /// </summary>
    public class UserSignatureRepository(IDapperHandler dapperHandler, UserContextData userContext): IUserSignatureRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the stored signature file name of an account in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the file of the signature image answer.
        /// Request Flow: IUserSignatureService.GetSignatureAsync() -> IUserSignatureRepository.GetFileNameAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The own scope reads the signed-in user (the id argument is ignored); the diocese and parish scopes pass the token's diocese or parish.
        /// Repository Interaction: Runs StoredProcedure.UserSignatureManage with ActionId DefaultNumber.One (get file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name row, or null when the account is not found in the scope (or is a Member).
        /// </remarks>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <returns>The file name row, or null.</returns>
        public async Task<UserSignatureFileResult?> GetFileNameAsync(UserSignatureScope scope, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, scope == UserSignatureScope.Own ? userContext.UserId : id, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, scope == UserSignatureScope.Diocese ? userContext.DioceseId : null, DbType.Int32);
            parameters.Add(Params.Common.ParishId, scope == UserSignatureScope.Parish ? userContext.ParishId : null, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<UserSignatureFileResult>(StoredProcedure.UserSignatureManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the stored signature file name of an account in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded signature.
        /// Request Flow: IUserSignatureService.SaveSignatureAsync() -> IUserSignatureRepository.SetFileNameAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope as GetFileNameAsync does, the stored file name and UserContextData.UserId as UpdatedBy; the procedure returns the replaced file.
        /// Repository Interaction: Runs StoredProcedure.UserSignatureManage with ActionId DefaultNumber.Two (set) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous file name.
        /// </remarks>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome with the replaced file to remove.</returns>
        public async Task<UserSignatureOutcomeResult> SetFileNameAsync(UserSignatureScope scope, int id, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, scope == UserSignatureScope.Own ? userContext.UserId : id, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, scope == UserSignatureScope.Diocese ? userContext.DioceseId : null, DbType.Int32);
            parameters.Add(Params.Common.ParishId, scope == UserSignatureScope.Parish ? userContext.ParishId : null, DbType.Int32);
            parameters.Add(Params.Common.FileName, fileName, DbType.String, size: UserSignatureLimits.FileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<UserSignatureOutcomeResult>(StoredProcedure.UserSignatureManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Clears the stored signature file name of an account in the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove a signature.
        /// Request Flow: IUserSignatureService.DeleteSignatureAsync() -> IUserSignatureRepository.ClearFileNameAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope as GetFileNameAsync does and UserContextData.UserId as UpdatedBy; the procedure returns the cleared file.
        /// Repository Interaction: Runs StoredProcedure.UserSignatureManage with ActionId DefaultNumber.Three (clear) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the cleared file name.
        /// </remarks>
        /// <param name="scope">Whose signature: the signed-in user's own, or an account of the signed-in user's diocese or parish.</param>
        /// <param name="id">The account identifier; ignored for the own scope.</param>
        /// <returns>The outcome with the cleared file to remove.</returns>
        public async Task<UserSignatureOutcomeResult> ClearFileNameAsync(UserSignatureScope scope, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, scope == UserSignatureScope.Own ? userContext.UserId : id, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, scope == UserSignatureScope.Diocese ? userContext.DioceseId : null, DbType.Int32);
            parameters.Add(Params.Common.ParishId, scope == UserSignatureScope.Parish ? userContext.ParishId : null, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<UserSignatureOutcomeResult>(StoredProcedure.UserSignatureManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
