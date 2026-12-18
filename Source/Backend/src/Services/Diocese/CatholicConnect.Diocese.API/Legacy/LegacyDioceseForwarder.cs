namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Forwards the calls of the Diocese portal to the legacy OptionC Diocese API through YARP's IHttpForwarder, so JSON bodies, multipart
    /// uploads and file downloads pass through streamed and unchanged. It runs only after ILegacyDioceseService allowed the call.
    /// Known deviation (backend-api-standards references/known-deviations.md): the 503 outcome is set here, not in the service, because the
    /// transport failure is only known after the forward; its status and message still come from the Diocese catalog.
    /// </summary>
    public sealed class LegacyDioceseForwarder(IHttpForwarder forwarder, ILegacyWriteGuard writeGuard, ILegacyDioceseTokenGenerator tokenGenerator, IOptions<LegacyDioceseApiSetting> options, UserContextData userContext, ILogger<LegacyDioceseForwarder> logger): ILegacyDioceseForwarder
    {
        /// <summary>
        /// The HTTP client of the forwarder, shared by every call (one connection pool): no proxy, no redirects, no cookies and no
        /// decompression, as YARP recommends for a forwarder.
        /// </summary>
        private static readonly HttpMessageInvoker _invoker = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.None, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(LegacyDioceseLimits.ConnectTimeoutSeconds) });

        /// <summary>
        /// Forwards the controller's current request when the guard allowed it, or answers with the guard's refusal.
        /// </summary>
        /// <remarks>
        /// Purpose: The transport half of the legacy calls; the rules are in LegacyDioceseService.
        /// Request Flow: LegacyDioceseController.ForwardLegacy{Verb}() -> LegacyDioceseForwarder.ForwardAsync() -> IHttpForwarder.SendAsync() -> legacy API.
        /// Business Logic: A refusal (any status but 200, or no LegacyForwardResult) is answered through the controller's ApiResultArgs. The body of
        /// an allowed write is then checked by ILegacyWriteGuard (400 with field errors, 409, the safe rich text of a training event); its refusal is
        /// answered the same way and nothing is sent to the legacy API. An allowed call gets a legacy token for the diocese and is sent to LegacyDioceseApi:BaseUrl with LegacyDioceseTransformer; the legacy
        /// status, allowed headers and body are written to the response as they come (a legacy 401, 403 or 5xx is replaced by the catalog 503, and any
        /// other legacy 4xx by a catalog message with the same status, in LegacyDioceseTransformer, and logged here with the legacy status). When the legacy API cannot be reached before anything was
        /// written, the caller gets 503 with "The School System Is Not Available. Please Try Again Later."; the forwarder error is logged
        /// without the token.
        /// Response Details: The refusal; an empty result after the legacy answer was written; 503.
        /// </remarks>
        /// <param name="controller">The controller of the request: its HttpContext is forwarded and its ApiResultArgs answers a refusal.</param>
        /// <param name="access">The answer of ILegacyDioceseService.GetForwardAccessAsync().</param>
        /// <param name="type">The HTTP verb of the action, for ApiResultArgs.</param>
        /// <returns>The refusal, an empty result when the legacy answer was already written, or a 503 when the legacy API did not answer.</returns>
        public async Task<IActionResult> ForwardAsync(BaseController controller, ResultArgs access, APIHttpType type)
        {
            ArgumentNullException.ThrowIfNull(controller);
            ArgumentNullException.ThrowIfNull(access);
            if (access.StatusCode != ErrorCodes.Success || access.ResultData is not LegacyForwardResult target)
            {
                return controller.ApiResultArgs(access, type);
            }

            var context = controller.HttpContext;
            var check = await writeGuard.CheckAsync(context, target);
            if (check.StatusCode != ErrorCodes.Success)
            {
                return controller.ApiResultArgs(check, type);
            }

            var setting = options.Value;
            var transformer = new LegacyDioceseTransformer(target.LegacyPath, tokenGenerator.CreateToken(target.Link), target.Link) { SuccessMessage = target.SuccessMessage };
            var requestConfig = new ForwarderRequestConfig { ActivityTimeout = TimeSpan.FromSeconds(setting.TimeoutSeconds) };
            var error = await forwarder.SendAsync(context, setting.BaseUrl, _invoker, requestConfig, transformer);
            if (transformer.ReplacedLegacyStatus.HasValue)
            {
                AppLogger.LogWarning(logger, null, DioceseLogMessages.LegacyAnswerReplaced, target.LegacyPath, userContext.DioceseId, transformer.ReplacedLegacyStatus.Value);
            }

            if (transformer.RejectedLegacyStatus.HasValue)
            {
                AppLogger.LogWarning(logger, null, LegacyDioceseLogMessages.LegacyAnswerRejected, target.LegacyPath, userContext.DioceseId, transformer.RejectedLegacyStatus.Value);
            }

            if (error == ForwarderError.None || context.Response.HasStarted)
            {
                return new EmptyResult();
            }

            AppLogger.LogError(logger, context.Features.Get<IForwarderErrorFeature>()?.Exception, DioceseLogMessages.LegacyForwardFailed, target.LegacyPath, userContext.DioceseId, error);
            return controller.ApiResultArgs(new ResultArgs { StatusCode = DioceseErrorCodes.LegacyApiUnavailable, StatusMessage = DioceseMessages.LegacyApiUnavailable }, type);
        }
    }
}
