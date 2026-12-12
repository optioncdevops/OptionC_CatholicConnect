namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The reasons the automatic FAQ job leaves a made entry as a Draft (the Reason of <see cref="AIFaqAutoLearnLogMessages.EntryLeftDraft"/>).
    /// </summary>
    public static class AIFaqAutoLearnReason
    {
        /// <summary>The entry was not found when it was read back, or it holds no answer.</summary>
        public const string NoAnswer = "no answer";

        /// <summary>The stored answer was refused by the safety screen when it was read back.</summary>
        public const string AnswerRefused = "answer refused";

        /// <summary>The status change wrote nothing: the status procedure answered with an outcome code.</summary>
        public const string NotActivated = "not activated";
    }

    /// <summary>
    /// Log templates written by the automatic FAQ job. They carry counts and identifiers only: never a question, an answer or any chat text.
    /// </summary>
    public static class AIFaqAutoLearnLogMessages
    {
        /// <summary>The job started; the argument is the number of minutes between two runs at that moment (the setting is read again before every wait).</summary>
        public const string Started = "The AI FAQ auto-learn job started; it runs every {IntervalMinutes} minutes while its setting is on.";

        /// <summary>A run finished with work to report; the arguments are the counts of the run.</summary>
        public const string RunFinished = "AI FAQ auto-learn examined {Examined} questions: {Promoted} promoted, {Activated} activated, {Refused} refused by the safety screen and dismissed, {Skipped} skipped, {Failed} failed.";

        /// <summary>A question was refused by the safety screen and hidden from the top questions list; the arguments are the question and the rule code.</summary>
        public const string QuestionRefused = "AI FAQ auto-learn refused question {QuestionId} by the safety rule {RuleCode}; it is hidden from the top questions list.";

        /// <summary>A question was not promoted because the procedure answered with an outcome code (another instance or a person made the entry first, or the question is covered); the arguments are the question and the code.</summary>
        public const string QuestionNotPromoted = "AI FAQ auto-learn did not promote question {QuestionId}; the procedure answered {Outcome}.";

        /// <summary>A Draft entry was made but left as a Draft (it has no answer, the answer was refused when read back, or the status change wrote nothing); the arguments are the entry and the reason code.</summary>
        public const string EntryLeftDraft = "AI FAQ auto-learn left FAQ entry {FaqId} as a Draft ({Reason}).";

        /// <summary>One question failed and the batch went on; the argument is the question.</summary>
        public const string QuestionFailed = "AI FAQ auto-learn failed on question {QuestionId}; the batch goes on and the question is tried again at the next run.";

        /// <summary>The whole run failed (the candidates could not be read); the next run tries again.</summary>
        public const string RunFailed = "AI FAQ auto-learn failed; it runs again at the next scheduled time.";
    }
}
