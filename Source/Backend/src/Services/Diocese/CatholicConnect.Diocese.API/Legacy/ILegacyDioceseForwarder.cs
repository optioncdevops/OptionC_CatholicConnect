namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Sends an allowed call to the legacy OptionC Diocese API and streams its answer back unchanged (owner decision O1: the browser never
    /// reaches the legacy host and never holds a legacy token).
    /// </summary>
    public interface ILegacyDioceseForwarder
    {
        /// <summary>
        /// Forwards the controller's current request when the guard allowed it, or answers with the guard's refusal.
        /// </summary>
        /// <param name="controller">The controller of the request: its HttpContext is forwarded and its ApiResultArgs answers a refusal.</param>
        /// <param name="access">The answer of ILegacyDioceseService.GetForwardAccessAsync().</param>
        /// <param name="type">The HTTP verb of the action, for ApiResultArgs.</param>
        /// <returns>The refusal, an empty result when the legacy answer was already written, or a 503 when the legacy API did not answer.</returns>
        Task<IActionResult> ForwardAsync(BaseController controller, ResultArgs access, APIHttpType type);
    }
}
