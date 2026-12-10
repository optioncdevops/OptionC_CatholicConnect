namespace CatholicConnect.Parish.Application.Services.FamilyProfile
{
    /// <summary>
    /// Business-logic implementation of IFamilyProfileService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the Family Profile page; the family is always the one of the member linked to the signed-in account, never an
    ///   identifier of the request, so no other family can be reached.
    /// </summary>
    public class FamilyProfileService(IFamilyProfileRepository repository, UserContextData userContext, ILogger<FamilyProfileService> logger): IFamilyProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the family of the signed-in member with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Profile page.
        /// Request Flow: FamilyProfileController.GetMyFamilyProfile() -> FamilyProfileService.GetOwnFamilyAsync() -> IFamilyProfileRepository.GetOwnFamilyAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An account that is not linked to a live, not archived member of the parish has no family: NotFound with
        /// ParishMessages.MemberPortalNotAMember. Another member's e-mail, mobile and date of birth are blanked by the procedure (F16).
        /// Repository Interaction: Calls IFamilyProfileRepository.GetOwnFamilyAsync().
        /// Response Details: Success with "Data retrieved successfully." and the profile; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the family profile.</returns>
        public async Task<ResultArgs> GetOwnFamilyAsync()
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
                    var profile = await repository.GetOwnFamilyAsync();
                    if (profile is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ParishMessages.MemberPortalNotAMember;
                    }
                    else
                    {
                        result.ResultData = profile;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetFamilyProfileFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
