namespace CatholicConnect.Core
{
    /// <summary>
    /// Common base class for all API controllers in the solution.
    /// Applies the shared route template, JSON content type and default response metadata,
    /// and exposes helpers that convert a <see cref="ResultArgs"/> into the matching HTTP response.
    /// </summary>
    [ApiController]
    [Route(ApiRouteConstants.APIController)]
    [Produces(InputType.ApplicationJson)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [SwaggerResponse(StatusCodes.Status200OK, ErrorMessages.Success)]
    [SwaggerResponse(StatusCodes.Status400BadRequest, ErrorMessages.BadRequest)]
    [SwaggerResponse(StatusCodes.Status404NotFound, ErrorMessages.NotFound)]
    [SwaggerResponse(StatusCodes.Status500InternalServerError, ErrorMessages.InternalServerError)]
    public class BaseController: ControllerBase
    {
        /// <summary>
        /// Writes an audit entry to the Serilog pipeline; entries that carry ChangeData are stored in the audit-log table.
        /// </summary>
        /// <param name="userId">Identifier of the user who performed the action.</param>
        /// <param name="controllerName">Name of the controller that raised the audit entry.</param>
        /// <param name="actionName">Name of the action that raised the audit entry.</param>
        /// <param name="changeData">Description or serialized form of the data that was changed.</param>
        /// <param name="message">Log message text; defaults to "Audit".</param>
        [ApiExplorerSettings(IgnoreApi = true)]
        public void AuditSeriLog(string userId, string controllerName = "", string actionName = "", string changeData = "", string message = AuditLogMessages.DefaultMessage)
        {
            using (LogContext.PushProperty(LogProperty.UserId, userId))
            using (LogContext.PushProperty(LogProperty.ControllerName, controllerName))
            using (LogContext.PushProperty(LogProperty.ActionName, actionName))
            using (LogContext.PushProperty(LogProperty.ChangeData, changeData))
            {
                Log.Information(AuditLogMessages.EntryTemplate, message);
            }
        }

        /// <summary>
        /// Converts a service <see cref="ResultArgs"/> into the matching HTTP response.
        /// </summary>
        /// <param name="resultArgs">Result produced by the service layer.</param>
        /// <param name="type">HTTP verb of the calling action; defaults to HttpGet.</param>
        /// <returns>The HTTP action result that wraps the result envelope; a null result produces 400.</returns>
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult ApiResultArgs(ResultArgs resultArgs, APIHttpType type = APIHttpType.HttpGet)
        {
            if (resultArgs is null)
            {
                return BadRequest();
            }

            ResultArgsHandler.SetResultArgs(resultArgs, type);
            return GetResponseByStatusCode(resultArgs.StatusCode, resultArgs);
        }

        /// <summary>
        /// Converts a typed service <see cref="ResultArgs{T}"/> into the matching HTTP response.
        /// </summary>
        /// <typeparam name="T">Type of the payload carried by the result.</typeparam>
        /// <param name="resultArgs">Typed result produced by the service layer.</param>
        /// <param name="type">HTTP verb of the calling action; defaults to HttpGet.</param>
        /// <returns>The HTTP action result that wraps the result envelope; a null result produces 400.</returns>
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult ApiResultArgs<T>(ResultArgs<T> resultArgs, APIHttpType type = APIHttpType.HttpGet)
        {
            if (resultArgs is null)
            {
                return BadRequest();
            }

            ResultArgsHandler.SetResultArgs(resultArgs, type);
            return GetResponseByStatusCode(resultArgs.StatusCode, resultArgs);
        }

        /// <summary>
        /// Converts a service <see cref="ResultArgs"/> that may carry a stored file into the matching HTTP response: the file itself when the
        /// service succeeded and its ResultData is a <see cref="FileDownloadResult"/>, otherwise the same answer as <see cref="ApiResultArgs(ResultArgs, APIHttpType)"/>.
        /// </summary>
        /// <param name="resultArgs">Result produced by the service layer; a successful one carries a <see cref="FileDownloadResult"/>.</param>
        /// <param name="type">HTTP verb of the calling action; defaults to HttpGet.</param>
        /// <returns>A file response with the content type of the file, its download name when the service gave one, and X-Content-Type-Options nosniff, or the JSON envelope answer for a refusal or a failure.</returns>
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult ApiFileResultArgs(ResultArgs resultArgs, APIHttpType type = APIHttpType.HttpGet)
        {
            if (resultArgs is { StatusCode: ErrorCodes.Success, ResultData: FileDownloadResult file })
            {
                Response.Headers.XContentTypeOptions = "nosniff";
                return string.IsNullOrEmpty(file.FileName) ? File(file.Content, file.ContentType) : File(file.Content, file.ContentType, file.FileName);
            }

            return ApiResultArgs(resultArgs, type);
        }

        /// <summary>
        /// Builds a 400 Bad Request response carrying the supplied message.
        /// </summary>
        /// <param name="message">Message returned to the client.</param>
        /// <returns>A Bad Request action result.</returns>
        [ApiExplorerSettings(IgnoreApi = true)]
        protected IActionResult BadRequestApi(string message)
        {
            return ApiResultArgs(
                new ResultArgs
                {
                    StatusCode = ErrorCodes.BadRequest,
                    StatusMessage = message
                },
                APIHttpType.HttpPost);
        }

        private IActionResult GetResponseByStatusCode(long statusCode, object resultArgs)
        {
            return statusCode switch
            {
                StatusCodes.Status200OK => Ok(resultArgs),
                StatusCodes.Status102Processing => Ok(resultArgs),
                StatusCodes.Status201Created => Created(string.Empty, resultArgs),
                StatusCodes.Status202Accepted => Accepted(resultArgs),
                StatusCodes.Status204NoContent => NoContent(),
                StatusCodes.Status400BadRequest => BadRequest(resultArgs),
                StatusCodes.Status401Unauthorized => Unauthorized(resultArgs),
                StatusCodes.Status403Forbidden => StatusCode(StatusCodes.Status403Forbidden, resultArgs),
                StatusCodes.Status404NotFound => NotFound(resultArgs),
                StatusCodes.Status408RequestTimeout => StatusCode(StatusCodes.Status408RequestTimeout, resultArgs),
                StatusCodes.Status409Conflict => Conflict(resultArgs),
                StatusCodes.Status412PreconditionFailed => StatusCode(StatusCodes.Status412PreconditionFailed, resultArgs),
                StatusCodes.Status413PayloadTooLarge => StatusCode(StatusCodes.Status413PayloadTooLarge, resultArgs),
                StatusCodes.Status415UnsupportedMediaType => StatusCode(StatusCodes.Status415UnsupportedMediaType, resultArgs),
                StatusCodes.Status422UnprocessableEntity => UnprocessableEntity(resultArgs),
                StatusCodes.Status500InternalServerError => StatusCode(StatusCodes.Status500InternalServerError, resultArgs),
                StatusCodes.Status503ServiceUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, resultArgs),
                ErrorCodes.Deleted => Ok(resultArgs),
                ErrorCodes.Exist => Conflict(resultArgs),
                ErrorCodes.AlreadyExist => Conflict(resultArgs),
                _ => BadRequest(resultArgs)
            };
        }
    }
}
