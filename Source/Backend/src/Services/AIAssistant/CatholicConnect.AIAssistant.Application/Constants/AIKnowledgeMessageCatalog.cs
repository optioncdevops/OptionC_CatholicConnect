namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// User-facing texts of the AI Knowledge page: the validation messages and the outcomes the service maps to a status code. Sentence case.
    /// </summary>
    public static class AIKnowledgeMessages
    {
        /// <summary>The version identifier is missing or not positive.</summary>
        public const string VersionRequired = "Select the version.";

        /// <summary>The portal code is empty.</summary>
        public const string PortalRequired = "Select the portal.";

        /// <summary>The portal code is not lower-case letters, digits and hyphens, or is too long.</summary>
        public const string PortalInvalid = "The portal is not valid.";

        /// <summary>The glossary list has neither a version nor a portal.</summary>
        public const string VersionOrPortalRequired = "Select a version or a portal.";

        /// <summary>The build label is longer than the column.</summary>
        public const string BuildLabelTooLong = "The build label is too long.";

        /// <summary>The page code is empty.</summary>
        public const string PageCodeRequired = "Select the page.";

        /// <summary>The page code or field code is longer than the column.</summary>
        public const string CodeTooLong = "The code is too long.";

        /// <summary>The field code is empty.</summary>
        public const string FieldCodeRequired = "Select the field.";

        /// <summary>The Spanish title is empty.</summary>
        public const string TitleEsRequired = "Enter the Spanish title.";

        /// <summary>The Spanish title is longer than the column.</summary>
        public const string TitleEsTooLong = "The Spanish title is too long.";

        /// <summary>A purpose text is longer than the column.</summary>
        public const string PurposeTooLong = "The purpose text is too long.";

        /// <summary>A text holds a control character (a line break or another non-printing character).</summary>
        public const string TextInvalidCharacters = "The text must not contain line breaks or other control characters.";

        /// <summary>The English term is empty.</summary>
        public const string TermEnRequired = "Enter the term in English.";

        /// <summary>The Spanish term is empty.</summary>
        public const string TermEsRequired = "Enter the term in Spanish.";

        /// <summary>A term is longer than the column.</summary>
        public const string TermTooLong = "The term is too long.";

        /// <summary>A meaning is longer than the column.</summary>
        public const string MeaningTooLong = "The meaning is too long.";

        /// <summary>The synonym list is longer than the column.</summary>
        public const string SynonymsTooLong = "The synonyms are too long.";

        /// <summary>The sensitivity is not 0 to 3.</summary>
        public const string SensitivityInvalid = "The sensitivity must be 0, 1, 2 or 3.";

        /// <summary>The status filter is not 1 to 4.</summary>
        public const string StatusInvalid = "Select a valid status.";

        /// <summary>The filter identifier is not positive.</summary>
        public const string FilterIdInvalid = "The filter is not valid.";

        /// <summary>The freshness kind filter is not 1 to 3.</summary>
        public const string KindInvalid = "Select a valid kind.";

        /// <summary>The version does not exist.</summary>
        public const string VersionNotFound = "The version was not found.";

        /// <summary>The page does not exist in the version.</summary>
        public const string PageNotFound = "The page was not found.";

        /// <summary>The field does not exist on the page.</summary>
        public const string FieldNotFound = "The field was not found.";

        /// <summary>The portal does not exist or is not active.</summary>
        public const string PortalNotFound = "The portal was not found or is not active.";

        /// <summary>The portal already has an open draft.</summary>
        public const string DraftExists = "This portal already has an open draft.";

        /// <summary>There is no published version to copy.</summary>
        public const string NothingToCopy = "There is no published version to copy. Create an empty draft instead.";

        /// <summary>The version is not a draft, so it cannot be published, discarded or edited.</summary>
        public const string NotADraft = "Only a draft can be changed.";

        /// <summary>The version is not a draft, so it cannot be published.</summary>
        public const string PublishNotADraft = "Only a draft can be published.";

        /// <summary>The draft has no page.</summary>
        public const string NothingToPublish = "The draft has no pages, so there is nothing to publish.";

        /// <summary>The draft has problems that the publish found.</summary>
        public const string PublishProblems = "The draft has problems that must be fixed before it can be published.";

        /// <summary>The draft is identical to the published version.</summary>
        public const string PublishIdentical = "The draft is identical to the published version, so there is nothing to publish.";

        /// <summary>A draft was published.</summary>
        public const string Published = "Published successfully.";

        /// <summary>A draft was discarded.</summary>
        public const string Discarded = "The draft was discarded.";

        /// <summary>The sensitivity of a field already has the value that was sent; nothing was written.</summary>
        public const string NoChange = "Nothing was changed.";
    }

    /// <summary>
    /// Log templates written by the knowledge service. None of them carries catalog text.
    /// </summary>
    public static class AIKnowledgeLogMessages
    {
        /// <summary>Reading the knowledge versions failed; the argument is the user.</summary>
        public const string GetVersionsFailed = "Reading the AI knowledge versions failed for user {UserId}.";

        /// <summary>Reading the pages of a knowledge version failed; the arguments are the version and the user.</summary>
        public const string GetPagesFailed = "Reading the pages of AI knowledge version {VersionId} failed for user {UserId}.";

        /// <summary>Reading one knowledge page failed; the arguments are the version and the user.</summary>
        public const string GetPageFailed = "Reading a page of AI knowledge version {VersionId} failed for user {UserId}.";

        /// <summary>Reading the diff of a knowledge version failed; the arguments are the version and the user.</summary>
        public const string GetDiffFailed = "Reading the diff of AI knowledge version {VersionId} failed for user {UserId}.";

        /// <summary>Reading the changed lines of a page failed; the arguments are the version and the user.</summary>
        public const string GetLinesFailed = "Reading the changed lines of a page of AI knowledge version {VersionId} failed for user {UserId}.";

        /// <summary>Reading the glossary failed; the argument is the user.</summary>
        public const string GetGlossaryFailed = "Reading the AI knowledge glossary failed for user {UserId}.";

        /// <summary>Reading the freshness summary failed; the argument is the user.</summary>
        public const string GetFreshnessFailed = "Reading the AI knowledge freshness summary failed for user {UserId}.";

        /// <summary>Reading the freshness list failed; the argument is the user.</summary>
        public const string GetFreshnessListFailed = "Reading the AI knowledge freshness list failed for user {UserId}.";

        /// <summary>Creating a draft failed; the argument is the user.</summary>
        public const string CreateDraftFailed = "Creating an AI knowledge draft failed for user {UserId}.";

        /// <summary>Saving a glossary term failed; the arguments are the version and the user.</summary>
        public const string SaveTermFailed = "Saving a glossary term of AI knowledge version {VersionId} failed for user {UserId}.";

        /// <summary>Publishing a version failed; the arguments are the version and the user.</summary>
        public const string PublishFailed = "Publishing AI knowledge version {VersionId} failed for user {UserId}.";

        /// <summary>Discarding a draft failed; the arguments are the version and the user.</summary>
        public const string DiscardFailed = "Discarding AI knowledge draft {VersionId} failed for user {UserId}.";

        /// <summary>Editing a page failed; the arguments are the version and the user.</summary>
        public const string UpdatePageFailed = "Editing a page of AI knowledge draft {VersionId} failed for user {UserId}.";

        /// <summary>Changing a field sensitivity failed; the arguments are the version and the user.</summary>
        public const string UpdateSensitivityFailed = "Changing a field sensitivity in AI knowledge draft {VersionId} failed for user {UserId}.";

        /// <summary>A draft was published; the arguments are the version, the portal version number and the user.</summary>
        public const string Published = "AI knowledge version {VersionId} (number {VersionNumber}) was published by user {UserId}.";
    }
}
