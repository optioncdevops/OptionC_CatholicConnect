namespace CatholicConnect.Donor.Application.Services.Membership
{
    /// <summary>
    /// Business-logic implementation of IMembershipService for the Donor microservice.
    /// Service Responsibility:
    /// - Calls IMembershipRepository (which passes the caller of the token), maps the outcome codes of the procedure (GroupOutcome) to a status
    ///   and a catalog message, and owns every ResultArgs.
    /// </summary>
    public class MembershipService(IMembershipRepository repository, UserContextData userContext, ILogger<MembershipService> logger): IMembershipService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's referred organisations or open invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: Organization Details (legacy org-view, GetDonorOrganizationsDetails ActionId 1 with the donor from the browser).
        /// Request Flow: MembershipController.GetList() -> MembershipService.GetListAsync() -> IMembershipRepository.GetListAsync().
        /// Validation Details: MembershipQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given; an empty page is a success.
        /// Repository Interaction: Calls IMembershipRepository.GetListAsync() (Donor.usp_Membership_Manage ActionId 1).
        /// Response Details: Success with "Data Retrieved Successfully." and a PagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the list.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(MembershipQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetMembershipsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers the caller's own invitation to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Invited Organization (legacy GetDonorOrganizationsDetails ActionId 4, a GET that changed any row by id).
        /// Request Flow: MembershipController.Respond() -> MembershipService.RespondAsync() -> IMembershipRepository.RespondAsync().
        /// Validation Details: MembershipRespondDTOValidator ran before the action.
        /// Business Logic: Outcomes: Done Success "Joined Successfully." or "Rejected Successfully." (legacy texts); NotFound (not an open
        /// invitation of the caller) NotFound; any other code InternalServerError.
        /// Repository Interaction: Calls IMembershipRepository.RespondAsync() (Donor.usp_Membership_Manage ActionId 2).
        /// Response Details: Success; NotFound "No Record Found."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The invitation and the answer.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RespondAsync(MembershipRespondDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.RespondAsync(input);
                GroupService.ApplyOutcome(result, saved.Outcome, ErrorCodes.Success, input.Accept ? DonorMessages.InvitationJoined : DonorMessages.InvitationRejected);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveMembershipFailed, input.MembershipId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
