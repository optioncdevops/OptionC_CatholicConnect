namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// Pure helpers of the name lookups of an action (a category, a publication or an issuer the user names in words): they read the entries of the portal's own options answer and pick the one entry a name fits. Nothing is
    /// guessed: a name that fits no entry, or several, is never turned into an id.
    /// </summary>
    public static class AIActionNameLookups
    {
        /// <summary>
        /// Reads the entries (id and name) of one list property of a portal options answer. An entry with no usable id or name is skipped; the property is matched without regard to case.
        /// </summary>
        /// <param name="answer">The resultData of the options answer.</param>
        /// <param name="listProperty">The property that holds the list.</param>
        /// <returns>The entries; empty when the property is missing or is not a list.</returns>
        public static List<AIActionLookupItem> ReadItems(JsonObject answer, string listProperty)
        {
            ArgumentNullException.ThrowIfNull(answer);
            ArgumentNullException.ThrowIfNull(listProperty);
            var items = new List<AIActionLookupItem>();
            var list = answer.FirstOrDefault(pair => string.Equals(pair.Key, listProperty, StringComparison.OrdinalIgnoreCase)).Value as JsonArray;
            foreach (var node in list ?? [])
            {
                if (node is not JsonObject entry)
                {
                    continue;
                }

                var id = entry.FirstOrDefault(pair => string.Equals(pair.Key, "id", StringComparison.OrdinalIgnoreCase)).Value;
                var name = entry.FirstOrDefault(pair => string.Equals(pair.Key, "name", StringComparison.OrdinalIgnoreCase)).Value;
                if (id is JsonValue idValue && idValue.TryGetValue(out int number) && number > 0 && name is JsonValue nameValue && nameValue.TryGetValue(out string? text) && !string.IsNullOrWhiteSpace(text))
                {
                    items.Add(new AIActionLookupItem { Id = number, Name = AIActionMembers.NormalizeName(text) });
                }
            }

            return items;
        }

        /// <summary>
        /// Picks the one entry a typed name fits: the entry whose whole name equals it (ignoring case and spaces) when there is exactly one; with none equal, the one entry whose name starts with it, else the one entry whose name
        /// holds it. Several equal entries, or several in the last two steps, are no single match; so is none.
        /// </summary>
        /// <param name="typed">The name the model gave.</param>
        /// <param name="items">The entries of the portal's list.</param>
        /// <returns>The one entry, or null; with the names to offer the user (the entries that fit, else every entry, at most <see cref="AIActionRequestLimits.CandidateCount"/>) and whether several entries fit.</returns>
        public static (AIActionLookupItem? Match, List<string> Candidates, bool Several) Match(string typed, IReadOnlyList<AIActionLookupItem> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            string wanted = AIActionMembers.NormalizeName(typed);
            var exact = items.Where(item => string.Equals(item.Name, wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (exact.Count == 1)
            {
                return (exact[0], [], false);
            }

            var partial = exact.Count > 1 || wanted.Length == 0 ? [] : items.Where(item => item.Name.StartsWith(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (partial.Count == 0 && exact.Count == 0 && wanted.Length > 0)
            {
                partial = [.. items.Where(item => item.Name.Contains(wanted, StringComparison.OrdinalIgnoreCase))];
            }

            if (partial.Count == 1)
            {
                return (partial[0], [], false);
            }

            bool several = exact.Count > 1 || partial.Count > 1;
            var offered = exact.Count > 1 ? exact : partial.Count > 1 ? partial : items;
            return (null, [.. offered.Take(AIActionRequestLimits.CandidateCount).Select(item => AIDataToolText.Clean(item.Name, AIActionRequestLimits.MemberWordMaxLength))], several);
        }
    }
}
