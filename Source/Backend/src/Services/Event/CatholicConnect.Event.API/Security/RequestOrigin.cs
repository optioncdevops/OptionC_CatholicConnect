namespace CatholicConnect.Event.API.Security
{
    /// <summary>
    /// IRequestOrigin of the Event API: reads the Origin header of the current request. The value is client-sent and is never trusted on its own: the forgot-password service uses it only
    /// when it is on the Cors:AllowOrigin list (or a loopback address in Development).
    /// </summary>
    /// <param name="accessor">The accessor of the current HTTP request.</param>
    public sealed class RequestOrigin(IHttpContextAccessor accessor): IRequestOrigin
    {
        /// <summary>Gets the Origin header of the request, trimmed; empty when there is none.</summary>
        public string Origin => accessor.HttpContext?.Request.Headers.Origin.ToString().Trim() ?? string.Empty;
    }
}
