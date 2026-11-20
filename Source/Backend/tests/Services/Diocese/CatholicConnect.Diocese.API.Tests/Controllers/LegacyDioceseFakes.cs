namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ILegacyDioceseService: answers the configured result and records the endpoint and method it was asked for.
    /// </summary>
    public sealed class FakeLegacyDioceseService: ILegacyDioceseService
    {
        /// <summary>Gets or sets the answer of GetForwardAccessAsync.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the last call asked for.</summary>
        public LegacyForwardDTO? LastInput { get; private set; }

        /// <summary>Gets the last HTTP method asked for.</summary>
        public HttpMethod? LastMethod { get; private set; }

        /// <summary>Records the call and answers the configured result.</summary>
        /// <param name="input">The legacy controller and action.</param>
        /// <param name="method">The HTTP method.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetForwardAccessAsync(LegacyForwardDTO input, HttpMethod method)
        {
            LastInput = input;
            LastMethod = method;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ILegacyDioceseForwarder: records the guard's answer it received and returns a 200 status result.
    /// </summary>
    public sealed class FakeLegacyDioceseForwarder: ILegacyDioceseForwarder
    {
        /// <summary>Gets the guard answer the forwarder received.</summary>
        public ResultArgs? Received { get; private set; }

        /// <summary>Gets the verb the forwarder received.</summary>
        public APIHttpType? ReceivedType { get; private set; }

        /// <summary>Records the answer and returns 200.</summary>
        /// <param name="controller">The controller of the request.</param>
        /// <param name="access">The guard's answer.</param>
        /// <param name="type">The verb of the action.</param>
        /// <returns>A 200 status result.</returns>
        public Task<IActionResult> ForwardAsync(BaseController controller, ResultArgs access, APIHttpType type)
        {
            Received = access;
            ReceivedType = type;
            return Task.FromResult<IActionResult>(new StatusCodeResult(StatusCodes.Status200OK));
        }
    }

    /// <summary>
    /// Hand-written fake of YARP's IHttpForwarder: records the destination and the transformer and answers the configured forwarder error,
    /// writing a 200 answer when there is none.
    /// </summary>
    public sealed class FakeHttpForwarder: IHttpForwarder
    {
        /// <summary>Gets or sets the error the forward ends with.</summary>
        public ForwarderError Error { get; set; } = ForwarderError.None;

        /// <summary>Gets the destination the call was sent to.</summary>
        public string? Destination { get; private set; }

        /// <summary>Gets the transformer of the call.</summary>
        public HttpTransformer? Transformer { get; private set; }

        /// <summary>Gets the number of forwards.</summary>
        public int Calls { get; private set; }

        /// <summary>Records the call; writes a 200 status when the configured error is None.</summary>
        /// <param name="context">The current request.</param>
        /// <param name="destinationPrefix">The destination.</param>
        /// <param name="httpClient">The client.</param>
        /// <param name="requestConfig">The request settings.</param>
        /// <param name="transformer">The transformer.</param>
        /// <returns>The configured error.</returns>
        public ValueTask<ForwarderError> SendAsync(HttpContext context, string destinationPrefix, HttpMessageInvoker httpClient, ForwarderRequestConfig requestConfig, HttpTransformer transformer)
        {
            ArgumentNullException.ThrowIfNull(context);
            Calls++;
            Destination = destinationPrefix;
            Transformer = transformer;
            context.Response.StatusCode = Error == ForwarderError.None ? StatusCodes.Status200OK : StatusCodes.Status502BadGateway;
            return ValueTask.FromResult(Error);
        }

        /// <summary>Same as the overload without a cancellation token.</summary>
        /// <param name="context">The current request.</param>
        /// <param name="destinationPrefix">The destination.</param>
        /// <param name="httpClient">The client.</param>
        /// <param name="requestConfig">The request settings.</param>
        /// <param name="transformer">The transformer.</param>
        /// <param name="cancellationToken">Not used.</param>
        /// <returns>The configured error.</returns>
        public ValueTask<ForwarderError> SendAsync(HttpContext context, string destinationPrefix, HttpMessageInvoker httpClient, ForwarderRequestConfig requestConfig, HttpTransformer transformer, CancellationToken cancellationToken)
        {
            return SendAsync(context, destinationPrefix, httpClient, requestConfig, transformer);
        }
    }

    /// <summary>
    /// Settings of the legacy API used by the API tests (a fictional address and a test key, never a real one).
    /// </summary>
    public static class LegacyTestSettings
    {
        /// <summary>A signing key long enough for HMAC SHA-256.</summary>
        public const string Key = "a-development-test-key-of-at-least-32-bytes";

        /// <summary>Creates the settings.</summary>
        /// <returns>The settings with BaseUrl and SigningKey (the diocese link is a database row, not a setting).</returns>
        public static LegacyDioceseApiSetting Create()
        {
            return new LegacyDioceseApiSetting
            {
                BaseUrl = "http://legacy.test",
                SigningKey = Key
            };
        }
    }
}
