namespace CatholicConnect.Diocese.API.Security
{
    /// <summary>
    /// On an action that answers with a session and its token (SignIn, SwitchRole, ConsumeLoginTransfer, AuthenticateLaunch): when the app asked for the sign-in cookie
    /// (X-Auth-Mode: cookie) and the answer is a success, the token is put in the HttpOnly cookie (<see cref="AuthCookie.Issue"/>), removed from the answer, and the
    /// CSRF value of the session is returned in its place. A caller that does not ask (Swagger, test scripts) gets the token in the answer as before.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class IssueAuthCookieAttribute: ResultFilterAttribute
    {
        /// <summary>
        /// Moves the token of a successful sign-in answer into the cookie when the caller asked for it.
        /// </summary>
        /// <param name="context">The result about to be written.</param>
        public override void OnResultExecuting(ResultExecutingContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (AuthCookie.WantsCookie(context.HttpContext.Request) && context.Result is ObjectResult { Value: ResultArgs { StatusCode: ErrorCodes.Success, ResultData: CatholicConnect.Diocese.Infrastructure.Models.Output.Authentication.SignInResult session } } && session.Token.Length > 0)
            {
                var sameSite = AuthCookieExtension.CookieSameSite(context.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>());
                session.CsrfToken = AuthCookie.Issue(context.HttpContext.Response, session.Token, session.ExpiresAt, sameSite);
                session.Token = string.Empty;
            }

            base.OnResultExecuting(context);
        }
    }

    /// <summary>
    /// On Sign Out: removes the sign-in cookies from the browser, whatever the answer, so a cookie session ends even when its token has already expired.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ClearAuthCookieAttribute: ResultFilterAttribute
    {
        /// <summary>
        /// Deletes the two cookies of the session on the answer.
        /// </summary>
        /// <param name="context">The result about to be written.</param>
        public override void OnResultExecuting(ResultExecutingContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            AuthCookie.Clear(context.HttpContext.Response, AuthCookieExtension.CookieSameSite(context.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>()));
            base.OnResultExecuting(context);
        }
    }
}
