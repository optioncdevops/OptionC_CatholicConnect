namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the top questions list of the AI FAQ page: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AIQuestionMessages
    {
        /// <summary>The statistic identifier is missing or not positive.</summary>
        public const string IdRequired = "Select the question.";

        /// <summary>The portal is not one of the portals of the knowledge catalog.</summary>
        public const string PortalInvalid = "Select a valid portal.";

        /// <summary>The language is not en or es.</summary>
        public const string LanguageInvalid = "Select a valid language.";

        /// <summary>The page route is not a path that starts with a slash, or is too long.</summary>
        public const string RoutePathInvalid = "The page route is not valid.";

        /// <summary>The question does not exist.</summary>
        public const string QuestionNotFound = "The question was not found.";

        /// <summary>A FAQ entry was already made from the question.</summary>
        public const string AlreadyPromoted = "A FAQ entry was already made from this question.";

        /// <summary>No sample of the question is kept any more.</summary>
        public const string NoSample = "No sample of this question is kept, so it cannot be made a FAQ entry. Add the entry by hand.";

        /// <summary>A FAQ entry for the question already exists.</summary>
        public const string FaqExists = "A FAQ entry for this question already exists for this portal, page and language.";

        /// <summary>The question is already a phrase of another entry.</summary>
        public const string PhraseInUse = "This question is already a phrase of another FAQ entry of this portal, page and language.";

        /// <summary>The dismiss wrote nothing because the question already was in that state.</summary>
        public const string NoChange = "The question is already in this state.";
    }

    /// <summary>
    /// Log templates written by the question services (the staff page and the chat). None of them carries question or answer text.
    /// </summary>
    public static class AIQuestionLogMessages
    {
        /// <summary>Reading the question list failed; the argument is the user.</summary>
        public const string GetQuestionsFailed = "Reading the AI top questions failed for user {UserId}.";

        /// <summary>Reading one question failed; the arguments are the question and the user.</summary>
        public const string GetQuestionFailed = "Reading AI question {QuestionId} failed for user {UserId}.";

        /// <summary>Making a FAQ entry from a question failed; the arguments are the question and the user.</summary>
        public const string PromoteFailed = "Making a FAQ entry from AI question {QuestionId} failed for user {UserId}.";

        /// <summary>Dismissing a question failed; the arguments are the question and the user.</summary>
        public const string DismissFailed = "Dismissing AI question {QuestionId} failed for user {UserId}.";

        /// <summary>The question statistic of a chat message was not recorded and the chat went on; the argument is the user.</summary>
        public const string StatNotRecorded = "The AI question statistic was not recorded for user {UserId}; the chat continues.";

        /// <summary>The name check that decides whether a question may be recorded failed (the list of organization names could not be read), so nothing is recorded (fail closed); the argument is the user.</summary>
        public const string SampleCheckFailed = "The AI question name check failed for user {UserId}; the question is not recorded.";
    }
}
