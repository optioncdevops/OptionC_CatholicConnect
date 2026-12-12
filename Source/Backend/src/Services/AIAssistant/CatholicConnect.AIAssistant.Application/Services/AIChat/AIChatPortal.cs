namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Decides which portal (Diocese or Parish) a portal chat request belongs to, from the verified token only (portal isolation: nothing in the request can change it).
    /// </summary>
    public static class AIChatPortal
    {
        /// <summary>
        /// Gets the portal code of the signed-in user: "parish" when the token carries the parish portal claim and a parish id, "diocese" when it carries the diocese portal claim, a diocese id and no parish id.
        /// </summary>
        /// <param name="user">The user context built from the validated token.</param>
        /// <returns>The portal code, or null when the token does not belong to the Diocese or the Parish portal (no portal claim, as in an Event, Donor or staff token), has no diocese, or mixes the two (a parish id on a diocese claim, or no parish id on a parish claim).</returns>
        public static string? Resolve(UserContextData user)
        {
            ArgumentNullException.ThrowIfNull(user);
            if (user.UserId <= 0 || user.DioceseId <= 0)
            {
                return null;
            }

            return user.Portal switch
            {
                AIChatLimits.ParishPortal when user.ParishId > 0 => AIChatLimits.ParishPortal,
                AIChatLimits.DiocesePortal when user.ParishId <= 0 => AIChatLimits.DiocesePortal,
                _ => null
            };
        }

        /// <summary>
        /// Defense in depth: says whether the account the access check returned is the one of the signed-in portal: on the Parish portal the account of the token's parish, on the Diocese portal the account of the token's diocese with no parish.
        /// </summary>
        /// <param name="user">The user context built from the validated token.</param>
        /// <param name="access">The answer of usp_Access_Resolve.</param>
        /// <returns>True when the account belongs to the portal and organization of the token; false otherwise (the caller refuses).</returns>
        public static bool IsOwnAccount(UserContextData user, AIChatAccessResult access)
        {
            ArgumentNullException.ThrowIfNull(access);
            string? portal = Resolve(user);
            return portal is not null && access.AccountId is not null
                && (portal == AIChatLimits.ParishPortal ? access.AccountParishId == user.ParishId : access.AccountParishId.GetValueOrDefault() == 0 && access.AccountDioceseId == user.DioceseId);
        }

        /// <summary>
        /// Builds the access request for usp_Access_Resolve from the token: the parish id is sent only on the Parish portal, so a diocese user can only resolve the diocese account and a parish user only the account of the parish.
        /// </summary>
        /// <param name="user">The user context built from the validated token.</param>
        /// <param name="requestedModelId">The model the user picked, or null.</param>
        /// <returns>The access request, or null when <see cref="Resolve(UserContextData)"/> finds no portal (no database call is then made).</returns>
        public static AIAssistantDTO? BuildAccessRequest(UserContextData user, int? requestedModelId)
        {
            string? portal = Resolve(user);
            return portal is null
                ? null
                : new AIAssistantDTO { DioceseId = user.DioceseId, ParishId = portal == AIChatLimits.ParishPortal ? user.ParishId : null, UserId = user.UserId, RequestedModelId = requestedModelId };
        }
    }
}
