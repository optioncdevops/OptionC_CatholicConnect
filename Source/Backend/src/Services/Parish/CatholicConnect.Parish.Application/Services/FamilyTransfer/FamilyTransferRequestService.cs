namespace CatholicConnect.Parish.Application.Services.FamilyTransfer
{
    /// <summary>
    /// Business-logic implementation of IFamilyTransferRequestService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the family transfer pages, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish, the user and the role are the signed-in user's, and a Member (role 10) never decides a transfer nor reads the parish lists.
    /// </summary>
    public class FamilyTransferRequestService(IFamilyTransferRequestRepository repository, UserContextData userContext, ILogger<FamilyTransferRequestService> logger): IFamilyTransferRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests the parish sends or receives.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Family Transfers page.
        /// Request Flow: FamilyTransferController.GetFamilyTransfers() -> FamilyTransferRequestService.GetRequestsAsync() -> IFamilyTransferRequestRepository.GetRequestsAsync().
        /// Validation Details: FamilyTransferQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Outgoing or incoming as validated; the procedure shows no row to role 10.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.GetRequestsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The box, the status filter, the paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRequestsAsync(FamilyTransferQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyTransfersFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a request with the members it moves and its history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the request details of both pages.
        /// Request Flow: FamilyTransferController.GetFamilyTransfer() / MyFamilyTransferController.GetMyFamilyTransfer() -> FamilyTransferRequestService.GetRequestAsync() -> IFamilyTransferRequestRepository.GetRequestAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The procedure answers only to the requester, the source or destination staff, or a member of the family; otherwise NotFound.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.GetRequestAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; NotFound; InternalServerError (logged).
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyTransferFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the requests of the signed-in member's own family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member's Family Transfer page.
        /// Request Flow: MyFamilyTransferController.GetMyFamilyTransfers() -> FamilyTransferRequestService.GetMyRequestsAsync() -> IFamilyTransferRequestRepository.GetMyRequestsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The family comes from the token; an account without a member row gets an empty list.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.GetMyRequestsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the requests.</returns>
        public async Task<ResultArgs> GetMyRequestsAsync()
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
                    result.ResultData = await repository.GetMyRequestsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyFamilyTransfersFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the parishes a family may move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the destination picker of both request forms.
        /// Request Flow: FamilyTransferController.GetFamilyTransferDestinations() / MyFamilyTransferController.GetMyFamilyTransferDestinations() -> FamilyTransferRequestService.GetDestinationsAsync() -> IFamilyTransferRequestRepository.GetDestinationsAsync().
        /// Validation Details: FamilyTransferDestinationQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The live main parishes of every diocese other than the caller's (F7).
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.GetDestinationsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDestinationsAsync(FamilyTransferDestinationQueryDTO query)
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
                    result.ResultData = await repository.GetDestinationsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyTransferDestinationsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Transfer History of a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Transfer History section of the Family History page.
        /// Request Flow: FamilyTransferHistoryController.GetFamilyTransferHistory() -> FamilyTransferRequestService.GetFamilyHistoryAsync() -> IFamilyTransferRequestRepository.GetFamilyHistoryAsync().
        /// Validation Details: The request must carry a user, and a Member (role 10) is refused.
        /// Business Logic: Every request of the family and every direct transfer before script 855; a family of another parish gives an empty list.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.GetFamilyHistoryAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="familyId">The family.</param>
        /// <returns>ResultArgs containing the movements.</returns>
        public async Task<ResultArgs> GetFamilyHistoryAsync(int familyId)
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
                    result.ResultData = await repository.GetFamilyHistoryAsync(familyId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyTransferHistoryFailed, familyId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a transfer request of parish staff for a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the staff request form (the Family Transfers page, the Transfer action of the Families page).
        /// Request Flow: FamilyTransferController.SaveFamilyTransfer() -> FamilyTransferRequestService.AddRequestAsync() -> IFamilyTransferRequestRepository.AddRequestAsync().
        /// Validation Details: FamilyTransferRequestDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused (a member asks through the Member Portal).
        /// Business Logic: Maps the procedure outcome; a live family of the parish, a live main parish elsewhere, no active request; the source parish is notified. The new request identifier is the ResultData.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.AddRequestAsync().
        /// Response Details: Created "Saved successfully." with the identifier; UnAuthorized; Forbidden (role 10); NotFound; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The family and the request fields.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        public async Task<ResultArgs> AddRequestAsync(FamilyTransferRequestDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferDestinationInvalid),
                        FamilyTransferSaveStatus.SameParish => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferSameParish),
                        FamilyTransferSaveStatus.AlreadyActive => (ErrorCodes.Conflict, ParishMessages.FamilyTransferAlreadyActive),
                        FamilyTransferSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.NotInState => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)FamilyTransferSaveStatus.Done ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveFamilyTransferFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a transfer request of the Head of Family for the own family.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the member's request form.
        /// Request Flow: MyFamilyTransferController.SaveMyFamilyTransfer() -> FamilyTransferRequestService.AddMyRequestAsync() -> IFamilyTransferRequestRepository.AddMyRequestAsync().
        /// Validation Details: MyFamilyTransferRequestDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; the family is the caller's own and only its head may ask; the source parish is notified. The new request identifier is the ResultData.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.AddMyRequestAsync().
        /// Response Details: Created "Saved successfully." with the identifier; UnAuthorized; Forbidden (not the Head of Family); NotFound; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request fields.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        public async Task<ResultArgs> AddMyRequestAsync(MyFamilyTransferRequestDTO input)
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
                    var saved = await repository.AddMyRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferDestinationInvalid),
                        FamilyTransferSaveStatus.SameParish => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferSameParish),
                        FamilyTransferSaveStatus.AlreadyActive => (ErrorCodes.Conflict, ParishMessages.FamilyTransferAlreadyActive),
                        FamilyTransferSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ParishMessages.FamilyTransferNotHead),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.NotInState => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)FamilyTransferSaveStatus.Done ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveFamilyTransferFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Corrects and resubmits a returned request.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the correction of a returned request.
        /// Request Flow: FamilyTransferController.UpdateFamilyTransfer() / MyFamilyTransferController.UpdateMyFamilyTransfer() -> FamilyTransferRequestService.UpdateRequestAsync() -> IFamilyTransferRequestRepository.UpdateRequestAsync().
        /// Validation Details: FamilyTransferUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; only the requester or the source staff, only while Returned; it starts again at the source.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.UpdateRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; NotFound; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the corrected fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateRequestAsync(FamilyTransferUpdateDTO input)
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
                    var saved = await repository.UpdateRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferDestinationInvalid),
                        FamilyTransferSaveStatus.SameParish => (ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferSameParish),
                        FamilyTransferSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.NotAllowed or FamilyTransferSaveStatus.AlreadyActive => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateFamilyTransferFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Cancels a request that is pending at the source or returned.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of both pages.
        /// Request Flow: FamilyTransferController.CancelFamilyTransfer() / MyFamilyTransferController.CancelMyFamilyTransfer() -> FamilyTransferRequestService.CancelRequestAsync() -> IFamilyTransferRequestRepository.CancelRequestAsync().
        /// Validation Details: FamilyTransferItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; only the requester or the source staff, only while Pending Source or Returned.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.CancelRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelRequestAsync(FamilyTransferItemDTO input)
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
                    var saved = await repository.CancelRequestAsync(input.Id);
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.NotAllowed or FamilyTransferSaveStatus.AlreadyActive or FamilyTransferSaveStatus.SameParish or FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CancelFamilyTransferFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Approves a request for the source parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Family Transfers page (outgoing).
        /// Request Flow: FamilyTransferController.ApproveFamilyTransfer() -> FamilyTransferRequestService.ApproveRequestAsync() -> IFamilyTransferRequestRepository.ApproveRequestAsync().
        /// Validation Details: FamilyTransferDecisionDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; only the source staff, only while Pending Source; the destination and the requester are notified.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.ApproveRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10, or not allowed); NotFound; Conflict (not in the needed state); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveRequestAsync(FamilyTransferDecisionDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyTransferSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.AlreadyActive or FamilyTransferSaveStatus.SameParish or FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideFamilyTransferFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a request for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return action of the Family Transfers page.
        /// Request Flow: FamilyTransferController.ReturnFamilyTransfer() -> FamilyTransferRequestService.ReturnRequestAsync() -> IFamilyTransferRequestRepository.ReturnRequestAsync().
        /// Validation Details: FamilyTransferReasonDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; the source staff while Pending Source, the destination staff while Pending Destination; the requester is notified with the reason.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.ReturnRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10, or not allowed); NotFound; Conflict (not in the needed state); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReturnRequestAsync(FamilyTransferReasonDTO input)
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
                    var saved = await repository.ReturnRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyTransferSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.AlreadyActive or FamilyTransferSaveStatus.SameParish or FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideFamilyTransferFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Transfers page.
        /// Request Flow: FamilyTransferController.RejectFamilyTransfer() -> FamilyTransferRequestService.RejectRequestAsync() -> IFamilyTransferRequestRepository.RejectRequestAsync().
        /// Validation Details: FamilyTransferReasonDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; the source staff while Pending Source, the destination staff while Pending Destination; the requester is notified with the reason.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.RejectRequestAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10, or not allowed); NotFound; Conflict (not in the needed state); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectRequestAsync(FamilyTransferReasonDTO input)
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
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyTransferSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState),
                        FamilyTransferSaveStatus.FamilyCodeExists or FamilyTransferSaveStatus.MemberCodeExists or FamilyTransferSaveStatus.StaffAccountLinked or FamilyTransferSaveStatus.AlreadyActive or FamilyTransferSaveStatus.SameParish or FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideFamilyTransferFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Accepts a request for the destination parish: the family moves.
        /// </summary>
        /// <remarks>
        /// Purpose: The Accept action of the Family Transfers page (incoming).
        /// Request Flow: FamilyTransferController.AcceptFamilyTransfer() -> FamilyTransferRequestService.AcceptRequestAsync() -> IFamilyTransferRequestRepository.AcceptRequestAsync().
        /// Validation Details: FamilyTransferDecisionDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; only the destination staff, only while Pending Destination; a family or member code clash at the destination (F6) or a member whose sign-in holds a staff role (script 858) refuses it; otherwise the family, its members and their sign-ins move in one transaction (F21) and the requester, the family and the source parish are notified.
        /// Repository Interaction: Calls IFamilyTransferRequestRepository.AcceptRequestAsync().
        /// Response Details: Success "Transferred Successfully."; UnAuthorized; Forbidden (role 10, or not allowed); NotFound; Conflict (not pending at the destination, or a code clash); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AcceptRequestAsync(FamilyTransferDecisionDTO input)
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
                    var saved = await repository.AcceptRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferSaveStatus)saved.Result switch
                    {
                        FamilyTransferSaveStatus.Done => (ErrorCodes.Success, ParishMessages.TransferredSuccessfully),
                        FamilyTransferSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        FamilyTransferSaveStatus.NotInState => (ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState),
                        FamilyTransferSaveStatus.FamilyCodeExists => (ErrorCodes.Conflict, ParishMessages.TransferCodeExists),
                        FamilyTransferSaveStatus.MemberCodeExists => (ErrorCodes.Conflict, ParishMessages.TransferMemberCodeExists),
                        FamilyTransferSaveStatus.StaffAccountLinked => (ErrorCodes.Conflict, ParishMessages.FamilyTransferStaffAccount),
                        FamilyTransferSaveStatus.AlreadyActive or FamilyTransferSaveStatus.SameParish or FamilyTransferSaveStatus.DestinationInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideFamilyTransferFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
