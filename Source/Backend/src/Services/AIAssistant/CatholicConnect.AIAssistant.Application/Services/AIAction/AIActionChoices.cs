namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The choice the assistant offers with a message (a question and two to four options): how it is written for storage with the message and read back, and the text that is screened. A stored choice is read back defensively:
    /// anything that is no longer a valid choice (limits, count, more than one recommended) reads as no choice. Pure functions, no state.
    /// </summary>
    public static class AIActionChoices
    {
        /// <summary>How a choice is written and read: camel case names, names matched ignoring case when reading.</summary>
        public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true, MaxDepth = AIActionRouter.MaxJsonDepth };

        /// <summary>
        /// Writes a choice as the JSON text stored with the assistant message.
        /// </summary>
        /// <param name="choices">The choice.</param>
        /// <returns>The JSON text.</returns>
        public static string Serialize(AIChoiceSetResult choices)
        {
            ArgumentNullException.ThrowIfNull(choices);
            return JsonSerializer.Serialize(choices, JsonOptions);
        }

        /// <summary>
        /// Reads a stored choice back.
        /// </summary>
        /// <param name="json">The stored JSON text, or null.</param>
        /// <returns>The choice; null when there is none or the text is no longer a valid choice.</returns>
        public static AIChoiceSetResult? Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                var choices = JsonSerializer.Deserialize<AIChoiceSetResult>(json, JsonOptions);
                return choices is not null && IsValid(choices, AIActionRequestLimits.StoredMinOptions) ? choices : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Tells whether a choice keeps the limits of a choice: a question of at most 200 characters, two to four options with a label of at most 80 and a description of at most 160 characters, at most one recommended.
        /// </summary>
        /// <param name="choices">The choice.</param>
        /// <param name="minOptions">The fewest options allowed: two for a choice the model writes, one for a stored choice read back.</param>
        /// <returns>True when the choice is valid.</returns>
        public static bool IsValid(AIChoiceSetResult choices, int minOptions = AIActionRequestLimits.AskMinOptions)
        {
            ArgumentNullException.ThrowIfNull(choices);
            return !string.IsNullOrWhiteSpace(choices.Question) && choices.Question.Length <= AIActionRequestLimits.AskQuestionMaxLength
                && choices.Options is { Count: var count } && count >= minOptions && count <= AIActionRequestLimits.AskMaxOptions
                && choices.Options.All(option => option is not null && !string.IsNullOrWhiteSpace(option.Label) && option.Label.Length <= AIActionRequestLimits.AskLabelMaxLength && option.Description is { } description && description.Length <= AIActionRequestLimits.AskDescriptionMaxLength)
                && choices.Options.Count(option => option.Recommended) <= 1;
        }

        /// <summary>
        /// Builds the text of a choice that is screened for secrets, identification numbers and other organizations' names: the question, then each label and description.
        /// </summary>
        /// <param name="choices">The choice.</param>
        /// <returns>The text to screen.</returns>
        public static string BuildScreenText(AIChoiceSetResult choices)
        {
            ArgumentNullException.ThrowIfNull(choices);
            return string.Join('\n', new[] { choices.Question }.Concat(choices.Options.SelectMany(option => new[] { option.Label, option.Description })).Where(text => !string.IsNullOrWhiteSpace(text)));
        }
    }
}
