namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI FAQ page: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AIFaqMessages
    {
        /// <summary>The FAQ entry identifier is missing or not positive.</summary>
        public const string IdRequired = "Select the FAQ entry.";

        /// <summary>The portal is not one of the portals of the knowledge catalog.</summary>
        public const string PortalInvalid = "Select a valid portal.";

        /// <summary>The language is not en or es.</summary>
        public const string LanguageInvalid = "Select a valid language.";

        /// <summary>The page route is not a path that starts with a slash, or is too long.</summary>
        public const string RoutePathInvalid = "The page route is not valid.";

        /// <summary>The question is empty.</summary>
        public const string QuestionRequired = "Enter the question.";

        /// <summary>The question is longer than the column.</summary>
        public const string QuestionTooLong = "The question is too long.";

        /// <summary>The question or a phrase holds a control character (a line break or another non-printing character).</summary>
        public const string QuestionInvalidCharacters = "The question must not contain line breaks or other control characters.";

        /// <summary>The question or a phrase holds no letter or digit, so no word can be matched.</summary>
        public const string QuestionNoWords = "The question must contain at least one word.";

        /// <summary>The question or a phrase looks like it holds personal data (an e-mail address, a phone number or a long number).</summary>
        public const string QuestionPersonalData = "The question must not contain an e-mail address, a phone number or other personal data.";

        /// <summary>The answer is empty.</summary>
        public const string AnswerRequired = "Enter the answer.";

        /// <summary>The answer is longer than the column.</summary>
        public const string AnswerTooLong = "The answer is too long.";

        /// <summary>The answer holds a control character other than a line break or a tab.</summary>
        public const string AnswerInvalidCharacters = "The answer contains characters that are not allowed.";

        /// <summary>A phrase is longer than the column.</summary>
        public const string PhraseTooLong = "A phrase is too long.";

        /// <summary>More phrases than the entry may carry.</summary>
        public const string TooManyPhrases = "An entry may have at most 20 other phrases.";

        /// <summary>The status is not 1 to 4.</summary>
        public const string StatusInvalid = "Select a valid status.";

        /// <summary>The token estimate is negative or above the highest value.</summary>
        public const string EstimateInvalid = "The token estimate must be between 0 and 100000.";

        /// <summary>The FAQ entry does not exist.</summary>
        public const string FaqNotFound = "The FAQ entry was not found.";

        /// <summary>The same question exists in the portal, page and language.</summary>
        public const string QuestionExists = "A FAQ entry with this question already exists for this portal, page and language.";

        /// <summary>A phrase is already used by another entry of the portal, page and language.</summary>
        public const string PhraseInUse = "A phrase is already used by another FAQ entry of this portal, page and language.";

        /// <summary>The phrase set is empty, not valid or lacks the canonical question (the service builds it, so this is a safety net).</summary>
        public const string PhrasesInvalid = "The phrases are not valid.";

        /// <summary>An entry with no answer cannot be activated.</summary>
        public const string AnswerRequiredToActivate = "Enter an answer before activating the entry.";

        /// <summary>The answer holds personal data (an e-mail address, a phone number or a long number).</summary>
        public const string AnswerPersonalData = "The answer must not contain an e-mail address, a phone number or other personal data.";

        /// <summary>The answer breaks a safety rule of the chat; the argument {0} is the rule code. Use <see cref="AnswerRefusedFormat"/> or <see cref="ForScreen"/>.</summary>
        public const string AnswerRefused = "The answer was refused by the safety rule {0}. Please reword it.";

        /// <summary>The compiled format of <see cref="AnswerRefused"/>, parsed once.</summary>
        public static readonly CompositeFormat AnswerRefusedFormat = CompositeFormat.Parse(AnswerRefused);

        /// <summary>
        /// Returns the text a staff user sees when the screen refused an answer: the personal data text for the code PERSONAL_DATA, otherwise the safety rule text with the rule code.
        /// </summary>
        /// <param name="ruleCode">The rule the answer broke, or null.</param>
        /// <returns>A complete sentence for the user.</returns>
        public static string ForScreen(string? ruleCode)
        {
            return ruleCode == AIFaqMatcher.PersonalDataCode ? AnswerPersonalData : string.Format(CultureInfo.InvariantCulture, AnswerRefusedFormat, ruleCode ?? string.Empty);
        }

        /// <summary>The status change wrote nothing because the entry already has that status.</summary>
        public const string NoChange = "The entry already has this status.";
    }

    /// <summary>
    /// Log templates written by the FAQ services (the staff page and the chat). None of them carries question or answer text.
    /// </summary>
    public static class AIFaqLogMessages
    {
        /// <summary>Reading the FAQ list failed; the argument is the user.</summary>
        public const string GetFaqsFailed = "Reading the AI FAQ entries failed for user {UserId}.";

        /// <summary>Reading one FAQ entry failed; the arguments are the entry and the user.</summary>
        public const string GetFaqFailed = "Reading AI FAQ entry {FaqId} failed for user {UserId}.";

        /// <summary>Adding a FAQ entry failed; the argument is the user.</summary>
        public const string AddFaqFailed = "Adding an AI FAQ entry failed for user {UserId}.";

        /// <summary>Changing a FAQ entry failed; the arguments are the entry and the user.</summary>
        public const string UpdateFaqFailed = "Changing AI FAQ entry {FaqId} failed for user {UserId}.";

        /// <summary>Changing the status of a FAQ entry failed; the arguments are the entry and the user.</summary>
        public const string UpdateStatusFailed = "Changing the status of AI FAQ entry {FaqId} failed for user {UserId}.";

        /// <summary>The FAQ lookup failed in the chat and the chat went on with the model; the argument is the user.</summary>
        public const string LookupFailed = "The AI FAQ lookup failed for user {UserId}; the chat continues with the model.";

        /// <summary>A FAQ answer was found but not used because it broke a safety rule at answer time; the arguments are the entry, the rule code and the user.</summary>
        public const string AnswerRefusedAtServe = "AI FAQ entry {FaqId} was not used because it broke safety rule {RuleCode} (user {UserId}); the chat continues with the model.";

        /// <summary>A FAQ entry of another language was returned and refused; the arguments are the entry and the user.</summary>
        public const string LanguageMismatch = "AI FAQ entry {FaqId} was not used because its language differs from the chat language (user {UserId}).";

        /// <summary>The answer from the FAQ could not be recorded (hit counters and usage row); the arguments are the entry and the user.</summary>
        public const string HitNotRecorded = "The answer from AI FAQ entry {FaqId} was not recorded for user {UserId}.";

        /// <summary>A user reached the per-day limit of answers from the FAQ, so the question goes to the model path; the arguments are the user, the answers given today and the limit.</summary>
        public const string DailyFaqLimitReached = "User {UserId} reached the daily limit of AI FAQ answers ({Answers} today, limit {Limit}); the chat continues with the model.";
    }
}
