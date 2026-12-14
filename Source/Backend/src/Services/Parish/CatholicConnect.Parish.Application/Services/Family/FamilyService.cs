namespace CatholicConnect.Parish.Application.Services.Family
{
    /// <summary>
    /// Business-logic implementation of IFamilyService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Families screens, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish and the caller are the signed-in user's, never values of the request.
    /// </summary>
    public class FamilyService(IFamilyRepository repository, UserContextData userContext, ILogger<FamilyService> logger): IFamilyService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the families of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid (server-side paging, search and sort).
        /// Request Flow: FamilyController.GetFamilies() -> FamilyService.GetFamilyListAsync() -> IFamilyRepository.GetFamilyListAsync().
        /// Validation Details: FamilyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, search and sort on as given; a caller of the Member role sees the own family only (the repository passes the caller).
        /// Repository Interaction: Calls IFamilyRepository.GetFamilyListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetFamilyListAsync(FamilyQueryDTO query)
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
                    result.ResultData = await repository.GetFamilyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamiliesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one family of the parish with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the members card.
        /// Request Flow: FamilyController.GetFamily() -> FamilyService.GetFamilyByIdAsync() -> IFamilyRepository.GetFamilyByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A family of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IFamilyRepository.GetFamilyByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>ResultArgs containing the family and its members.</returns>
        public async Task<ResultArgs> GetFamilyByIdAsync(int id)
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
                    var family = await repository.GetFamilyByIdAsync(id);
                    result.StatusCode = family is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = family is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = family;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the family form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parish, Country and State selects, the code setting and the selects of the Add Member dialog.
        /// Request Flow: FamilyController.GetFamilyOptions() -> FamilyService.GetOptionsAsync() -> IFamilyRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Bounded lists returned whole.
        /// Repository Interaction: Calls IFamilyRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the active households of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Household select of the Add Family form when Create As Household is not ticked (script 860).
        /// Request Flow: FamilyController.GetFamilyHouseholds() -> FamilyService.GetHouseholdsAsync() -> IFamilyRepository.GetHouseholdsAsync().
        /// Validation Details: FamilyHouseholdQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Paged and searched (code and name) in SQL; only active, live households of the parish.
        /// Repository Interaction: Calls IFamilyRepository.GetHouseholdsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetHouseholdsAsync(FamilyHouseholdQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyHouseholdsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: FamilyController.SaveFamily() -> FamilyService.AddFamilyAsync() -> IFamilyRepository.AddFamilyAsync().
        /// Validation Details: FamilyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Created with the new id, Conflict for a used code or e-mail, UnprocessableEntity for the mission parish, the
        /// state, a missing code or member, missing sign-in data or a household that is not an active one of the parish, NotFound for a gone parish) to its catalog message.
        /// Repository Interaction: Calls IFamilyRepository.AddFamilyAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddFamilyAsync(FamilyDTO input)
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
                    var saved = await repository.AddFamilyAsync(input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (FamilySaveStatus)saved.Result switch
                        {
                            FamilySaveStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.FamilyCodeExists),
                            FamilySaveStatus.LoginEmailExists => (ErrorCodes.Conflict, ParishMessages.LoginEmailExists),
                            FamilySaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.FamilyEmailExists),
                            FamilySaveStatus.MemberCodeExists => (ErrorCodes.Conflict, ParishMessages.MemberCodeExists),
                            FamilySaveStatus.MemberCodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.MemberCodeRequired),
                            FamilySaveStatus.PasswordRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.SignInDataRequired),
                            FamilySaveStatus.NoMember => (ErrorCodes.UnprocessableEntity, ParishMessages.NoMember),
                            FamilySaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                            FamilySaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                            FamilySaveStatus.MissionParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid),
                            FamilySaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyCodeRequired),
                            FamilySaveStatus.HouseholdInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.HouseholdInvalid),
                            FamilySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            FamilySaveStatus.HasMembers or FamilySaveStatus.HeadInvalid or FamilySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveFamilyFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: FamilyController.UpdateFamily() -> FamilyService.UpdateFamilyAsync() -> IFamilyRepository.UpdateFamilyAsync().
        /// Validation Details: FamilyUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound, Conflict for the e-mail, UnprocessableEntity for the mission parish, the state or the head);
        /// the code never changes and the status cascades to the members.
        /// Repository Interaction: Calls IFamilyRepository.UpdateFamilyAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateFamilyAsync(FamilyUpdateDTO input)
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
                    var saved = await repository.UpdateFamilyAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilySaveStatus)saved.Result switch
                    {
                        FamilySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilySaveStatus.EmailExists => (ErrorCodes.Conflict, ParishMessages.FamilyEmailExists),
                        FamilySaveStatus.MissionParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid),
                        FamilySaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        FamilySaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        FamilySaveStatus.HeadInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.HeadInvalid),
                        FamilySaveStatus.CodeExists or FamilySaveStatus.LoginEmailExists or FamilySaveStatus.MemberCodeExists or FamilySaveStatus.MemberCodeRequired or FamilySaveStatus.PasswordRequired or FamilySaveStatus.NoMember or FamilySaveStatus.HasMembers or FamilySaveStatus.CodeRequired or FamilySaveStatus.HouseholdInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateFamilyFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the filled fields of several families of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the bulk edit.
        /// Request Flow: FamilyController.BulkUpdateFamilies() -> FamilyService.BulkUpdateAsync() -> IFamilyRepository.BulkUpdateAsync().
        /// Validation Details: FamilyBulkUpdateDTOValidator ran before the action (at least one family, at least one field); the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success with the number changed, UnprocessableEntity for the mission parish or the state); only the fields
        /// given change and a status change cascades to the members (the legacy mailing-address wipe is not reproduced).
        /// Repository Interaction: Calls IFamilyRepository.BulkUpdateAsync().
        /// Response Details: Success with "Updated Successfully." and the number changed; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The families and the fields.</param>
        /// <returns>ResultArgs with the number of families changed.</returns>
        public async Task<ResultArgs> BulkUpdateAsync(FamilyBulkUpdateDTO input)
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
                    var saved = await repository.BulkUpdateAsync(input);
                    if (saved.Result >= 0)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (FamilySaveStatus)saved.Result switch
                        {
                            FamilySaveStatus.MissionParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyMissionParishInvalid),
                            FamilySaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                            FamilySaveStatus.CodeExists or FamilySaveStatus.LoginEmailExists or FamilySaveStatus.EmailExists or FamilySaveStatus.MemberCodeExists or FamilySaveStatus.MemberCodeRequired or FamilySaveStatus.PasswordRequired or FamilySaveStatus.NoMember or FamilySaveStatus.StateRequired or FamilySaveStatus.HasMembers or FamilySaveStatus.CodeRequired or FamilySaveStatus.HeadInvalid or FamilySaveStatus.NotFound or FamilySaveStatus.Done or FamilySaveStatus.HouseholdInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.BulkUpdateFamiliesFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a family of the parish that has no live member.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: FamilyController.DeleteFamily() -> FamilyService.DeleteFamilyAsync() -> IFamilyRepository.DeleteFamilyAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success, NotFound, Conflict while members live); the legacy delete that removed every member's account is not reproduced.
        /// Repository Interaction: Calls IFamilyRepository.DeleteFamilyAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteFamilyAsync(int id)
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
                    var deleted = await repository.DeleteFamilyAsync(id);
                    (result.StatusCode, result.StatusMessage) = (FamilySaveStatus)deleted.Result switch
                    {
                        FamilySaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        FamilySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilySaveStatus.HasMembers => (ErrorCodes.Conflict, ParishMessages.FamilyHasMembers),
                        FamilySaveStatus.CodeExists or FamilySaveStatus.LoginEmailExists or FamilySaveStatus.EmailExists or FamilySaveStatus.MemberCodeExists or FamilySaveStatus.MemberCodeRequired or FamilySaveStatus.PasswordRequired or FamilySaveStatus.NoMember or FamilySaveStatus.StateRequired or FamilySaveStatus.StateNotInCountry or FamilySaveStatus.MissionParishInvalid or FamilySaveStatus.CodeRequired or FamilySaveStatus.HeadInvalid or FamilySaveStatus.HouseholdInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteFamilyFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
