namespace CatholicConnect.Institution.Application.Services.Menu
{
    /// <summary>
    /// Business-logic implementation of IMenuService for the Institution microservice (decision IN9).
    /// Service Responsibility:
    /// - Re-reads the account in the institution of its token and answers the menu of its row (the role's rights and the access the Admin gave), owning every ResultArgs.
    /// </summary>
    public class MenuService(IAuthenticationRepository authenticationRepository, IMenuRepository repository, UserContextData userContext, ILogger<MenuService> logger): IMenuService
    {
        #region GET Methods

        /// <summary>
        /// Returns the menu of the signed-in account in the institution of its token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sidebar of the portal (also part of the sign-in and session answers).
        /// Request Flow: MenuController.GetMenu() -> MenuService.GetMenuAsync() -> IAuthenticationRepository.GetAccountInInstitutionAsync(), IMenuRepository.GetMenuAsync().
        /// Validation Details: The token must carry an account and an institution (a choice token answers UnAuthorized with "Choose Your Institution First.").
        /// Business Logic: A missing, inactive or locked account, a row switched off or a closed institution answers UnAuthorized; a role that changed since the token was issued
        /// answers UnAuthorized with "Your Access Has Changed. Please Sign In Again.".
        /// Repository Interaction: Calls IAuthenticationRepository.GetAccountInInstitutionAsync() and IMenuRepository.GetMenuAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the menu; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the list of MenuFeatureResult.</returns>
        public async Task<ResultArgs> GetMenuAsync()
        {
            var result = new ResultArgs();
            try
            {
                var member = userContext.UserId > 0 && userContext.InstitutionId > 0 ? await authenticationRepository.GetAccountInInstitutionAsync(userContext.UserId, userContext.InstitutionId) : null;
                if (userContext.UserId > 0 && userContext.InstitutionId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = InstitutionMessages.InstitutionNotChosen;
                }
                else if (member is null || !member.IsActive || member.IsLocked)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (member.PortalRole != userContext.PortalRole)
                {
                    AppLogger.LogWarning(logger, null, InstitutionLogMessages.SessionOutdated, userContext.UserId, userContext.InstitutionId);
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = InstitutionMessages.SessionOutdated;
                }
                else
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = await repository.GetMenuAsync(new MenuQueryDTO { InstitutionId = member.InstitutionId, InstitutionUserId = member.InstitutionUserId, PortalRole = member.PortalRole });
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, InstitutionLogMessages.GetSessionFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
