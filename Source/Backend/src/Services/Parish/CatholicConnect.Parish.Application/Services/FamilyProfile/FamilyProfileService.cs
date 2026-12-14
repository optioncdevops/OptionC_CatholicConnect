namespace CatholicConnect.Parish.Application.Services.FamilyProfile
{
    /// <summary>
    /// Business-logic implementation of IFamilyProfileService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Family Profile page and of the Head of Family's update (script 860); the family is always the one of the member linked to the signed-in account, never an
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

        #region PUT Methods

        /// <summary>
        /// Saves the home phone, e-mail and addresses of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Family Info dialog of the Family Profile.
        /// Request Flow: FamilyProfileController.UpdateMyFamily() -> FamilyProfileService.UpdateOwnFamilyAsync() -> IFamilyProfileRepository.UpdateOwnFamilyAsync().
        /// Validation Details: FamilyProfileUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The family is the one of the signed-in account; maps the procedure outcome: Success, NotFound for an account without a member,
        /// Forbidden while General Settings does not allow it or for a member who is not the Head of Family, UnprocessableEntity for a state, Conflict with one neutral
        /// message for an e-mail that may not be used (another family's, or another user's sign-in e-mail; script 861).
        /// Repository Interaction: Calls IFamilyProfileRepository.UpdateOwnFamilyAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateOwnFamilyAsync(FamilyProfileUpdateDTO input)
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
                    var saved = await repository.UpdateOwnFamilyAsync(input);
                    (result.StatusCode, result.StatusMessage) = (FamilyProfileSaveStatus)saved.Result switch
                    {
                        FamilyProfileSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        FamilyProfileSaveStatus.NoMember => (ErrorCodes.NotFound, ParishMessages.MemberPortalNotAMember),
                        FamilyProfileSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ParishMessages.FamilyProfileUpdateNotAllowed),
                        FamilyProfileSaveStatus.NotHead => (ErrorCodes.Forbidden, ParishMessages.FamilyProfileNotHead),
                        FamilyProfileSaveStatus.StateNotInCountry => (ErrorCodes.UnprocessableEntity, ParishMessages.StateNotInCountry),
                        FamilyProfileSaveStatus.StateRequired => (ErrorCodes.UnprocessableEntity, ParishMessages.StateRequired),
                        FamilyProfileSaveStatus.EmailNotAllowed => (ErrorCodes.Conflict, ParishMessages.FamilyProfileEmailNotAllowed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdateFamilyProfileFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
