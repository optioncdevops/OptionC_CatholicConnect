namespace CatholicConnect.Parish.Application.Services.MyHousehold
{
    /// <summary>
    /// Business-logic implementation of IMyHouseholdService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the household information of the Member Portal and logs failures; the parish and the user are the token's, never values
    ///   of the request. Who is the Head of Household is decided by the procedure (script 882).
    /// </summary>
    public class MyHouseholdService(IMyHouseholdRepository repository, UserContextData userContext, ILogger<MyHouseholdService> logger): IMyHouseholdService
    {
        #region GET Methods

        /// <summary>
        /// Returns the household of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Household card of the Family Profile in the Member Portal.
        /// Request Flow: MyHouseholdController.GetMyHousehold() -> MyHouseholdService.GetMyHouseholdAsync() -> IMyHouseholdRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A family in no household is not an error: the answer is a success with no data, and the page shows no Household card.
        /// Repository Interaction: Calls IMyHouseholdRepository.GetSummaryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the household or null; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the household, or no data.</returns>
        public async Task<ResultArgs> GetMyHouseholdAsync()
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
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyHouseholdFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the families of the household and their members, for the Head of Household only.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Household page of the Member Portal.
        /// Request Flow: MyHouseholdController.GetMyHouseholdFamilies() -> MyHouseholdService.GetMyHouseholdFamiliesAsync() -> IMyHouseholdRepository.GetFamiliesAsync().
        /// Validation Details: The request must carry a user; FeatureAccessFilter already refused a caller who is not the Head of Household (GetAccess version 4).
        /// Business Logic: The procedure's IsHead flag is checked again, so a member who is not the head never gets the families.
        /// Repository Interaction: Calls IMyHouseholdRepository.GetFamiliesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the families and members; Forbidden with ParishMessages.MyHouseholdNotHead;
        /// UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the families and the members.</returns>
        public async Task<ResultArgs> GetMyHouseholdFamiliesAsync()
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
                    var families = await repository.GetFamiliesAsync();
                    if (!families.IsHead)
                    {
                        result.StatusCode = ErrorCodes.Forbidden;
                        result.StatusMessage = ParishMessages.MyHouseholdNotHead;
                    }
                    else
                    {
                        result.ResultData = families;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyHouseholdFamiliesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
