namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// Reads the scope value of a report from the signed-in user's context. The value comes only from the claims of the validated token
    /// (UserContextData), never from the request: it is the tenant boundary of every report query.
    /// </summary>
    public static class ReportScopeResolver
    {
        /// <summary>
        /// Gets the identifier of the user's diocese, parish or organisation for a report scope.
        /// </summary>
        /// <param name="scope">The report's scope.</param>
        /// <param name="user">The signed-in user's context.</param>
        /// <remarks>
        /// A Diocese report needs a diocese-level token: the Parish and Event services write DioceseId into their tokens as well as ParishId, so a
        /// token with a ParishId never resolves a Diocese scope (a parish user must not read the whole diocese). The token carries no claim naming the
        /// portal that issued it, so a token without a ParishId is taken as diocese-level; settle that open item before a Diocese report goes live.
        /// </remarks>
        /// <returns>The DioceseId, ParishId or OrganizationId of the token; 0 when the token carries none (the report is then refused), when a Diocese
        /// report is asked with a parish-level token, or for an unknown scope.</returns>
        public static int GetScopeId(ReportScope scope, UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(user);
            return scope switch
            {
                ReportScope.Diocese => user.ParishId == 0 ? user.DioceseId : 0,
                ReportScope.Parish => user.ParishId,
                ReportScope.Organization => user.OrganizationId,
                _ => 0
            };
        }
    }
}
