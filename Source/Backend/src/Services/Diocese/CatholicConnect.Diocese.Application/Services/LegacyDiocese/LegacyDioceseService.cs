namespace CatholicConnect.Diocese.Application.Services.LegacyDiocese
{
    /// <summary>
    /// Business-logic implementation of ILegacyDioceseService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the guard in front of every call to the legacy OptionC Diocese API: allow-list, menu right, configuration, diocese link and
    ///   the signed-in account's own legacy login (owner decision O17).
    /// </summary>
    public class LegacyDioceseService(IAuthenticationService authenticationService, ILegacyDioceseRepository repository, ILegacySyncService legacySync, IOptions<LegacyDioceseApiSetting> options, UserContextData userContext, ILogger<LegacyDioceseService> logger): ILegacyDioceseService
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
        /// and SigningKey must be set (else InternalServerError, logged); the user's diocese (UserContextData.DioceseId of the token) must be live, not closed
        /// and linked (a dbo.LegacyDioceseXref row; else Conflict "This Diocese Is Not Linked To The School System."). Owner decision O17: the call is made as
        /// the signed-in account's OWN legacy login (dbo.LegacyUserXref); when it has none in use for that legacy diocese, or the account changed after the
        /// last sync, ILegacySyncService.SyncUserAsync creates or updates it first (an account that had a login keeps it only when the legacy API could not
        /// be asked; a refusal or an unusable account means no login); without a login the answer is Conflict "Your Account Could Not Be Linked To The School
        /// System. Please Try Again Later.". The legacy logins of removed accounts are disabled by the background worker's sweep (owner decision O18), not here.
        /// The legacy diocese and login always come from the user's own rows, never from the request. An allowed change (any method but GET) is logged with the user,
        /// the diocese and the endpoint (no query or body).
        /// Service Interaction: Calls IAuthenticationService.CheckFeatureAccessAsync(), ILegacyDioceseRepository.GetLegacyLinkAsync() and ILegacySyncService.SyncUserAsync() (DPCommon); reads LegacyDioceseApiSetting.
        /// Response Details: Success with "Success" and a LegacyForwardResult; UnAuthorized; NotFound with "This School System Function Is Not
        /// Available."; 401 or 403 from the rights check; Conflict with "This Diocese Is Not Linked To The School System." or "Your Account Could Not Be
        /// Linked To The School System. Please Try Again Later."; InternalServerError (logged).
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
                    else if (await repository.GetLegacyLinkAsync() is not { LegacyDioceseId: > 0 } link)
                    {
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DioceseMessages.LegacyDioceseNotLinked;
                    }
                    else
                    {
                        if (link.UserSyncDue)
                        {
                            link.LegacySiteLoginId = await legacySync.SyncUserAsync(userContext.UserId) ?? link.LegacySiteLoginId;
                        }

                        if (link.LegacySiteLoginId is not > 0)
                        {
                            result.StatusCode = ErrorCodes.Conflict;
                            result.StatusMessage = DioceseMessages.LegacyUserNotLinked;
                            return result;
                        }

                        if (allowed.Method != HttpMethod.Get)
                        {
                            AppLogger.LogInformation(logger, null, DioceseLogMessages.LegacyChangeForwarded, userContext.UserId, userContext.DioceseId, method.Method, endpoint);
                        }

                        result.ResultData = new LegacyForwardResult { LegacyPath = string.Concat(Constant.ApiRouteConstants.LegacyApiPrefix, endpoint), Endpoint = endpoint, Link = link };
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
