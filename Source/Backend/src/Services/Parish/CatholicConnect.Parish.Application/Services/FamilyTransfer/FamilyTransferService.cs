namespace CatholicConnect.Parish.Application.Services.FamilyTransfer
{
    /// <summary>
    /// Business-logic implementation of IFamilyTransferService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Transfer Family dialog and the Family History page, maps the typed procedure outcomes to catalog messages and
    ///   explicit status codes, and logs failures; the parish is the signed-in user's and the targets are the parishes of its diocese (decision P13).
    /// </summary>
    public class FamilyTransferService(IFamilyTransferRepository repository, UserContextData userContext, ILogger<FamilyTransferService> logger): IFamilyTransferService
    {
        #region GET Methods

        /// <summary>
        /// Returns the parishes and mission parishes of the diocese a family can move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish and Mission Parish selects of the Transfer Family dialog.
        /// Request Flow: FamilyTransferController.GetTransferOptions() -> FamilyTransferService.GetTargetsAsync() -> IFamilyTransferRepository.GetTargetsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A bounded list returned whole; the own parish is excluded.
        /// Repository Interaction: Calls IFamilyTransferRepository.GetTargetsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the targets; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the targets.</returns>
        public async Task<ResultArgs> GetTargetsAsync()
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
                    result.ResultData = await repository.GetTargetsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetTransferTargetsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the transfers of a family of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family History page.
        /// Request Flow: FamilyTransferController.GetFamilyHistory() -> FamilyTransferService.GetHistoryAsync() -> IFamilyTransferRepository.GetHistoryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A family of another parish has no rows; an empty history is a success.
        /// Repository Interaction: Calls IFamilyTransferRepository.GetHistoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the transfers; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the transfers.</returns>
        public async Task<ResultArgs> GetHistoryAsync(int familyId)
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
                    result.ResultData = await repository.GetHistoryAsync(familyId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyHistoryFailed, familyId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves a family, its members and their sign-in rows to another parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Transfer Family dialog.
        /// Request Flow: FamilyTransferController.TransferFamily() -> FamilyTransferService.TransferAsync() -> IFamilyTransferRepository.TransferAsync().
        /// Validation Details: FamilyTransferDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (Success "Transferred Successfully.", NotFound, UnprocessableEntity for the target, Conflict for a code
        /// that exists in the target parish); the move is one transaction and a transfer row records it.
        /// Repository Interaction: Calls IFamilyTransferRepository.TransferAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The family, the target and the feedback.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> TransferAsync(FamilyTransferDTO input)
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
                    var transferred = await repository.TransferAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyTransferStatus)transferred.Result switch
                    {
                        FamilyTransferStatus.Done => (ErrorCodes.Success, ParishMessages.TransferredSuccessfully),
                        FamilyTransferStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        FamilyTransferStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.TransferParishInvalid),
                        FamilyTransferStatus.MissionParishInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.TransferMissionParishInvalid),
                        FamilyTransferStatus.CodeExists => (ErrorCodes.Conflict, ParishMessages.TransferCodeExists),
                        FamilyTransferStatus.MemberCodeExists => (ErrorCodes.Conflict, ParishMessages.TransferMemberCodeExists),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.TransferFamilyFailed, input.FamilyId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
