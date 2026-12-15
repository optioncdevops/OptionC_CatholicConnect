namespace CatholicConnect.Parish.Application.Services.Household
{
    /// <summary>
    /// Business-logic implementation of IHouseholdService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the household pages, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish and the user who makes a change are the signed-in user's, and a Member (role 10) never changes a household.
    /// </summary>
    public class HouseholdService(IHouseholdRepository repository, UserContextData userContext, ILogger<HouseholdService> logger): IHouseholdService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the households of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the household grid.
        /// Request Flow: HouseholdController.GetHouseholds() -> HouseholdService.GetHouseholdsAsync() -> IHouseholdRepository.GetHouseholdsAsync().
        /// Validation Details: HouseholdQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The paging, search, sort and status filter are passed on as validated.
        /// Repository Interaction: Calls IHouseholdRepository.GetHouseholdsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetHouseholdsAsync(HouseholdQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetHouseholdsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetHouseholdsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a household of the parish with its families, members and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details page and the edit form.
        /// Request Flow: HouseholdController.GetHousehold() -> HouseholdService.GetHouseholdAsync() -> IHouseholdRepository.GetHouseholdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A household of another parish or a deleted one is NotFound.
        /// Repository Interaction: Calls IHouseholdRepository.GetHouseholdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The household identifier.</param>
        /// <returns>ResultArgs containing the details.</returns>
        public async Task<ResultArgs> GetHouseholdAsync(int id)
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
                    var household = await repository.GetHouseholdAsync(id);
                    result.StatusCode = household is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = household is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = household;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetHouseholdFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the household form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the household form.
        /// Request Flow: HouseholdController.GetHouseholdOptions() -> HouseholdService.GetOptionsAsync() -> IHouseholdRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IHouseholdRepository.GetOptionsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetHouseholdOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the families of the parish that may join a household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the families picker of the add form and of the Associate Family dialog.
        /// Request Flow: HouseholdController.GetHouseholdFamilyChoices() -> HouseholdService.GetFamilyChoicesAsync() -> IHouseholdRepository.GetFamilyChoicesAsync().
        /// Validation Details: HouseholdFamilyChoiceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Live, active families of the parish in no household.
        /// Repository Interaction: Calls IHouseholdRepository.GetFamilyChoicesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetFamilyChoicesAsync(HouseholdFamilyChoiceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetFamilyChoicesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetHouseholdFamilyChoicesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the members who may become Head of Household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Head Of Household select of the add form and of the Change Head Of Household dialog.
        /// Request Flow: HouseholdController.GetHouseholdHeadCandidates() -> HouseholdService.GetHeadCandidatesAsync() -> IHouseholdRepository.GetHeadCandidatesAsync().
        /// Validation Details: HouseholdHeadCandidateQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Rule F17 is applied by the procedure; a family of another parish adds nobody, so an empty list is a success.
        /// Repository Interaction: Calls IHouseholdRepository.GetHeadCandidatesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The household (optional) and the families chosen in the form.</param>
        /// <returns>ResultArgs containing the eligible members.</returns>
        public async Task<ResultArgs> GetHeadCandidatesAsync(HouseholdHeadCandidateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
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
                    result.ResultData = await repository.GetHeadCandidatesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetHouseholdHeadCandidatesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a household with its families and head to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: HouseholdController.SaveHousehold() -> HouseholdService.AddHouseholdAsync() -> IHouseholdRepository.AddHouseholdAsync().
        /// Validation Details: HouseholdDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; the families must be live families of the parish in no household and the head must meet rule F17 (checked by the procedure in one transaction). The new identifier is the ResultData.
        /// Repository Interaction: Calls IHouseholdRepository.AddHouseholdAsync().
        /// Response Details: Success "Saved successfully." with the identifier; UnAuthorized; Forbidden (role 10); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The add form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddHouseholdAsync(HouseholdDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.AddHouseholdAsync(input);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdFamilyUnavailable),
                        HouseholdSaveStatus.HeadNotEligible => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadNotEligible),
                        HouseholdSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        HouseholdSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        HouseholdSaveStatus.AlreadyHead or HouseholdSaveStatus.HeadFamily or HouseholdSaveStatus.HasFamilies or HouseholdSaveStatus.Inactive or HouseholdSaveStatus.NotFound => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)HouseholdSaveStatus.Done ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveHouseholdFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a family to a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Associate Family dialog.
        /// Request Flow: HouseholdController.AssociateHouseholdFamily() -> HouseholdService.AssociateFamilyAsync() -> IHouseholdRepository.AssociateFamilyAsync().
        /// Validation Details: HouseholdFamilyDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; an inactive household is frozen (F18) and the family must be a live family of the parish in no household.
        /// Repository Interaction: Calls IHouseholdRepository.AssociateFamilyAsync().
        /// Response Details: Success "Saved successfully."; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The household and the family.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AssociateFamilyAsync(HouseholdFamilyDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.AssociateFamilyAsync(input);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                        HouseholdSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        HouseholdSaveStatus.Inactive => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInactive),
                        HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdFamilyUnavailable),
                        HouseholdSaveStatus.AlreadyHead or HouseholdSaveStatus.HeadFamily or HouseholdSaveStatus.HasFamilies or HouseholdSaveStatus.StateRequired or HouseholdSaveStatus.StateNotInCountry or HouseholdSaveStatus.HeadNotEligible => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.AssociateHouseholdFamilyFailed, input.FamilyId, input.HouseholdId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes a family from a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Remove Family Association dialog.
        /// Request Flow: HouseholdController.RemoveHouseholdFamily() -> HouseholdService.RemoveFamilyAsync() -> IHouseholdRepository.RemoveFamilyAsync().
        /// Validation Details: HouseholdFamilyRemoveDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; the family itself never changes, the history keeps the reason, the family of the Head of Household is refused and an inactive household allows the removal.
        /// Repository Interaction: Calls IHouseholdRepository.RemoveFamilyAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The household, the family and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveFamilyAsync(HouseholdFamilyRemoveDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.RemoveFamilyAsync(input);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        HouseholdSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        HouseholdSaveStatus.HeadFamily => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadFamily),
                        HouseholdSaveStatus.AlreadyHead or HouseholdSaveStatus.HasFamilies or HouseholdSaveStatus.Inactive or HouseholdSaveStatus.StateRequired or HouseholdSaveStatus.StateNotInCountry or HouseholdSaveStatus.HeadNotEligible or HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.RemoveHouseholdFamilyFailed, input.FamilyId, input.HouseholdId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes an eligible member the Head of Household.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Head Of Household dialog.
        /// Request Flow: HouseholdController.ChangeHouseholdHead() -> HouseholdService.ChangeHeadAsync() -> IHouseholdRepository.ChangeHeadAsync().
        /// Validation Details: HouseholdHeadChangeDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; rule F17 is checked under a lock of the household row, an inactive household is frozen (F18) and no family relationship changes.
        /// Repository Interaction: Calls IHouseholdRepository.ChangeHeadAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The household and the new head.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeHeadAsync(HouseholdHeadChangeDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.ChangeHeadAsync(input);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        HouseholdSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        HouseholdSaveStatus.Inactive => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInactive),
                        HouseholdSaveStatus.HeadNotEligible => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadNotEligible),
                        HouseholdSaveStatus.AlreadyHead => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdHeadAlreadySet),
                        HouseholdSaveStatus.HeadFamily or HouseholdSaveStatus.HasFamilies or HouseholdSaveStatus.StateRequired or HouseholdSaveStatus.StateNotInCountry or HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeHouseholdHeadFailed, input.HouseholdId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the name and the address of a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: HouseholdController.UpdateHousehold() -> HouseholdService.UpdateHouseholdAsync() -> IHouseholdRepository.UpdateHouseholdAsync().
        /// Validation Details: HouseholdUpdateDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; an inactive household is frozen (F18) and the state must belong to the country.
        /// Repository Interaction: Calls IHouseholdRepository.UpdateHouseholdAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The edit form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateHouseholdAsync(HouseholdUpdateDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.UpdateHouseholdAsync(input);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        HouseholdSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        HouseholdSaveStatus.Inactive => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInactive),
                        HouseholdSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        HouseholdSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        HouseholdSaveStatus.AlreadyHead or HouseholdSaveStatus.HeadFamily or HouseholdSaveStatus.HasFamilies or HouseholdSaveStatus.HeadNotEligible or HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateHouseholdFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Activates or deactivates a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate and Deactivate actions.
        /// Request Flow: HouseholdController.SetHouseholdStatus() -> HouseholdService.SetStatusAsync() -> IHouseholdRepository.SetStatusAsync().
        /// Validation Details: HouseholdStatusDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; a household with current families cannot be made inactive (owner request 2026-12-14, script 907:
        /// result -6), activating is always allowed.
        /// Repository Interaction: Calls IHouseholdRepository.SetStatusAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict (the household has families); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The household and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetStatusAsync(HouseholdStatusDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.SetStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        HouseholdSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        HouseholdSaveStatus.HasFamilies => (ErrorCodes.Conflict, ParishMessages.HouseholdHasFamiliesDeactivate),
                        HouseholdSaveStatus.AlreadyHead or HouseholdSaveStatus.HeadFamily or HouseholdSaveStatus.Inactive or HouseholdSaveStatus.StateRequired or HouseholdSaveStatus.StateNotInCountry or HouseholdSaveStatus.HeadNotEligible or HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SetHouseholdStatusFailed, input.HouseholdId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a household of the parish that has no families.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the list and the details page.
        /// Request Flow: HouseholdController.DeleteHousehold() -> HouseholdService.DeleteHouseholdAsync() -> IHouseholdRepository.DeleteHouseholdAsync().
        /// Validation Details: The request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (request section 11).
        /// Business Logic: Maps the procedure outcome; a household with current families is refused (F19) and the history is kept (soft delete).
        /// Repository Interaction: Calls IHouseholdRepository.DeleteHouseholdAsync().
        /// Response Details: Success "Deleted successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The household identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteHouseholdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.DeleteHouseholdAsync(id);
                    (result.StatusCode, result.StatusMessage) = (HouseholdSaveStatus)saved.Result switch
                    {
                        HouseholdSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        HouseholdSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        HouseholdSaveStatus.HasFamilies => (ErrorCodes.Conflict, ParishMessages.HouseholdHasFamilies),
                        HouseholdSaveStatus.AlreadyHead or HouseholdSaveStatus.HeadFamily or HouseholdSaveStatus.Inactive or HouseholdSaveStatus.StateRequired or HouseholdSaveStatus.StateNotInCountry or HouseholdSaveStatus.HeadNotEligible or HouseholdSaveStatus.FamilyUnavailable => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteHouseholdFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
