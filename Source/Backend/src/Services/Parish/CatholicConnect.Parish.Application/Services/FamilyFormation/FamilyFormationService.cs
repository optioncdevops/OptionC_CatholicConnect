namespace CatholicConnect.Parish.Application.Services.FamilyFormation
{
    /// <summary>
    /// Business-logic implementation of IFamilyFormationService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the family formation pages, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish, the user and the role are the signed-in user's, and a Member (role 10) can do nothing here (staff only, F23).
    /// </summary>
    public class FamilyFormationService(IFamilyFormationRepository repository, UserContextData userContext, ILogger<FamilyFormationService> logger): IFamilyFormationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests awaiting the parish, or of every request involving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Requests and History tabs of the Family Formations page.
        /// Request Flow: FamilyFormationController.GetFamilyFormations() -> FamilyFormationService.GetRequestsAsync() -> IFamilyFormationRepository.GetRequestsAsync().
        /// Validation Details: FamilyFormationQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: The list and the status as validated; the procedure shows no row to role 10.
        /// Repository Interaction: Calls IFamilyFormationRepository.GetRequestsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The list, the status filter, the paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRequestsAsync(FamilyFormationQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetRequestsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a request with its two members and its history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details and approval dialogs.
        /// Request Flow: FamilyFormationController.GetFamilyFormation() -> FamilyFormationService.GetRequestAsync() -> IFamilyFormationRepository.GetRequestAsync().
        /// Validation Details: The request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: The procedure answers only to the staff of the requesting, partner or destination parish; otherwise NotFound.
        /// Repository Interaction: Calls IFamilyFormationRepository.GetRequestAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>ResultArgs containing the details.</returns>
        public async Task<ResultArgs> GetRequestAsync(int id)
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
                    var data = await repository.GetRequestAsync(id);
                    result.StatusCode = data is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = data is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = data;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the members of the parish who may take part in a formation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member pickers of the request form.
        /// Request Flow: FamilyFormationController.GetFamilyFormationCandidates() -> FamilyFormationService.GetCandidatesAsync() -> IFamilyFormationRepository.GetCandidatesAsync().
        /// Validation Details: FamilyFormationPickerQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Live, active, unarchived members aged 18 or above (F1) of the caller's parish.
        /// Repository Interaction: Calls IFamilyFormationRepository.GetCandidatesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCandidatesAsync(FamilyFormationPickerQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetCandidatesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationCandidatesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Finds the eligible member of another parish with the given Member Reference and date of birth.
        /// </summary>
        /// <remarks>
        /// Purpose: Identify a second member of another parish without browsing that parish's members.
        /// Request Flow: FamilyFormationController.FindFamilyFormationPartner() -> FamilyFormationService.GetPartnerAsync() -> IFamilyFormationRepository.GetPartnerAsync().
        /// Validation Details: FamilyFormationPartnerQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: The parish, the reference and the date of birth must all match; otherwise NotFound with the catalog message.
        /// Repository Interaction: Calls IFamilyFormationRepository.GetPartnerAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The parish, the reference and the date of birth.</param>
        /// <returns>ResultArgs containing the member.</returns>
        public async Task<ResultArgs> GetPartnerAsync(FamilyFormationPartnerQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var data = await repository.GetPartnerAsync(query);
                    result.StatusCode = data is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = data is null ? ParishMessages.FamilyFormationPartnerNotFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = data;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationPartnerFailed, query.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the parishes of every diocese other than the caller's.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the partner parish picker of the request form.
        /// Request Flow: FamilyFormationController.GetFamilyFormationParishes() -> FamilyFormationService.GetParishesAsync() -> IFamilyFormationRepository.GetParishesAsync().
        /// Validation Details: FamilyFormationPickerQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: The live main parishes of every diocese (F7).
        /// Repository Interaction: Calls IFamilyFormationRepository.GetParishesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishesAsync(FamilyFormationPickerQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetParishesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationParishesFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the active households of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the optional household picker of the destination's approval dialog.
        /// Request Flow: FamilyFormationController.GetFamilyFormationHouseholds() -> FamilyFormationService.GetHouseholdsAsync() -> IFamilyFormationRepository.GetHouseholdsAsync().
        /// Validation Details: FamilyFormationPickerQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: The active households of the caller's parish (F12).
        /// Repository Interaction: Calls IFamilyFormationRepository.GetHouseholdsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetHouseholdsAsync(FamilyFormationPickerQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationHouseholdsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the formations a family of the parish was a previous family or the new family of.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Formation section of the Family History page.
        /// Request Flow: FamilyFormationHistoryController.GetFamilyFormationHistory() -> FamilyFormationService.GetFamilyFormationsAsync() -> IFamilyFormationRepository.GetFamilyFormationsAsync().
        /// Validation Details: The request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Staff of the family's current parish only; a family of another parish gives an empty list.
        /// Repository Interaction: Calls IFamilyFormationRepository.GetFamilyFormationsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="familyId">The family.</param>
        /// <returns>ResultArgs containing the formations.</returns>
        public async Task<ResultArgs> GetFamilyFormationsAsync(int familyId)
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
                    result.ResultData = await repository.GetFamilyFormationsAsync(familyId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationHistoryFailed, familyId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the lists of the request form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the relationship, country and state selects of the request form and its address defaults.
        /// Request Flow: FamilyFormationController.GetFamilyFormationOptions() -> FamilyFormationService.GetOptionsAsync() -> IFamilyFormationRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: The active relationships (with whether each may head a family, F2), the countries and states, and the parish's country and state.
        /// Repository Interaction: Calls IFamilyFormationRepository.GetOptionsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyFormationOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family formation request of parish staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the request form of the Family Formations page.
        /// Request Flow: FamilyFormationController.SaveFamilyFormation() -> FamilyFormationService.AddRequestAsync() -> IFamilyFormationRepository.AddRequestAsync().
        /// Validation Details: FamilyFormationDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; two eligible adults of different families (F1, F15), valid relationships and head (F2), the destination one of their parishes (F24), no active request; the parish that must act is notified. The new request identifier is the ResultData.
        /// Repository Interaction: Calls IFamilyFormationRepository.AddRequestAsync().
        /// Response Details: Created "Saved successfully." with the identifier; UnAuthorized; Forbidden (role 10); UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The two members, their relationships, the head, the destination and the new family's details.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        public async Task<ResultArgs> AddRequestAsync(FamilyFormationDTO input)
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
                    var saved = await repository.AddRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyFormationSaveStatus)saved.Result switch
                    {
                        FamilyFormationSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        FamilyFormationSaveStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationMemberInvalid),
                        FamilyFormationSaveStatus.SameMember => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationSameMember),
                        FamilyFormationSaveStatus.SameFamily => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationSameFamily),
                        FamilyFormationSaveStatus.RelationshipInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationRelationshipInvalid),
                        FamilyFormationSaveStatus.DestinationInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationDestinationInvalid),
                        FamilyFormationSaveStatus.AlreadyActive => (ErrorCodes.Conflict, ParishMessages.FamilyFormationAlreadyActive),
                        FamilyFormationSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyFormationSaveStatus.FamilyCodeExists or FamilyFormationSaveStatus.FamilyCodeRequired or FamilyFormationSaveStatus.MemberCodeExists or FamilyFormationSaveStatus.StaffAccountLinked or FamilyFormationSaveStatus.HeadMustChange or FamilyFormationSaveStatus.NotInState or FamilyFormationSaveStatus.NotFound => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)FamilyFormationSaveStatus.Done ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveFamilyFormationFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Request action of the Family Formations page.
        /// Request Flow: FamilyFormationController.CancelFamilyFormation() -> FamilyFormationService.CancelRequestAsync() -> IFamilyFormationRepository.CancelRequestAsync().
        /// Validation Details: FamilyFormationItemDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; only the requesting parish, only while pending.
        /// Repository Interaction: Calls IFamilyFormationRepository.CancelRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelRequestAsync(FamilyFormationItemDTO input)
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
                    var saved = await repository.CancelRequestAsync(input.Id);
                    (result.StatusCode, result.StatusMessage) = (FamilyFormationSaveStatus)saved.Result switch
                    {
                        FamilyFormationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyFormationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyFormationSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyFormationNotInState),
                        FamilyFormationSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyFormationSaveStatus.FamilyCodeExists or FamilyFormationSaveStatus.FamilyCodeRequired or FamilyFormationSaveStatus.MemberCodeExists or FamilyFormationSaveStatus.StaffAccountLinked or FamilyFormationSaveStatus.AlreadyActive or FamilyFormationSaveStatus.DestinationInvalid or FamilyFormationSaveStatus.RelationshipInvalid or FamilyFormationSaveStatus.HeadMustChange or FamilyFormationSaveStatus.SameFamily or FamilyFormationSaveStatus.SameMember or FamilyFormationSaveStatus.MemberInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CancelFamilyFormationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Approves a request for the partner parish, or for the destination parish, which completes the formation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Formations page.
        /// Request Flow: FamilyFormationController.ApproveFamilyFormation() -> FamilyFormationService.ApproveRequestAsync() -> IFamilyFormationRepository.ApproveRequestAsync().
        /// Validation Details: FamilyFormationApprovalDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; only the parish whose turn it is; the members are checked again; the destination's approval creates the family and moves the two members (F23 to F25), refused for a leaving head whose family keeps members, a member whose sign-in holds a staff role, a code clash, a missing manual code or a household of another parish.
        /// Repository Interaction: Calls IFamilyFormationRepository.ApproveRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request, the note, the new family's code and the household.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveRequestAsync(FamilyFormationApprovalDTO input)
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
                    var saved = await repository.ApproveRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyFormationSaveStatus)saved.Result switch
                    {
                        FamilyFormationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyFormationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyFormationSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyFormationNotInState),
                        FamilyFormationSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyFormationSaveStatus.MemberInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationMemberInvalid),
                        FamilyFormationSaveStatus.AlreadyActive => (ErrorCodes.Conflict, ParishMessages.FamilyFormationAlreadyActive),
                        FamilyFormationSaveStatus.HeadMustChange => (ErrorCodes.Conflict, ParishMessages.FamilyFormationHeadMustChange),
                        FamilyFormationSaveStatus.StaffAccountLinked => (ErrorCodes.Conflict, ParishMessages.FamilyFormationStaffAccount),
                        FamilyFormationSaveStatus.MemberCodeExists => (ErrorCodes.Conflict, ParishMessages.TransferMemberCodeExists),
                        FamilyFormationSaveStatus.FamilyCodeExists => (ErrorCodes.Conflict, ParishMessages.TransferCodeExists),
                        FamilyFormationSaveStatus.FamilyCodeRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationFamilyCodeRequired),
                        FamilyFormationSaveStatus.DestinationInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationDestinationInvalid),
                        FamilyFormationSaveStatus.RelationshipInvalid or FamilyFormationSaveStatus.SameFamily or FamilyFormationSaveStatus.SameMember => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideFamilyFormationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a request (the parish whose turn it is).
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Formations page.
        /// Request Flow: FamilyFormationController.RejectFamilyFormation() -> FamilyFormationService.RejectRequestAsync() -> IFamilyFormationRepository.RejectRequestAsync().
        /// Validation Details: FamilyFormationRejectDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; the partner parish while Pending Partner, the destination while Pending Destination; the requesting parish is notified with the reason.
        /// Repository Interaction: Calls IFamilyFormationRepository.RejectRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectRequestAsync(FamilyFormationRejectDTO input)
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
                    var saved = await repository.RejectRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyFormationSaveStatus)saved.Result switch
                    {
                        FamilyFormationSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyFormationSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyFormationSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyFormationNotInState),
                        FamilyFormationSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyFormationSaveStatus.FamilyCodeExists or FamilyFormationSaveStatus.FamilyCodeRequired or FamilyFormationSaveStatus.MemberCodeExists or FamilyFormationSaveStatus.StaffAccountLinked or FamilyFormationSaveStatus.AlreadyActive or FamilyFormationSaveStatus.DestinationInvalid or FamilyFormationSaveStatus.RelationshipInvalid or FamilyFormationSaveStatus.HeadMustChange or FamilyFormationSaveStatus.SameFamily or FamilyFormationSaveStatus.SameMember or FamilyFormationSaveStatus.MemberInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideFamilyFormationFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
