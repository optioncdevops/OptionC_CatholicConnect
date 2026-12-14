namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The check made at approval for an action that sends a whole record back (an add of members, an edit): is the record still exactly as the portal held it when the card was made? Pure helper over the portal client;
    /// it holds no state.
    /// </summary>
    public static class AIActionRecordCheck
    {
        /// <summary>
        /// Tells whether the record a composed change was made from is unchanged. Only an action whose payload holds the fingerprint (<see cref="AIActionPayload.HeldField"/>) is checked: the record is read again with the
        /// user's own token, from the fixed detail route of the catalog entry, and its fingerprint must equal the frozen one. Any difference, a failed read, a missing record means "changed": nothing is sent (an exception is caught by the approving service, which sends nothing),
        /// so a stale card can never overwrite, revert, reactivate or drop what somebody else did in between.
        /// </summary>
        /// <param name="portalApi">The client of the portal APIs (it uses the signed-in user's own token).</param>
        /// <param name="action">The catalog action.</param>
        /// <param name="stored">The frozen values of the card.</param>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>True when the record is unchanged, or when the action composes nothing from a record; false otherwise.</returns>
        public static async Task<bool> IsUnchangedAsync(IAIPortalApiClient portalApi, AIActionDefinition action, IReadOnlyDictionary<string, string?> stored, string portal)
        {
            ArgumentNullException.ThrowIfNull(portalApi);
            ArgumentNullException.ThrowIfNull(action);
            ArgumentNullException.ThrowIfNull(stored);
            string? route = action.Edit?.DetailRoute ?? action.Lookup?.DetailRoute;
            if (!action.Fields.Any(field => field.Name == AIActionPayload.HeldField) || route is null)
            {
                return true;
            }

            string frozen = stored.GetValueOrDefault(AIActionPayload.HeldField) ?? string.Empty;
            string id = stored.GetValueOrDefault(AIActionEdit.IdField) ?? string.Empty;
            if (frozen.Length == 0 || !int.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out int recordId) || recordId < 1)
            {
                return false;
            }

            string current;
            if (action.Edit is not null)
            {
                var detail = await portalApi.GetAsync<JsonObject>(portal, route, [new("id", id)]);
                if (!detail.Succeeded)
                {
                    return false;
                }

                current = AIActionPayload.FingerprintJson(detail.Value!);
            }
            else
            {
                var detail = await portalApi.GetAsync<AIPortalMinistry>(portal, route, [new("id", id)]);
                if (!detail.Succeeded || detail.Value!.Id != recordId)
                {
                    return false;
                }

                current = AIActionPayload.FingerprintRecord(detail.Value);
            }

            return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(current), Encoding.ASCII.GetBytes(frozen));
        }
    }
}
