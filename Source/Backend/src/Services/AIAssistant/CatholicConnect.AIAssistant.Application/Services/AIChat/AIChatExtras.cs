namespace CatholicConnect.AIAssistant.Application.Services.AIChat
{
    /// <summary>
    /// The cards an assistant answer carries (figure cards and charts, the navigation card, the in-chat form) and its suggested follow-up questions, kept with the stored message, so a page refresh or a reopened conversation
    /// shows them again. The server built every card itself from what the user's rights allowed, and a conversation is only ever read by its own user; the JSON is never taken from the client. A row stored before the follow-ups
    /// existed has no "followUps" key and reads as none. Pure functions: no database, no clock.
    /// </summary>
    public static class AIChatExtras
    {
        /// <summary>The JSON keys of the stored object (each optional).</summary>
        private sealed class Stored
        {
            public List<AIVisualCardResult>? Visuals { get; set; }

            public AINavigationCardResult? Navigation { get; set; }

            public AIActionFormResult? Form { get; set; }

            public List<string>? FollowUps { get; set; }
        }

        /// <summary>
        /// Writes the cards and follow-ups of an answer as the JSON object stored with the message.
        /// </summary>
        /// <param name="visuals">The figure cards and charts; may be empty.</param>
        /// <param name="navigation">The navigation card, or null.</param>
        /// <param name="form">The in-chat form, or null.</param>
        /// <param name="followUps">The suggested follow-up questions, or null for none.</param>
        /// <returns>The JSON text; null when the answer carries no card and no follow-up.</returns>
        public static string? Serialize(IReadOnlyList<AIVisualCardResult> visuals, AINavigationCardResult? navigation, AIActionFormResult? form, IReadOnlyList<string>? followUps = null)
        {
            ArgumentNullException.ThrowIfNull(visuals);
            bool hasFollowUps = followUps is { Count: > 0 };
            if (visuals.Count == 0 && navigation is null && form is null && !hasFollowUps)
            {
                return null;
            }

            return JsonSerializer.Serialize(new Stored { Visuals = visuals.Count == 0 ? null : [.. visuals], Navigation = navigation, Form = form, FollowUps = hasFollowUps ? [.. followUps!] : null }, JsonSerializerOptions.Web);
        }

        /// <summary>
        /// Reads the stored JSON of a message into its cards and follow-ups. A text that cannot be read leaves the message without them (the conversation still opens).
        /// </summary>
        /// <param name="message">The stored message; its ExtrasJson is read and its Visuals, Navigation, Form and FollowUps are set.</param>
        public static void Apply(AIChatMessageResult message)
        {
            ArgumentNullException.ThrowIfNull(message);
            if (string.IsNullOrWhiteSpace(message.ExtrasJson) || message.Role != AIChatLimits.AssistantRole)
            {
                return;
            }

            try
            {
                var stored = JsonSerializer.Deserialize<Stored>(message.ExtrasJson, JsonSerializerOptions.Web);
                message.Visuals = stored?.Visuals ?? [];
                message.Navigation = stored?.Navigation;
                message.Form = stored?.Form;
                message.FollowUps = stored?.FollowUps ?? [];
            }
            catch (JsonException)
            {
                message.Visuals = [];
                message.Navigation = null;
                message.Form = null;
                message.FollowUps = [];
            }
        }
    }
}
