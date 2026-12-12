namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AISetting
{
    /// <summary>
    /// Dapper implementation of IAISettingRepository: AIAssistant.usp_SettingOverride_Manage ActionIds 1 to 4. The staff user of a change is the signed-in user (UserContextData), never a value of the request.
    /// </summary>
    public class AISettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IAISettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns every stored override by AIAssistant.usp_SettingOverride_Manage ActionId 1 (at most one row per catalog setting).
        /// </summary>
        /// <returns>The overrides by code; empty when nothing is overridden.</returns>
        public async Task<List<AISettingOverrideResult>> GetAISettingOverrideListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<AISettingOverrideResult>(StoredProcedure.SettingOverrideManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a set of settings by AIAssistant.usp_SettingOverride_Manage ActionId 2: the items travel as one JSON array and are saved in one transaction (UpdatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The codes and the canonical values.</param>
        /// <returns>The number of settings saved.</returns>
        public async Task<AIRowsAffectedResult> UpdateAISettingListAsync(AISettingUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.AISetting.SettingsJson, CommonMethods.SerializeObject(input.Settings.Select(item => new { code = item.Code, value = item.Value })), DbType.String, size: -1);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.SettingOverrideManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the override of one setting by AIAssistant.usp_SettingOverride_Manage ActionId 3 (the removal is audited with the signed-in staff user).
        /// </summary>
        /// <param name="input">The setting code.</param>
        /// <returns>1 when an override was removed, 0 when the setting had none.</returns>
        public async Task<AIRowsAffectedResult> ResetAISettingAsync(AISettingCodeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.AISetting.Code, input.Code, DbType.AnsiString, size: AISettingLimits.CodeMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var removed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.SettingOverrideManage, parameters, CommandType.StoredProcedure);
            return removed;
        }

        /// <summary>
        /// Removes every override by AIAssistant.usp_SettingOverride_Manage ActionId 4 (each removal is audited with the signed-in staff user).
        /// </summary>
        /// <returns>The number of overrides removed.</returns>
        public async Task<AIRowsAffectedResult> ResetAISettingListAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var removed = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.SettingOverrideManage, parameters, CommandType.StoredProcedure);
            return removed;
        }

        #endregion DELETE Methods
    }
}
