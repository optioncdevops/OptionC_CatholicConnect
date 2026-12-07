namespace CatholicConnect.Seminary.API.Controllers.Settings
{
    /// <summary>
    /// API controller of Administration > Settings (feature 13; URD 7.11): year levels, grade scale, the master lists, the theology prerequisite minimums and the retention of closed
    /// records. Every action needs a Seminary Portal token with an entered seminary and the right on the feature; every change also needs the Administration permission group.
    /// Service Responsibility:
    /// - ISettingsService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Settings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Settings.ControllerDescription)]
    public class SettingsController(ISettingsService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns every list of Settings of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Settings page.
        /// Request Flow: Client API GET -> SettingsController.GetSettings() -> ISettingsService.GetAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Settings.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.GetAsync().
        /// Response Details: Standard ResultArgs holding a SettingsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSettings)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.GetSettingsSummary, Description = SeminarySwaggerOperationDocs.Settings.GetSettingsDescription)]
        public async Task<IActionResult> GetSettings()
        {
            return ApiResultArgs(await service.GetAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or changes a year level.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels.
        /// Request Flow: Client API POST -> SettingsController.SaveYearLevel() -> ISettingsService.SaveYearLevelAsync() -> Database.
        /// Validation Details: YearLevelDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.SaveYearLevelAsync().
        /// Response Details: Standard ResultArgs holding the id with status 201 / 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The year level.</param>
        /// <returns>The id.</returns>
        /// <response code="200">The year level was changed.</response>
        /// <response code="201">The year level was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="409">The name is already used.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveYearLevel)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.SaveYearLevelSummary, Description = SeminarySwaggerOperationDocs.Settings.SaveYearLevelDescription)]
        public async Task<IActionResult> SaveYearLevel([FromBody] YearLevelDTO input)
        {
            return ApiResultArgs(await service.SaveYearLevelAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds (Id 0) or changes a grade.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale.
        /// Request Flow: Client API POST -> SettingsController.SaveGrade() -> ISettingsService.SaveGradeAsync() -> Database.
        /// Validation Details: GradeScaleDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.SaveGradeAsync().
        /// Response Details: Standard ResultArgs holding the id with status 201 / 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The grade.</param>
        /// <returns>The id.</returns>
        /// <response code="200">The grade was changed.</response>
        /// <response code="201">The grade was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="409">The grade is already used.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveGrade)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.SaveGradeSummary, Description = SeminarySwaggerOperationDocs.Settings.SaveGradeDescription)]
        public async Task<IActionResult> SaveGrade([FromBody] GradeScaleDTO input)
        {
            return ApiResultArgs(await service.SaveGradeAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds (Id 0) or changes a master list value.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists.
        /// Request Flow: Client API POST -> SettingsController.SaveMasterValue() -> ISettingsService.SaveMasterValueAsync() -> Database.
        /// Validation Details: MasterValueDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.SaveMasterValueAsync().
        /// Response Details: Standard ResultArgs holding the id with status 201 / 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The value.</param>
        /// <returns>The id.</returns>
        /// <response code="200">The value was changed.</response>
        /// <response code="201">The value was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="409">The value is already in the list.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveMasterValue)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.SaveMasterValueSummary, Description = SeminarySwaggerOperationDocs.Settings.SaveMasterValueDescription)]
        public async Task<IActionResult> SaveMasterValue([FromBody] MasterValueDTO input)
        {
            return ApiResultArgs(await service.SaveMasterValueAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Moves a year level one place.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Move Up / Move Down.
        /// Request Flow: Client API PUT -> SettingsController.MoveYearLevel() -> ISettingsService.MoveYearLevelAsync() -> Database.
        /// Validation Details: YearLevelMoveDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.MoveYearLevelAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The year level and the step.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The year level was moved.</response>
        /// <response code="400">The step is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="422">The year level cannot move further.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.MoveYearLevel)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.MoveYearLevelSummary, Description = SeminarySwaggerOperationDocs.Settings.MoveYearLevelDescription)]
        public async Task<IActionResult> MoveYearLevel([FromBody] YearLevelMoveDTO input)
        {
            return ApiResultArgs(await service.MoveYearLevelAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves the prerequisite minimums and the retention.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Theology Prerequisites and Data Retention.
        /// Request Flow: Client API PUT -> SettingsController.SaveSettingValues() -> ISettingsService.SaveValuesAsync() -> Database.
        /// Validation Details: SettingValuesDTOValidator runs before the action; FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.SaveValuesAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The values were saved.</response>
        /// <response code="400">A value is out of range.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.SaveSettingValues)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.SaveSettingValuesSummary, Description = SeminarySwaggerOperationDocs.Settings.SaveSettingValuesDescription)]
        public async Task<IActionResult> SaveSettingValues([FromBody] SettingValuesDTO input)
        {
            return ApiResultArgs(await service.SaveValuesAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a year level that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Delete.
        /// Request Flow: Client API DELETE -> SettingsController.DeleteYearLevel() -> ISettingsService.DeleteYearLevelAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.DeleteYearLevelAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The year level.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The year level was deleted.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not found in the seminary.</response>
        /// <response code="409">In use; kept.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.DeleteYearLevel)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.DeleteYearLevelSummary, Description = SeminarySwaggerOperationDocs.Settings.DeleteYearLevelDescription)]
        public async Task<IActionResult> DeleteYearLevel(int id)
        {
            return ApiResultArgs(await service.DeleteYearLevelAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a grade that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale > Delete.
        /// Request Flow: Client API DELETE -> SettingsController.DeleteGrade() -> ISettingsService.DeleteGradeAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.DeleteGradeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The grade.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The grade was deleted.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not found in the seminary.</response>
        /// <response code="409">In use; kept.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.DeleteGrade)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.DeleteGradeSummary, Description = SeminarySwaggerOperationDocs.Settings.DeleteGradeDescription)]
        public async Task<IActionResult> DeleteGrade(int id)
        {
            return ApiResultArgs(await service.DeleteGradeAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a master list value that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists > Delete.
        /// Request Flow: Client API DELETE -> SettingsController.DeleteMasterValue() -> ISettingsService.DeleteMasterValueAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISettingsService.DeleteMasterValueAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The value.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The value was deleted.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not found in the seminary.</response>
        /// <response code="409">In use; kept (deactivate it instead).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(SeminaryFeature.Settings, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.DeleteMasterValue)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Settings.DeleteMasterValueSummary, Description = SeminarySwaggerOperationDocs.Settings.DeleteMasterValueDescription)]
        public async Task<IActionResult> DeleteMasterValue(int id)
        {
            return ApiResultArgs(await service.DeleteMasterValueAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
