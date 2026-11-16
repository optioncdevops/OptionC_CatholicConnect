namespace CatholicConnect.Parish.Application.Services.SacramentMember
{
    /// <summary>
    /// Business-logic implementation of ISacramentMemberService for the Parish microservice.
    /// Service Responsibility:
    /// - Answers the member picker of the register forms for the parish of the token; a parishioner (role 10) may not search the parish members (the legacy
    ///   picker was served by an anonymous controller and its family filter returned the whole parish).
    /// </summary>
    public class SacramentMemberService(ISacramentMemberRepository repository, UserContextData userContext, ILogger<SacramentMemberService> logger): ISacramentMemberService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live members of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The member picker of the register forms (server-side search).
        /// Request Flow: {Register}Controller.Search{Register}Members() -> SacramentMemberService.SearchMembersAsync() -> ISacramentMemberRepository.SearchMembersAsync().
        /// Validation Details: SacramentMemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A caller of role 10 is refused (Forbidden): a parishioner sees the own family only.
        /// Repository Interaction: Calls ISacramentMemberRepository.SearchMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; Forbidden; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> SearchMembersAsync(SacramentMemberQueryDTO query)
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
                else if (userContext.RoleId == SacramentLimits.MemberRoleId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.SearchMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SearchSacramentMembersFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one live member of the parish with the baptism data.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill a register form from the chosen member (names, gender, date of birth; for the later registers the baptism data).
        /// Request Flow: {Register}Controller.Get{Register}Member() -> SacramentMemberService.GetMemberAsync() -> ISacramentMemberRepository.GetMemberAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A caller of role 10 is refused (Forbidden); a member of another parish answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ISacramentMemberRepository.GetMemberAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; Forbidden; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        public async Task<ResultArgs> GetMemberAsync(int memberId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (userContext.RoleId == SacramentLimits.MemberRoleId)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var member = await repository.GetMemberAsync(memberId);
                    result.StatusCode = member is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = member is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = member;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentMemberFailed, memberId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
