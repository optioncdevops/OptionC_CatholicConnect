namespace CatholicConnect.Diocese.Application.Services.LegacyDiocese
{
    /// <summary>
    /// Business-logic implementation of ILegacyDioceseService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the guard in front of every call to the legacy OptionC Diocese API: allow-list, menu right, configuration and diocese link.
    /// </summary>
    public class LegacyDioceseService(IAuthenticationService authenticationService, ILegacyDioceseRepository repository, IOptions<LegacyDioceseApiSetting> options, UserContextData userContext, ILogger<LegacyDioceseService> logger): ILegacyDioceseService
    {
        #region GET Methods

        /// <summary>
        /// Checks whether the signed-in user may make a call to the legacy API and, when allowed, returns where it goes and as whom.
        /// </summary>
        /// <remarks>
        /// Purpose: Guard every forwarded call to the legacy school system on the server.
        /// Request Flow: LegacyDioceseController.ForwardLegacy{Verb}() -> LegacyDioceseService.GetForwardAccessAsync() -> IAuthenticationService.CheckFeatureAccessAsync().
        /// Validation Details: LegacyForwardDTOValidator ran before the action (letters and digits only); the request must carry a user.
        /// Business Logic: In this order: the endpoint "{Controller}/{Action}" must be in LegacyDioceseEndpoints.All with the same HTTP method
        /// (else NotFound, logged as a warning, so the legacy API is never asked for a refused endpoint); the user needs the right of the endpoint's
        /// feature, read for GET and Read/Write for any other method (the refusal of the rights check is returned as it is); LegacyDioceseApi:BaseUrl
        /// and SigningKey must be set (else InternalServerError, logged); the user's diocese (UserContextData.DioceseId of the token) must be linked:
        /// a live, not closed dbo.Diocese row with LegacyDioceseId and LegacyUserId set, edited only on the Acutis Diocese form (owner decision O15;
        /// else Conflict). Security is at diocese level: every account of a linked diocese, whoever it is, reaches the school pages its menu rights
        /// allow, and the legacy diocese always comes from the user's own diocese row, never from the request. An allowed change (any method but GET)
        /// is logged with the user, the diocese and the endpoint (no query or body), because every portal user of a diocese acts as the same legacy user.
        /// Service Interaction: Calls IAuthenticationService.CheckFeatureAccessAsync() and ILegacyDioceseRepository.GetLegacyLinkAsync(); reads LegacyDioceseApiSetting.
        /// Response Details: Success with "Success" and a LegacyForwardResult; UnAuthorized; NotFound with "This School System Function Is Not
        /// Available."; 401 or 403 from the rights check; Conflict with "This Diocese Is Not Linked To The School System."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The legacy controller and action of the call.</param>
        /// <param name="method">The HTTP method the call was made with.</param>
        /// <returns>ResultArgs whose ResultData is a LegacyForwardResult when the call may go ahead.</returns>
        public async Task<ResultArgs> GetForwardAccessAsync(LegacyForwardDTO input, HttpMethod method)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(method);
            var result = new ResultArgs();
            string endpoint = string.Concat(input.LegacyController, "/", input.LegacyAction);
            try
            {
                var setting = options.Value;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!LegacyDioceseEndpoints.All.TryGetValue(endpoint, out var allowed) || allowed.Method != method)
                {
                    AppLogger.LogWarning(logger, null, DioceseLogMessages.LegacyEndpointRefused, userContext.UserId, endpoint, method.Method);
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = DioceseMessages.LegacyEndpointNotAvailable;
                }
                else
                {
                    var access = await authenticationService.CheckFeatureAccessAsync(allowed.Feature, allowed.Method != HttpMethod.Get);
                    if (access.StatusCode != ErrorCodes.Success)
                    {
                        result = access;
                    }
                    else if (string.IsNullOrEmpty(setting.BaseUrl) || string.IsNullOrEmpty(setting.SigningKey))
                    {
                        AppLogger.LogError(logger, null, DioceseLogMessages.LegacyApiNotConfigured, endpoint);
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.InternalServerError;
                    }
                    else if (await repository.GetLegacyLinkAsync() is not { LegacyDioceseId: > 0, LegacyUserId: > 0 } link)
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DioceseMessages.LegacyDioceseNotLinked;
                    }
                    else
                    {
                        if (allowed.Method != HttpMethod.Get)
                        {
                            AppLogger.LogInformation(logger, null, DioceseLogMessages.LegacyChangeForwarded, userContext.UserId, userContext.DioceseId, method.Method, endpoint);
                        }

                        result.ResultData = new LegacyForwardResult { LegacyPath = string.Concat(Constant.ApiRouteConstants.LegacyApiPrefix, endpoint), Link = link };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.Success;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.LegacyForwardCheckFailed, endpoint, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
