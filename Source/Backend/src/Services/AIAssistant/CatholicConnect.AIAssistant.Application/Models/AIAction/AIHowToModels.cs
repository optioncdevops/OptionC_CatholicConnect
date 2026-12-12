namespace CatholicConnect.AIAssistant.Application.Models.AIAction
{
    /// <summary>
    /// What a how-to question asks to do on a page.
    /// </summary>
    public enum AIHowToKind
    {
        /// <summary>Add a new record (a create action of the catalog).</summary>
        Add = 1,

        /// <summary>Change an existing record (an edit action of the catalog).</summary>
        Edit = 2
    }

    /// <summary>
    /// The catalog action a how-to question is about: exactly one action of one page (feature), and what it asks to do.
    /// </summary>
    public sealed class AIHowToTarget
    {
        /// <summary>Gets the action whose page and fields the steps describe.</summary>
        public required AIActionDefinition Action { get; init; }

        /// <summary>Gets what the question asks: add a record or change one.</summary>
        public required AIHowToKind Kind { get; init; }

        /// <summary>Gets the nouns of the action the message holds, in the order of the catalog (the words the user used for the record).</summary>
        public required IReadOnlyList<string> MatchedNouns { get; init; }
    }

    /// <summary>
    /// What the chat answers to a how-to question, with no model call: the steps, the choice that fills the form in the chat (when it can) and the card of the list page.
    /// </summary>
    public sealed class AIHowToReply
    {
        /// <summary>Gets the steps, in the language of the chat (sentence case, names of menus and buttons in bold).</summary>
        public required string Text { get; init; }

        /// <summary>Gets the choice that opens the in-chat form, or null when the action has no form or the form is not available.</summary>
        public AIChoiceSetResult? Choices { get; init; }

        /// <summary>Gets the navigation card: the list page of the action, with no add button.</summary>
        public required AINavigationCardResult Navigation { get; init; }
    }
}
