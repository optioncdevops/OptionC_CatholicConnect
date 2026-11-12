namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyTransfer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyTransferRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyTransfer_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class FamilyTransferRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyTransferRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the parishes and mission parishes of the diocese a family can move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish and Mission Parish selects of the Transfer Family dialog.
        /// Request Flow: IFamilyTransferService.GetTargetsAsync() -> IFamilyTransferRepository.GetTargetsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The main parishes of the diocese (the own one excluded) and every mission parish with its main parish, in one bounded list.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferManage with ActionId DefaultNumber.Two (options) through IDapperHandler.QueryAsync.
        /// Response Details: The targets.
        /// </remarks>
        /// <returns>The targets.</returns>
        public async Task<List<TransferTargetResult>> GetTargetsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var targets = await dapperHandler.QueryAsync<TransferTargetResult>(StoredProcedure.FamilyTransferManage, parameters, CommandType.StoredProcedure);
            return [.. targets];
        }

        /// <summary>
        /// Reads the transfers of a family of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family History page.
        /// Request Flow: IFamilyTransferService.GetHistoryAsync() -> IFamilyTransferRepository.GetHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A family of another parish has no rows; latest first.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferManage with ActionId DefaultNumber.Three (history) through IDapperHandler.QueryAsync.
        /// Response Details: The transfers.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The transfers.</returns>
        public async Task<List<FamilyTransferHistoryResult>> GetHistoryAsync(int familyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, familyId, DbType.Int32);
            var history = await dapperHandler.QueryAsync<FamilyTransferHistoryResult>(StoredProcedure.FamilyTransferManage, parameters, CommandType.StoredProcedure);
            return [.. history];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves a family of the signed-in user's parish to another parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Transfer Family dialog.
        /// Request Flow: IFamilyTransferService.TransferAsync() -> IFamilyTransferRepository.TransferAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the family, the target and the codes and moves everything in one transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyTransferManage with ActionId DefaultNumber.One (transfer) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a FamilyTransferStatus.
        /// </remarks>
        /// <param name="input">The family, the target and the feedback.</param>
        /// <returns>The outcome of the transfer.</returns>
        public async Task<FamilyTransferSaveResult> TransferAsync(FamilyTransferDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            parameters.Add(Params.FamilyTransfer.ToParishId, input.ToParishId, DbType.Int32);
            parameters.Add(Params.FamilyTransfer.ToMissionParishId, input.ToMissionParishId, DbType.Int32);
            parameters.Add(Params.FamilyTransfer.PastorFeedback, input.PastorFeedback, DbType.String);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyTransferSaveResult>(StoredProcedure.FamilyTransferManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
