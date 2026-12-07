namespace CatholicConnect.Seminary.Application.Services.Settings
{
    /// <summary>
    /// Business-logic implementation of ISettingsService for the Seminary microservice (Administration > Settings).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes (duplicate, in use, cannot move, not found) to catalog messages with explicit status codes and
    ///   logs failures. A save of Id 0 answers Created "Saved Successfully.", a change Success "Updated Successfully.".
    /// </summary>
    public class SettingsService(ISettingsRepository repository, UserContextData userContext, ILogger<SettingsService> logger): ISettingsService
    {
        #region GET Methods

        /// <summary>
        /// Returns every list of Settings of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Settings page.
        /// Request Flow: SettingsController.GetSettings() -> SettingsService.GetAsync() -> ISettingsRepository.GetAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls ISettingsRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a SettingsResult.</returns>
        public async Task<ResultArgs> GetAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds (Id 0) or changes a year level.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels.
        /// Request Flow: SettingsController.SaveYearLevel() -> SettingsService.SaveYearLevelAsync() -> ISettingsRepository.SaveYearLevelAsync().
        /// Validation Details: YearLevelDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -1 answers Conflict "This Value Already Exists In The List.", -6 NotFound; a positive value is the id.
        /// Repository Interaction: Calls ISettingsRepository.SaveYearLevelAsync().
        /// Response Details: Created "Saved Successfully." / Success "Updated Successfully." with the id; Conflict; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The year level.</param>
        /// <returns>ResultArgs containing the id.</returns>
        public async Task<ResultArgs> SaveYearLevelAsync(YearLevelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SaveYearLevelAsync(input);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultDuplicate => ErrorCodes.Conflict,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => input.Id == 0 ? ErrorCodes.Created : ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultDuplicate => SeminaryMessages.ValueExists,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => input.Id == 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.UpdatedSuccessfully,
                    _ => ErrorMessages.SaveFailed
                };
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SaveYearLevelAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds (Id 0) or changes a grade.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale.
        /// Request Flow: SettingsController.SaveGrade() -> SettingsService.SaveGradeAsync() -> ISettingsRepository.SaveGradeAsync().
        /// Validation Details: GradeScaleDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -1 answers Conflict "This Value Already Exists In The List.", -6 NotFound; a positive value is the id.
        /// Repository Interaction: Calls ISettingsRepository.SaveGradeAsync().
        /// Response Details: Created "Saved Successfully." / Success "Updated Successfully." with the id; Conflict; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The grade.</param>
        /// <returns>ResultArgs containing the id.</returns>
        public async Task<ResultArgs> SaveGradeAsync(GradeScaleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SaveGradeAsync(input);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultDuplicate => ErrorCodes.Conflict,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => input.Id == 0 ? ErrorCodes.Created : ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultDuplicate => SeminaryMessages.ValueExists,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => input.Id == 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.UpdatedSuccessfully,
                    _ => ErrorMessages.SaveFailed
                };
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SaveGradeAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds (Id 0) or changes a master list value.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists.
        /// Request Flow: SettingsController.SaveMasterValue() -> SettingsService.SaveMasterValueAsync() -> ISettingsRepository.SaveMasterValueAsync().
        /// Validation Details: MasterValueDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -1 answers Conflict "This Value Already Exists In The List.", -6 NotFound; a positive value is the id.
        /// Repository Interaction: Calls ISettingsRepository.SaveMasterValueAsync().
        /// Response Details: Created "Saved Successfully." / Success "Updated Successfully." with the id; Conflict; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The value.</param>
        /// <returns>ResultArgs containing the id.</returns>
        public async Task<ResultArgs> SaveMasterValueAsync(MasterValueDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.SaveMasterValueAsync(input);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultDuplicate => ErrorCodes.Conflict,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => input.Id == 0 ? ErrorCodes.Created : ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultDuplicate => SeminaryMessages.ValueExists,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => input.Id == 0 ? ErrorMessages.SavedSuccessfully : ErrorMessages.UpdatedSuccessfully,
                    _ => ErrorMessages.SaveFailed
                };
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SaveMasterValueAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Moves a year level one place.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Move Up / Move Down.
        /// Request Flow: SettingsController.MoveYearLevel() -> SettingsService.MoveYearLevelAsync() -> ISettingsRepository.MoveYearLevelAsync().
        /// Validation Details: YearLevelMoveDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -8 answers UnprocessableEntity "This Year Level Cannot Move Further.", -6 NotFound; 1 is the move.
        /// Repository Interaction: Calls ISettingsRepository.MoveYearLevelAsync().
        /// Response Details: Success with "Updated Successfully."; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The year level and the step.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MoveYearLevelAsync(YearLevelMoveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.MoveYearLevelAsync(input);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultCannotMove => ErrorCodes.UnprocessableEntity,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultCannotMove => SeminaryMessages.CannotMove,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => ErrorMessages.UpdatedSuccessfully,
                    _ => ErrorMessages.SaveFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(MoveYearLevelAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the prerequisite minimums and the retention.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Theology Prerequisites and Data Retention.
        /// Request Flow: SettingsController.SaveSettingValues() -> SettingsService.SaveValuesAsync() -> ISettingsRepository.SaveValuesAsync().
        /// Validation Details: SettingValuesDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: None beyond the save.
        /// Repository Interaction: Calls ISettingsRepository.SaveValuesAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveValuesAsync(SettingValuesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                await repository.SaveValuesAsync(input);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.SavedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(SaveValuesAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a year level that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Year Levels > Delete.
        /// Request Flow: SettingsController.DeleteYearLevel() -> SettingsService.DeleteYearLevelAsync() -> ISettingsRepository.DeleteYearLevelAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -7 answers Conflict "This Value Is In Use And Cannot Be Deleted. Deactivate It Instead.", -6 NotFound; 1 is the delete.
        /// Repository Interaction: Calls ISettingsRepository.DeleteYearLevelAsync().
        /// Response Details: Success with "Deleted Successfully."; Conflict; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The year level.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteYearLevelAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.DeleteYearLevelAsync(id);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultInUse => ErrorCodes.Conflict,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultInUse => SeminaryMessages.ValueInUse,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => ErrorMessages.DeleteSuccess,
                    _ => ErrorMessages.DeleteFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(DeleteYearLevelAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a grade that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > Grade Scale > Delete.
        /// Request Flow: SettingsController.DeleteGrade() -> SettingsService.DeleteGradeAsync() -> ISettingsRepository.DeleteGradeAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -7 answers Conflict (in use), -6 NotFound; 1 is the delete.
        /// Repository Interaction: Calls ISettingsRepository.DeleteGradeAsync().
        /// Response Details: Success with "Deleted Successfully."; Conflict; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The grade.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteGradeAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.DeleteGradeAsync(id);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultInUse => ErrorCodes.Conflict,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultInUse => SeminaryMessages.ValueInUse,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => ErrorMessages.DeleteSuccess,
                    _ => ErrorMessages.DeleteFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(DeleteGradeAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a master list value that is not in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Settings > the master lists > Delete.
        /// Request Flow: SettingsController.DeleteMasterValue() -> SettingsService.DeleteMasterValueAsync() -> ISettingsRepository.DeleteMasterValueAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -7 answers Conflict (in use: deactivate it instead), -6 NotFound; 1 is the delete.
        /// Repository Interaction: Calls ISettingsRepository.DeleteMasterValueAsync().
        /// Response Details: Success with "Deleted Successfully."; Conflict; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteMasterValueAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.DeleteMasterValueAsync(id);
                result.StatusCode = outcome switch
                {
                    SetupLimits.ResultInUse => ErrorCodes.Conflict,
                    SetupLimits.ResultNotFound => ErrorCodes.NotFound,
                    > 0 => ErrorCodes.Success,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    SetupLimits.ResultInUse => SeminaryMessages.ValueInUse,
                    SetupLimits.ResultNotFound => ErrorMessages.NoRecordFound,
                    > 0 => ErrorMessages.DeleteSuccess,
                    _ => ErrorMessages.DeleteFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(DeleteMasterValueAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
