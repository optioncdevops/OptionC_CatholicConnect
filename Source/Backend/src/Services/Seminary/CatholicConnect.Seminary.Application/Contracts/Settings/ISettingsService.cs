namespace CatholicConnect.Seminary.Application.Contracts.Settings
{
    /// <summary>
    /// Administration > Settings of the Seminary Portal (URD 7.11; Fields and Pages section 8): year levels, grade scale, the master lists, the theology prerequisite minimums and the
    /// retention of closed records.
    /// </summary>
    public interface ISettingsService
    {
        #region GET Methods

        /// <summary>
        /// Returns every list of Settings of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Settings page (and the lists of the other pages).
        /// Request Flow: SettingsController.GetSettings() -> ISettingsService.GetAsync() -> ISettingsRepository.GetAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: GetAsync.
        /// Response Details: Success with a SettingsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing a SettingsResult.</returns>
        Task<ResultArgs> GetAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or changes a year level.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels.
        /// Request Flow: SettingsController.SaveYearLevel() -> ISettingsService.SaveYearLevelAsync() -> ISettingsRepository.SaveYearLevelAsync().
        /// Validation Details: YearLevelDTOValidator ran before the action.
        /// Business Logic: The name is unique in the seminary.
        /// Repository Interaction: SaveYearLevelAsync.
        /// Response Details: Created / Success with the id; Conflict; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The year level.</param>
        /// <returns>ResultArgs containing the id.</returns>
        Task<ResultArgs> SaveYearLevelAsync(YearLevelDTO input);

        /// <summary>
        /// Adds (Id 0) or changes a grade.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale.
        /// Request Flow: SettingsController.SaveGrade() -> ISettingsService.SaveGradeAsync() -> ISettingsRepository.SaveGradeAsync().
        /// Validation Details: GradeScaleDTOValidator ran before the action.
        /// Business Logic: The grade is unique in the seminary.
        /// Repository Interaction: SaveGradeAsync.
        /// Response Details: Created / Success with the id; Conflict; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The grade.</param>
        /// <returns>ResultArgs containing the id.</returns>
        Task<ResultArgs> SaveGradeAsync(GradeScaleDTO input);

        /// <summary>
        /// Adds (Id 0) or changes a master list value.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists.
        /// Request Flow: SettingsController.SaveMasterValue() -> ISettingsService.SaveMasterValueAsync() -> ISettingsRepository.SaveMasterValueAsync().
        /// Validation Details: MasterValueDTOValidator ran before the action.
        /// Business Logic: The value is unique in its list.
        /// Repository Interaction: SaveMasterValueAsync.
        /// Response Details: Created / Success with the id; Conflict; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The value.</param>
        /// <returns>ResultArgs containing the id.</returns>
        Task<ResultArgs> SaveMasterValueAsync(MasterValueDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Moves a year level one place.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Move Up / Move Down.
        /// Request Flow: SettingsController.MoveYearLevel() -> ISettingsService.MoveYearLevelAsync() -> ISettingsRepository.MoveYearLevelAsync().
        /// Validation Details: YearLevelMoveDTOValidator ran before the action.
        /// Business Logic: The first cannot move up, the last cannot move down.
        /// Repository Interaction: MoveYearLevelAsync.
        /// Response Details: Success; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The year level and the step.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MoveYearLevelAsync(YearLevelMoveDTO input);

        /// <summary>
        /// Saves the prerequisite minimums and the retention.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Theology Prerequisites and Data Retention.
        /// Request Flow: SettingsController.SaveSettingValues() -> ISettingsService.SaveValuesAsync() -> ISettingsRepository.SaveValuesAsync().
        /// Validation Details: SettingValuesDTOValidator ran before the action.
        /// Business Logic: None beyond the save.
        /// Repository Interaction: SaveValuesAsync.
        /// Response Details: Success; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveValuesAsync(SettingValuesDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a year level that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Delete.
        /// Request Flow: SettingsController.DeleteYearLevel() -> ISettingsService.DeleteYearLevelAsync() -> ISettingsRepository.DeleteYearLevelAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: A row in use is kept.
        /// Repository Interaction: DeleteYearLevelAsync.
        /// Response Details: Success; Conflict; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The year level.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteYearLevelAsync(int id);

        /// <summary>
        /// Deletes a grade that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale > Delete.
        /// Request Flow: SettingsController.DeleteGrade() -> ISettingsService.DeleteGradeAsync() -> ISettingsRepository.DeleteGradeAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: A grade in use is kept.
        /// Repository Interaction: DeleteGradeAsync.
        /// Response Details: Success; Conflict; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The grade.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteGradeAsync(int id);

        /// <summary>
        /// Deletes a master list value that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists > Delete.
        /// Request Flow: SettingsController.DeleteMasterValue() -> ISettingsService.DeleteMasterValueAsync() -> ISettingsRepository.DeleteMasterValueAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: A value in use is kept (deactivate it instead).
        /// Repository Interaction: DeleteMasterValueAsync.
        /// Response Details: Success; Conflict; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMasterValueAsync(int id);

        #endregion DELETE Methods
    }
}
