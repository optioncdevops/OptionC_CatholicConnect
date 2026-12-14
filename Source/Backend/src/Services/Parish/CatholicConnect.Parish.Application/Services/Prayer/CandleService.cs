namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the votive candle of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcome of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class CandleService(ICandleRepository repository, UserContextData userContext, ILogger<CandleService> logger): ICandleService
    {
        #region POST Methods

        /// <summary>
        /// Lights a candle.
        /// </summary>
        /// <remarks>
        /// Purpose: The Light Candle button of the Today tab.
        /// Request Flow: CandleController.LightCandle() -> ICandleService.LightAsync() -> ICandleRepository.LightAsync().
        /// Validation Details: CandleDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a caller who already has a candle burning gets 409.
        /// Repository Interaction: Calls ICandleRepository.LightAsync().
        /// Response Details: Status 201 with "Your candle is lit.", 409, 401 or 500.
        /// </remarks>
        /// <param name="input">The private intention.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> LightAsync(CandleDTO input)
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
                    var outcome = (CandleOutcome)(await repository.LightAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome == CandleOutcome.Lit ? (ErrorCodes.Created, ParishMessages.CandleLit) : (ErrorCodes.Conflict, ParishMessages.CandleAlreadyBurning);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.LightCandleFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
