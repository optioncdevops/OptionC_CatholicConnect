namespace CatholicConnect.Diocese.Infrastructure.Repositories.DioceseLeadership
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDioceseLeadershipRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_DioceseLeadership_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class DioceseLeadershipRepository(IDapperHandler dapperHandler, UserContextData userContext): IDioceseLeadershipRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the whole leadership history of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the leadership history of the Diocese Details page.
        /// Request Flow: IDioceseLeadershipService.GetDioceseLeadershipAsync() -> IDioceseLeadershipRepository.GetDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId; the list is bounded (four offices), so it is returned whole.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryAsync.
        /// Response Details: The history rows, the current holder first within each office.
        /// </remarks>
        /// <returns>The history rows.</returns>
        public async Task<List<DioceseLeadershipResult>> GetDioceseLeadershipAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<DioceseLeadershipResult>(StoredProcedure.DioceseLeadershipManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a past holder to the leadership history.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the leadership history.
        /// Request Flow: IDioceseLeadershipService.AddDioceseLeadershipAsync() -> IDioceseLeadershipRepository.AddDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as the user.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.Two (add) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative DioceseLeadershipStatus.
        /// </remarks>
        /// <param name="input">The office and the values of the past holder.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        public async Task<int> AddDioceseLeadershipAsync(DioceseLeadershipDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.DioceseLeadership.RoleKind, input.RoleKind, DbType.Byte);
            parameters.Add(Params.DioceseLeadership.PersonName, input.PersonName, DbType.String, size: DioceseLeadershipLimits.NameMaxLength);
            parameters.Add(Params.DioceseLeadership.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.DioceseLeadership.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: DioceseLeadershipLimits.NotesMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DioceseLeadershipManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a history row.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the leadership history.
        /// Request Flow: IDioceseLeadershipService.UpdateDioceseLeadershipAsync() -> IDioceseLeadershipRepository.UpdateDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as the user.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.Three (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A DioceseLeadershipStatus value.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<int> UpdateDioceseLeadershipAsync(DioceseLeadershipUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.DioceseLeadership.PersonName, input.PersonName, DbType.String, size: DioceseLeadershipLimits.NameMaxLength);
            parameters.Add(Params.DioceseLeadership.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.DioceseLeadership.EndDate, input.EndDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: DioceseLeadershipLimits.NotesMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DioceseLeadershipManage, parameters, CommandType.StoredProcedure);
            return status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a past history row.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the leadership history.
        /// Request Flow: IDioceseLeadershipService.DeleteDioceseLeadershipAsync() -> IDioceseLeadershipRepository.DeleteDioceseLeadershipAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as the user.
        /// Repository Interaction: Runs StoredProcedure.DioceseLeadershipManage with ActionId DefaultNumber.Four (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A DioceseLeadershipStatus value.
        /// </remarks>
        /// <param name="id">The history row identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<int> DeleteDioceseLeadershipAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DioceseLeadershipManage, parameters, CommandType.StoredProcedure);
            return status;
        }

        #endregion DELETE Methods
    }
}
