namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// Makes the earlier messages of a conversation cheaper to send to the model, with no extra model call (a summary written by the model would itself cost tokens). Pure function, no state.
    /// The rules, in this order:
    /// 1. A refusal is never sent. An assistant message that is one of the standard refusal texts (a safety rule of the engine replaced the answer, <see cref="AIChatTexts.IsRefusalText"/>) is dropped
    ///    together with the user message that caused it, so the model is not primed by a refused exchange and no token is spent on it.
    /// 2. Blank messages are dropped; the turns must start with a user turn and alternate (a repeated role keeps the later message), because the provider requires it and the old code skipped to the
    ///    first user turn; a last user message with no answer is dropped, because the new user message follows it.
    /// 3. The newest exchange (the last user message and the last answer) is sent in full.
    /// 4. Every older message is clipped to <c>olderMessageChars</c> characters at a word boundary, with a mark (<see cref="ConversionHelper.ToClippedText"/>).
    /// 5. The whole history is held to <c>maxChars</c> characters by dropping the OLDEST messages first (a dropped user message takes its answer with it, so the history still starts with a user turn).
    ///    The newest exchange is never dropped or clipped, so it alone may exceed the budget.
    /// </summary>
    public static class AIChatHistoryCompactor
    {
        /// <summary>
        /// Compacts the history of a conversation.
        /// </summary>
        /// <param name="history">The stored messages, oldest first (role 1 user, 2 assistant).</param>
        /// <param name="olderMessageChars">The longest an older message may be, in characters.</param>
        /// <param name="maxChars">The most characters the whole history may have (the newest exchange excepted).</param>
        /// <returns>The turns to send before the new user message: empty, or starting with a user turn, alternating and ending with an assistant turn.</returns>
        public static List<AIChatTurn> Compact(IReadOnlyList<AIChatTurn> history, int olderMessageChars, int maxChars)
        {
            ArgumentNullException.ThrowIfNull(history);
            var kept = new List<AIChatTurn>();
            foreach (var turn in history)
            {
                if (string.IsNullOrWhiteSpace(turn.Text))
                {
                    continue;
                }

                bool isUser = turn.Role == AIChatLimits.UserRole;
                if (!isUser && AIChatTexts.IsRefusalText(turn.Text))
                {
                    if (kept.Count > 0 && kept[^1].Role == AIChatLimits.UserRole)
                    {
                        kept.RemoveAt(kept.Count - 1);
                    }

                    continue;
                }

                if (kept.Count == 0 && !isUser)
                {
                    continue;
                }

                var current = new AIChatTurn { Role = isUser ? AIChatLimits.UserRole : AIChatLimits.AssistantRole, Text = turn.Text.Trim() };
                if (kept.Count > 0 && kept[^1].Role == current.Role)
                {
                    kept[^1] = current;
                }
                else
                {
                    kept.Add(current);
                }
            }

            if (kept.Count > 0 && kept[^1].Role == AIChatLimits.UserRole)
            {
                kept.RemoveAt(kept.Count - 1);
            }

            int newestStart = Math.Max(kept.Count - 2, 0);
            var older = kept.Take(newestStart).Select(turn => new AIChatTurn { Role = turn.Role, Text = ConversionHelper.ToClippedText(turn.Text, olderMessageChars) }).ToList();
            var newest = kept.Skip(newestStart).ToList();
            int total = older.Sum(turn => turn.Text.Length) + newest.Sum(turn => turn.Text.Length);
            while (total > maxChars && older.Count > 0)
            {
                total -= older[0].Text.Length;
                older.RemoveAt(0);
            }

            while (older.Count > 0 && older[0].Role != AIChatLimits.UserRole)
            {
                older.RemoveAt(0);
            }

            return [.. older, .. newest];
        }
    }
}
