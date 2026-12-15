namespace CatholicConnect.Parish.Application.Services.SacramentalRecord
{
    /// <summary>
    /// Business-logic implementation of ISacramentalRecordService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Sacramental Records page; who may be seen is decided by the procedure from the signed-in account (the member, or
    ///   the family for its head), never from the request.
    /// </summary>
    public class SacramentalRecordService(ISacramentalRecordRepository repository, UserContextData userContext, ILogger<SacramentalRecordService> logger): ISacramentalRecordService
    {
        #region GET Methods

        /// <summary>
        /// Returns the members whose records the signed-in member may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Member filter of the Sacramental Records page (one member for a member who is not the head).
        /// Request Flow: SacramentalRecordController.GetMySacramentalRecordMembers() -> SacramentalRecordService.GetViewableMembersAsync() -> ISacramentalRecordRepository.GetViewableMembersAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A linked account always sees at least itself, so an empty answer means the account is not linked to a member: NotFound with
        /// ParishMessages.MemberPortalNotAMember.
        /// Repository Interaction: Calls ISacramentalRecordRepository.GetViewableMembersAsync().
        /// Response Details: Success with "Data retrieved successfully." and the members; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the viewable members.</returns>
        public async Task<ResultArgs> GetViewableMembersAsync()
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
                    var members = await repository.GetViewableMembersAsync();
                    if (members.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ParishMessages.MemberPortalNotAMember;
                    }
                    else
                    {
                        result.ResultData = members;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentalRecordMembersFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the register entries of the viewable members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Sacramental Records page.
        /// Request Flow: SacramentalRecordController.GetMySacramentalRecords() -> SacramentalRecordService.GetRecordsAsync() -> ISacramentalRecordRepository.GetRecordsAsync().
        /// Validation Details: SacramentalRecordQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A bounded list returned whole; a member filter outside the viewable members gives no rows, and an empty list is a success.
        /// Repository Interaction: Calls ISacramentalRecordRepository.GetRecordsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the entries; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The member filter.</param>
        /// <returns>ResultArgs containing the entries.</returns>
        public async Task<ResultArgs> GetRecordsAsync(SacramentalRecordQueryDTO query)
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
                    result.ResultData = await repository.GetRecordsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentalRecordsFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns whether each member the signed-in member may see has received Baptism, First Communion, Confirmation and Marriage.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sacrament Status card of the Sacramental Records page and the Family Sacramental Status grid of the Family Profile.
        /// Request Flow: SacramentalRecordController.GetMySacramentStatus() -> SacramentalRecordService.GetSacramentStatusAsync() -> ISacramentalRecordRepository.GetSacramentStatusAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A linked account always sees at least itself, so an empty answer means the account is not linked to a member: NotFound with
        /// ParishMessages.MemberPortalNotAMember.
        /// Repository Interaction: Calls ISacramentalRecordRepository.GetSacramentStatusAsync().
        /// Response Details: Success with "Data retrieved successfully." and the status per member; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the status per member.</returns>
        public async Task<ResultArgs> GetSacramentStatusAsync()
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
                    var status = await repository.GetSacramentStatusAsync();
                    if (status.Count == 0)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ParishMessages.MemberPortalNotAMember;
                    }
                    else
                    {
                        result.ResultData = status;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentStatusFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
