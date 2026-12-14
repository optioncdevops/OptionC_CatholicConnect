namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// Builds what the in-chat form needs from the action catalog: the form of an action (its fields as the form draws them) and the sentences for the values that cannot be used. The form holds no rule of its own: every
    /// rule is the one the catalog already applies to a change the assistant prepares (AIActionRouter.Canonicalize), so the form and the chat can never disagree.
    /// </summary>
    public static class AIActionForms
    {
        /// <summary>The separator between a field name and its problem in the lines of AIActionRouter.Canonicalize.</summary>
        private const string ProblemSeparator = ": ";

        /// <summary>The problem text of a required field that was left empty (the line of AIActionRouter.Canonicalize).</summary>
        private const string MissingProblem = "required, missing";

        /// <summary>The problem text of two dates in the wrong order, before the name of the earlier field.</summary>
        private const string DateOrderProblem = "may not be before ";

        /// <summary>
        /// Builds the form of an action: its fields in order, with the kind and limits the control needs.
        /// </summary>
        /// <param name="action">The action; it must have a form (<see cref="AIActionDefinition.HasForm"/>).</param>
        /// <returns>The form.</returns>
        public static AIActionFormResult BuildForm(AIActionDefinition action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return new AIActionFormResult
            {
                Code = action.Code,
                Title = action.Title,
                PageTitle = action.PageTitle,
                Fields = [.. action.Fields.Select(field => new AIActionFormFieldResult
                {
                    Name = field.Name,
                    Label = field.Label,
                    Type = (int)field.Type,
                    Required = field.Required,
                    MaxLength = field.MaxLength,
                    MultiLine = field.MultiLine,
                    PatternHint = field.PatternHint,
                    Min = field.Min,
                    Max = field.Max,
                    NotInFuture = field.NotInFuture,
                    Options = [.. field.Options.Select(option => option.Label)],
                    TrueLabel = field.TrueLabel,
                    FalseLabel = field.FalseLabel,
                    DefaultValue = field.DefaultValue
                })]
            };
        }

        /// <summary>
        /// Turns the problem lines of AIActionRouter.Canonicalize (written for the model, "field: text") into one sentence per field for the user.
        /// </summary>
        /// <param name="action">The action the values were checked against.</param>
        /// <param name="problems">The problem lines.</param>
        /// <returns>One error per problem: the field name and a sentence that starts with a capital letter and ends with a full stop.</returns>
        public static List<AIActionFieldErrorResult> BuildErrors(AIActionDefinition action, IEnumerable<string> problems)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentNullException.ThrowIfNull(problems);
            var errors = new List<AIActionFieldErrorResult>();
            foreach (string problem in problems)
            {
                int cut = problem.IndexOf(ProblemSeparator, StringComparison.Ordinal);
                string field = cut > 0 ? problem[..cut] : string.Empty;
                string text = cut > 0 ? problem[(cut + ProblemSeparator.Length)..] : problem;
                if (text == MissingProblem)
                {
                    text = AIActionMessages.FieldRequired;
                }
                else if (text.StartsWith(DateOrderProblem, StringComparison.Ordinal) && action.Fields.FirstOrDefault(item => item.Name == text[DateOrderProblem.Length..]) is { } earlier)
                {
                    text = $"{DateOrderProblem}{earlier.Label}";
                }

                string sentence = char.ToUpperInvariant(text[0]) + text[1..];
                errors.Add(new AIActionFieldErrorResult { Field = field, Message = sentence.EndsWith('.') ? sentence : sentence + "." });
            }

            return errors;
        }

        /// <summary>
        /// Writes the message that records a filled form in the conversation, in the language of the chat.
        /// </summary>
        /// <param name="action">The action the form belongs to.</param>
        /// <param name="language">The language: en or es.</param>
        /// <returns>The message, for example "I filled in the form: New Announcement.".</returns>
        public static string BuildFormText(AIActionDefinition action, string language)
        {
            ArgumentNullException.ThrowIfNull(action);
            return AIActionTexts.Get(AIActionText.FormFilled, language).Replace("{title}", action.Title, StringComparison.Ordinal);
        }
    }
}
