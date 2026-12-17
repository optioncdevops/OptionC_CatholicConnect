namespace CatholicConnect.Diocese.API.Legacy
{
    /// <summary>
    /// Checks the body of an allowed legacy write call before LegacyDioceseForwarder sends it on: the validator of the endpoint's body (400 with
    /// field errors), the business rules that need data (ILegacyWriteCheckService) and the safe rich text of a training event.
    /// </summary>
    public interface ILegacyWriteGuard
    {
        /// <summary>
        /// Checks, and where needed rewrites, the body of the current request for the endpoint the guard allowed.
        /// </summary>
        /// <param name="context">The current request; its body is left readable from the start for the forwarder.</param>
        /// <param name="target">The allowed call (endpoint, legacy diocese and login).</param>
        /// <returns>ResultArgs with Success when the call may be forwarded, otherwise the refusal to answer.</returns>
        Task<ResultArgs> CheckAsync(HttpContext context, LegacyForwardResult target);
    }
}
