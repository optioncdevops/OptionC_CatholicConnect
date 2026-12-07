namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Settings
{
    /// <summary>
    /// Data access of Administration > Settings (Seminary.usp_Settings_Manage, script 628): year levels, grade scale, master lists, prerequisite minimums and retention. The seminary
    /// and the caller always come from UserContextData.
    /// </summary>
    public interface ISettingsRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every list of Settings of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Settings page.
        /// Request Flow: SettingsService.GetAsync() -> ISettingsRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Four result sets in one call.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.One.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<SettingsResult> GetAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or changes a year level.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels.
        /// Request Flow: SettingsService.SaveYearLevelAsync() -> ISettingsRepository.SaveYearLevelAsync() -> SQL Server.
        /// Validation Details: YearLevelDTOValidator ran before the action.
        /// Business Logic: A new row goes to the end of the order; the name is unique in the seminary.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Two.
        /// Response Details: The id, or a negative result code.
        /// </remarks>
        /// <param name="input">The year level.</param>
        /// <returns>The id or a negative result code.</returns>
        Task<int> SaveYearLevelAsync(YearLevelDTO input);

        /// <summary>
        /// Adds (Id 0) or changes a grade.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale.
        /// Request Flow: SettingsService.SaveGradeAsync() -> ISettingsRepository.SaveGradeAsync() -> SQL Server.
        /// Validation Details: GradeScaleDTOValidator ran before the action.
        /// Business Logic: A new grade goes to the end of the order; the grade is unique in the seminary.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Five.
        /// Response Details: The id, or a negative result code.
        /// </remarks>
        /// <param name="input">The grade.</param>
        /// <returns>The id or a negative result code.</returns>
        Task<int> SaveGradeAsync(GradeScaleDTO input);

        /// <summary>
        /// Adds (Id 0) or changes a master list value.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists.
        /// Request Flow: SettingsService.SaveMasterValueAsync() -> ISettingsRepository.SaveMasterValueAsync() -> SQL Server.
        /// Validation Details: MasterValueDTOValidator ran before the action.
        /// Business Logic: The value is unique in its list; the change types of a reason travel as "1,3".
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Seven.
        /// Response Details: The id, or a negative result code.
        /// </remarks>
        /// <param name="input">The value.</param>
        /// <returns>The id or a negative result code.</returns>
        Task<int> SaveMasterValueAsync(MasterValueDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Moves a year level one place.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Move Up / Move Down.
        /// Request Flow: SettingsService.MoveYearLevelAsync() -> ISettingsRepository.MoveYearLevelAsync() -> SQL Server.
        /// Validation Details: YearLevelMoveDTOValidator ran before the action.
        /// Business Logic: Swaps the order with the neighbour.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Four.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The year level and the step.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> MoveYearLevelAsync(YearLevelMoveDTO input);

        /// <summary>
        /// Saves the prerequisite minimums and the retention.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Theology Prerequisites and Data Retention.
        /// Request Flow: SettingsService.SaveValuesAsync() -> ISettingsRepository.SaveValuesAsync() -> SQL Server.
        /// Validation Details: SettingValuesDTOValidator ran before the action.
        /// Business Logic: Creates the settings row when missing.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Nine.
        /// Response Details: 1.
        /// </remarks>
        /// <param name="input">The values.</param>
        /// <returns>1.</returns>
        Task<int> SaveValuesAsync(SettingValuesDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a year level that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Delete.
        /// Request Flow: SettingsService.DeleteYearLevelAsync() -> ISettingsRepository.DeleteYearLevelAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A row in use is kept (foreign key refusal); the order is closed up.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Three.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The year level.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> DeleteYearLevelAsync(int id);

        /// <summary>
        /// Deletes a grade that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale > Delete.
        /// Request Flow: SettingsService.DeleteGradeAsync() -> ISettingsRepository.DeleteGradeAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A grade in use is kept; the order is closed up.
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Six.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The grade.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> DeleteGradeAsync(int id);

        /// <summary>
        /// Deletes a master list value that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists > Delete.
        /// Request Flow: SettingsService.DeleteMasterValueAsync() -> ISettingsRepository.DeleteMasterValueAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A value in use is kept (deactivate it instead).
        /// Repository Interaction: StoredProcedure.SettingsManage, ActionId DefaultNumber.Eight.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The value.</param>
        /// <returns>1 or a negative result code.</returns>
        Task<int> DeleteMasterValueAsync(int id);

        #endregion DELETE Methods
    }
}
