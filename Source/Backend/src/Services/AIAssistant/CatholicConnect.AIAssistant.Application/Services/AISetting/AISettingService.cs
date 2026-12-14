namespace CatholicConnect.AIAssistant.Application.Services.AISetting
{
    /// <summary>
    /// Business-logic implementation of IAISettingService for the AI Settings page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, validates every value against the catalog on the server (the validator says the same before the action), saves the values the staff user changed, and refreshes the
    ///   values this service uses straight after a save or a reset (other instances pick the change up at their next timed refresh). The staff user of a change is the signed-in user (in the repository).
    ///   Only the codes of the catalog can be saved: the three security pins (AllowedProviderHosts, AllowedReplyHosts, AnthropicBaseUrl) are not in it and are refused as unknown.
    /// </summary>
    public class AISettingService(IAISettingRepository repository, IAISettingStore store, UserContextData userContext, ILogger<AISettingService> logger): IAISettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns every setting of the catalog with its current value, its default and whether it is overridden.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the AI Settings page.
        /// Request Flow: AISettingController.GetAISettingList() -> AISettingService.GetAISettingListAsync() -> IAISettingRepository.GetAISettingOverrideListAsync().
        /// Validation Details: None; the request must carry a user.
        /// Business Logic: Reads the stored values from the database (so the page never shows a stale value, even right after a change on another instance) and, for each catalog setting, answers the stored
        /// value when it is valid, else the value of appsettings or the code default (IAISettingStore.GetBaseValue). A stored row whose code or value is not valid is shown as not overridden.
        /// Repository Interaction: Calls IAISettingRepository.GetAISettingOverrideListAsync() (AIAssistant.usp_SettingOverride_Manage ActionId 1).
        /// Response Details: Success with "Data retrieved successfully." and the list in catalog order; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of AISettingResult.</returns>
        public async Task<ResultArgs> GetAISettingListAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var stored = (await repository.GetAISettingOverrideListAsync()).ToDictionary(item => item.Code, item => item.Value, StringComparer.Ordinal);
                    var list = new List<AISettingResult>(AISettingCatalog.All.Count);
                    foreach (var definition in AISettingCatalog.All)
                    {
                        string current = store.GetBaseValue(definition);
                        bool overridden = false;
                        if (stored.TryGetValue(definition.Code, out string? storedValue) && AISettingCatalog.Check(definition.Code, storedValue, out string canonical) == AISettingCheckOutcome.Valid)
                        {
                            overridden = true;
                            current = canonical;
                        }

                        list.Add(new AISettingResult
                        {
                            Code = definition.Code,
                            Group = definition.Group,
                            Label = definition.Label,
                            Description = definition.Description,
                            Type = definition.Type,
                            Min = definition.Min,
                            Max = definition.Max,
                            Value = current,
                            DefaultValue = definition.DefaultValue,
                            IsOverridden = overridden,
                            AppliesLive = definition.AppliesLive
                        });
                    }

                    result.ResultData = list;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISettingLogMessages.GetSettingsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Validates and saves a set of settings in one transaction, then refreshes the values this service uses.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Changes button of the AI Settings page.
        /// Request Flow: AISettingController.UpdateAISettings() -> AISettingService.UpdateAISettingListAsync() -> IAISettingRepository.UpdateAISettingListAsync() -> IAISettingStore.RefreshAsync().
        /// Validation Details: AISettingUpdateDTOValidator ran before the action; the service checks every item again against the catalog (known code, type, range, each code once) and answers 400 with the
        /// first reason, so a caller that skips the filter still cannot store an invalid value.
        /// Business Logic: Each value is saved in its canonical form (a number in invariant text, true or false, a trimmed text). The save is all or nothing (one transaction in the procedure). After it the
        /// store is refreshed at once; a failed refresh is only logged by the store, and the other instances pick the change up at their next timed refresh.
        /// Repository Interaction: Calls IAISettingRepository.UpdateAISettingListAsync() (AIAssistant.usp_SettingOverride_Manage ActionId 2).
        /// Response Details: Success with "Saved successfully."; BadRequest with the reason; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The codes and values to save.</param>
        /// <returns>ResultArgs with the standard saved message, or 400 with the reason.</returns>
        public async Task<ResultArgs> UpdateAISettingListAsync(AISettingUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    string refusal = input.Settings.Count == 0 ? AISettingMessages.SettingsRequired : string.Empty;
                    var canonical = new AISettingUpdateDTO();
                    foreach (var item in input.Settings)
                    {
                        var outcome = AISettingCatalog.Check(item.Code, item.Value, out string value);
                        if (outcome != AISettingCheckOutcome.Valid)
                        {
                            refusal = refusal.Length == 0 ? AISettingCatalog.Describe(item.Code, outcome) : refusal;
                        }
                        else if (canonical.Settings.Exists(saved => saved.Code == item.Code))
                        {
                            refusal = refusal.Length == 0 ? AISettingMessages.DuplicateCode : refusal;
                        }
                        else
                        {
                            canonical.Settings.Add(new AISettingValueDTO { Code = item.Code, Value = value });
                        }
                    }

                    if (refusal.Length > 0)
                    {
                        result.StatusCode = ErrorCodes.BadRequest;
                        result.StatusMessage = refusal;
                    }
                    else
                    {
                        await repository.UpdateAISettingListAsync(canonical);
                        await store.RefreshAsync();
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISettingLogMessages.UpdateSettingsFailed, input.Settings.Count, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the stored value of one setting, so it uses the appsettings value again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset To Default button of one setting.
        /// Request Flow: AISettingController.ResetAISetting() -> AISettingService.ResetAISettingAsync() -> IAISettingRepository.ResetAISettingAsync() -> IAISettingStore.RefreshAsync().
        /// Validation Details: AISettingCodeDTOValidator ran before the action; the service checks the code against the catalog again.
        /// Business Logic: A setting with no stored value is not an error: it already uses its default. After a removal the store is refreshed at once.
        /// Repository Interaction: Calls IAISettingRepository.ResetAISettingAsync() (AIAssistant.usp_SettingOverride_Manage ActionId 3).
        /// Response Details: Success with "The setting was reset to its default." or "The setting already uses its default."; BadRequest for an unknown code; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The setting code.</param>
        /// <returns>ResultArgs with the reset message, or 400 for an unknown code.</returns>
        public async Task<ResultArgs> ResetAISettingAsync(AISettingCodeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (AISettingCatalog.Find(input.Code) is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = AISettingMessages.UnknownCode;
                }
                else
                {
                    var removed = await repository.ResetAISettingAsync(input);
                    await store.RefreshAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = removed.RowsAffected > 0 ? AISettingMessages.SettingReset : AISettingMessages.SettingAlreadyDefault;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISettingLogMessages.ResetSettingFailed, input.Code, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes every stored value.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset All To Defaults button.
        /// Request Flow: AISettingController.ResetAISettingList() -> AISettingService.ResetAISettingListAsync() -> IAISettingRepository.ResetAISettingListAsync() -> IAISettingStore.RefreshAsync().
        /// Validation Details: None; the request carries no value.
        /// Business Logic: Removes every row (none is not an error) and refreshes the store at once.
        /// Repository Interaction: Calls IAISettingRepository.ResetAISettingListAsync() (AIAssistant.usp_SettingOverride_Manage ActionId 4).
        /// Response Details: Success with "All settings were reset to their defaults."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the reset message.</returns>
        public async Task<ResultArgs> ResetAISettingListAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    await repository.ResetAISettingListAsync();
                    await store.RefreshAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = AISettingMessages.AllSettingsReset;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AISettingLogMessages.ResetSettingsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
