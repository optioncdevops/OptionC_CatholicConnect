namespace CatholicConnect.Seminary.Infrastructure.Repositories.Settings
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISettingsRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Settings_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class SettingsRepository(IDapperHandler dapperHandler, UserContextData userContext): ISettingsRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every list of Settings of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Settings page.
        /// Request Flow: SettingsService.GetAsync() -> SettingsRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result 1 the year levels, 2 the grade scale, 3 the master values, 4 the values (defaults when no row).
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<SettingsResult> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SettingsManage, parameters, async grid => new SettingsResult { YearLevels = [.. await grid.ReadAsync<YearLevelResult>()], GradeScale = [.. await grid.ReadAsync<GradeScaleResult>()], MasterValues = [.. await grid.ReadAsync<MasterValueResult>()], Values = await grid.ReadSingleAsync<SettingValuesResult>() }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or changes a year level.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels.
        /// Request Flow: SettingsService.SaveYearLevelAsync() -> SettingsRepository.SaveYearLevelAsync() -> SQL Server.
        /// Validation Details: YearLevelDTOValidator ran before the action.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The id, or a negative result code.
        /// </remarks>
        /// <param name="input">The year level.</param>
        /// <returns>The id or a negative result code.</returns>
        public async Task<int> SaveYearLevelAsync(YearLevelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: SetupLimits.MasterValueMaxLength);
            parameters.Add(Params.Common.StageId, input.StageId, DbType.Byte);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Adds (Id 0) or changes a grade.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale.
        /// Request Flow: SettingsService.SaveGradeAsync() -> SettingsRepository.SaveGradeAsync() -> SQL Server.
        /// Validation Details: GradeScaleDTOValidator ran before the action.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Five through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The id, or a negative result code.
        /// </remarks>
        /// <param name="input">The grade.</param>
        /// <returns>The id or a negative result code.</returns>
        public async Task<int> SaveGradeAsync(GradeScaleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Settings.Grade, input.Grade.Trim(), DbType.String, size: SetupLimits.GradeMaxLength);
            parameters.Add(Params.Settings.Description, input.Description?.Trim(), DbType.String, size: SetupLimits.GradeDescriptionMaxLength);
            parameters.Add(Params.Settings.IsPassing, input.IsPassing, DbType.Boolean);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Adds (Id 0) or changes a master list value.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists.
        /// Request Flow: SettingsService.SaveMasterValueAsync() -> SettingsRepository.SaveMasterValueAsync() -> SQL Server.
        /// Validation Details: MasterValueDTOValidator ran before the action.
        /// Business Logic: The change types of a reason travel as "1,3" (null for every type); the seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The id, or a negative result code.
        /// </remarks>
        /// <param name="input">The value.</param>
        /// <returns>The id or a negative result code.</returns>
        public async Task<int> SaveMasterValueAsync(MasterValueDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Settings.MasterType, input.MasterType, DbType.Byte);
            parameters.Add(Params.Common.Name, input.Value.Trim(), DbType.String, size: SetupLimits.MasterValueMaxLength);
            parameters.Add(Params.Settings.CreditCategory, input.CreditCategory, DbType.Byte);
            parameters.Add(Params.Settings.IsRequired, input.IsRequired, DbType.Boolean);
            parameters.Add(Params.Settings.IsConfidential, input.IsConfidential, DbType.Boolean);
            parameters.Add(Params.Settings.HasExpiry, input.HasExpiry, DbType.Boolean);
            parameters.Add(Params.Settings.AppliesTo, input.AppliesTo.Count == 0 ? null : string.Join(',', input.AppliesTo), DbType.String, size: SetupLimits.AppliesToMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Moves a year level one place.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Move Up / Move Down.
        /// Request Flow: SettingsService.MoveYearLevelAsync() -> SettingsRepository.MoveYearLevelAsync() -> SQL Server.
        /// Validation Details: YearLevelMoveDTOValidator ran before the action.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Four through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The year level and the step.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> MoveYearLevelAsync(YearLevelMoveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Settings.Step, input.Step, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Saves the prerequisite minimums and the retention.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Theology Prerequisites and Data Retention.
        /// Request Flow: SettingsService.SaveValuesAsync() -> SettingsRepository.SaveValuesAsync() -> SQL Server.
        /// Validation Details: SettingValuesDTOValidator ran before the action.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1.
        /// </remarks>
        /// <param name="input">The values.</param>
        /// <returns>1.</returns>
        public async Task<int> SaveValuesAsync(SettingValuesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Settings.PhilosophyCreditMinimum, input.PhilosophyCreditMinimum, DbType.Decimal, precision: 5, scale: 1);
            parameters.Add(Params.Settings.TheologyCreditMinimum, input.TheologyCreditMinimum, DbType.Decimal, precision: 5, scale: 1);
            parameters.Add(Params.Settings.RetentionYears, input.RetentionYears, DbType.Byte);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a year level that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Delete.
        /// Request Flow: SettingsService.DeleteYearLevelAsync() -> SettingsRepository.DeleteYearLevelAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The year level.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> DeleteYearLevelAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Deletes a grade that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale > Delete.
        /// Request Flow: SettingsService.DeleteGradeAsync() -> SettingsRepository.DeleteGradeAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Six through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The grade.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> DeleteGradeAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Deletes a master list value that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists > Delete.
        /// Request Flow: SettingsService.DeleteMasterValueAsync() -> SettingsRepository.DeleteMasterValueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.SettingsManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The value.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> DeleteMasterValueAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SettingsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
