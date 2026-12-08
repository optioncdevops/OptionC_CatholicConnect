namespace CatholicConnect.Institution.Application.Services.Profile
{
    /// <summary>
    /// Business-logic implementation of IProfileService for the Institution microservice (My Profile, decision IN20).
    /// Service Responsibility:
    /// - Reads and saves the signed-in account's own profile through IProfileRepository (the account and the institution from the token) and owns every ResultArgs.
    /// </summary>
    public class ProfileService(IProfileRepository repository, UserContextData userContext, ILogger<ProfileService> logger): IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in account in the institution of its token.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Profile page.
        /// Request Flow: ProfileController.GetProfile() -> ProfileService.GetProfileAsync() -> IProfileRepository.GetProfileAsync().
        /// Validation Details: The token must carry an account and an institution; FeatureAccessFilter (My Profile) checked the account in its institution.
        /// Business Logic: No row (the account lost its row in the meantime) answers NotFound.
        /// Repository Interaction: Calls IProfileRepository.GetProfileAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a ProfileResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a ProfileResult.</returns>
        public async Task<ResultArgs> GetProfileAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var profile = await repository.GetProfileAsync();
                    result.StatusCode = profile is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = profile is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = profile;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of My Profile.
        /// Request Flow: ProfileController.UpdateProfile() -> ProfileService.UpdateProfileAsync() -> IProfileRepository.UpdateProfileAsync().
        /// Validation Details: ProfileDTOValidator ran before the action; the token must carry an account and an institution.
        /// Business Logic: Only the account's own names; the e-mail (the login) is not changed. The account is shared by every portal of the e-mail (IN19).
        /// Repository Interaction: Calls IProfileRepository.UpdateProfileAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The first and last name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateProfileAsync(ProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int rows = await repository.UpdateProfileAsync(input);
                    result.StatusCode = rows > 0 ? ErrorCodes.Success : ErrorCodes.NotFound;
                    result.StatusMessage = rows > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.NoRecordFound;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.ProfileFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
