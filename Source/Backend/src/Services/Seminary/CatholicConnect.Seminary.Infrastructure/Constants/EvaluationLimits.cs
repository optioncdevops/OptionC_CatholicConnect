namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 6 (Evaluations; scripts 618 and 632). The lengths equal the columns of Seminary.EvaluationCycle, Seminary.Evaluation and
    /// Seminary.ReviewVote; the validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class EvaluationLimits
    {
        /// <summary>Maximum length of a cycle name.</summary>
        public const int CycleNameMaxLength = 150;

        /// <summary>Maximum length of the reason a self-evaluation is waived.</summary>
        public const int WaiveReasonMaxLength = 500;

        /// <summary>Maximum length of the note of a send back and of the conditions of Advance With Conditions.</summary>
        public const int NoteMaxLength = 1000;

        /// <summary>Maximum length of a vote comment.</summary>
        public const int CommentMaxLength = 2000;

        /// <summary>Maximum length of one narrative (strengths, areas for growth), an answer or the development goals.</summary>
        public const int NarrativeMaxLength = 8000;

        /// <summary>The most criteria answers one save may carry.</summary>
        public const int AnswersMaxCount = 200;

        /// <summary>The most seminarians a new cycle may pick one by one.</summary>
        public const int PickMaxCount = 500;

        /// <summary>The first evaluation status (1 Draft).</summary>
        public const int StatusFirst = 1;

        /// <summary>The last evaluation status (7 Acknowledged).</summary>
        public const int StatusLast = 7;

        /// <summary>Cycle type 1 Annual.</summary>
        public const int CycleAnnual = 1;

        /// <summary>Cycle type 2 Mid-Year.</summary>
        public const int CycleMidYear = 2;

        /// <summary>Scope 1: every Active seminarian.</summary>
        public const int ScopeAll = 1;

        /// <summary>Scope 2: the Active seminarians of a stage.</summary>
        public const int ScopeStage = 2;

        /// <summary>Scope 3: the Active seminarians of a year level.</summary>
        public const int ScopeYearLevel = 3;

        /// <summary>Scope 4: the picked seminarians.</summary>
        public const int ScopePick = 4;

        /// <summary>The first dimension (1 Human).</summary>
        public const int DimensionFirst = 1;

        /// <summary>The last dimension (4 Pastoral).</summary>
        public const int DimensionLast = 4;

        /// <summary>The first vote (1 Advance).</summary>
        public const int VoteFirst = 1;

        /// <summary>The last vote (4 Abstain).</summary>
        public const int VoteLast = 4;

        /// <summary>The first recommendation (1 Advance).</summary>
        public const int RecommendationFirst = 1;

        /// <summary>Recommendation 2 Advance With Conditions (needs the conditions).</summary>
        public const int RecommendationWithConditions = 2;

        /// <summary>The last recommendation (6 Withdrawal).</summary>
        public const int RecommendationLast = 6;

        /// <summary>The Result of a get that found and may show the evaluation.</summary>
        public const int ResultFound = 1;

        /// <summary>Procedure outcome: the caller is the seminarian's spiritual director and is excluded (audited).</summary>
        public const int ResultExcluded = -23;

        /// <summary>Procedure outcome: the action is not possible in the evaluation's (or cycle's) present state.</summary>
        public const int ResultWrongState = -24;

        /// <summary>Procedure outcome: the self-evaluation is still pending, so the draft cannot be submitted.</summary>
        public const int ResultSelfPending = -25;

        /// <summary>Procedure outcome: the caller submitted the draft and cannot sign it as Admin.</summary>
        public const int ResultAuthorCannotSign = -26;

        /// <summary>Procedure outcome: the release is blocked (consent form not signed, or the reading not recorded).</summary>
        public const int ResultReleaseBlocked = -27;

        /// <summary>Procedure outcome: the caller may not write the draft.</summary>
        public const int ResultNotWriter = -28;

        /// <summary>Procedure outcome: no Active seminarian matches the new cycle.</summary>
        public const int ResultNoSeminarians = -29;

        /// <summary>Procedure outcome: the caller is not a Formator or Faculty member, so cannot vote.</summary>
        public const int ResultNotVoter = -30;

        /// <summary>Procedure outcome: a template is not of the seminary or of the right kind.</summary>
        public const int ResultTemplateInvalid = -31;
    }
}
