namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the codes of Milestones (the Result of Seminary.usp_Milestone_Manage and the CheckType of a canonical check) to status codes and user-facing texts, so MilestoneService stays short.
    /// </summary>
    public static class MilestoneStatusMap
    {
        /// <summary>The canon of the age checks and the interval after the Diaconate.</summary>
        public const string CanonAge = "Canon 1031";

        /// <summary>The canon of Candidacy.</summary>
        public const string CanonCandidacy = "Canon 1034";

        /// <summary>The canon of the ministries and their interval.</summary>
        public const string CanonMinistries = "Canon 1035";

        /// <summary>The canon of the declaration of freedom.</summary>
        public const string CanonFreedom = "Canon 1036";

        /// <summary>The canon of celibacy and perpetual vows.</summary>
        public const string CanonCelibacy = "Canon 1037";

        /// <summary>The canon of the retreat.</summary>
        public const string CanonRetreat = "Canon 1039";

        /// <summary>The canon of the certificates.</summary>
        public const string CanonCertificates = "Canon 1050";

        /// <summary>The canon of the scrutiny.</summary>
        public const string CanonScrutiny = "Canon 1051";

        /// <summary>
        /// Describes the outcome of a Milestones action: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
        /// </summary>
        /// <param name="outcome">The value the procedure returned.</param>
        /// <param name="successCode">The status code of a success (Created for a POST that adds a row, otherwise Success).</param>
        /// <param name="successMessage">The message of a success.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Describe(int outcome, int successCode, string successMessage)
        {
            return outcome switch
            {
                > 0 => (successCode, successMessage),
                SetupLimits.ResultDuplicate => (ErrorCodes.Conflict, SeminaryMessages.PetitionExists),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SeminarianLimits.ResultDecisionsRequired => (ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired),
                EvaluationLimits.ResultExcluded => (ErrorCodes.Forbidden, SeminaryMessages.VoteExcluded),
                EvaluationLimits.ResultWrongState => (ErrorCodes.UnprocessableEntity, SeminaryMessages.PetitionWrongState),
                EvaluationLimits.ResultNotVoter => (ErrorCodes.Forbidden, SeminaryMessages.NotAVoter),
                MilestoneLimits.ResultChecksFailed => (ErrorCodes.UnprocessableEntity, SeminaryMessages.ChecksFailed),
                MilestoneLimits.ResultDimissorialRequired => (ErrorCodes.UnprocessableEntity, SeminaryMessages.DimissorialRequired),
                MilestoneLimits.ResultBishopRequired => (ErrorCodes.UnprocessableEntity, SeminaryMessages.BishopRequired),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }

        /// <summary>
        /// Gives the label and the canon of a canonical check.
        /// </summary>
        /// <param name="checkType">The CheckType of the check (1 to 15).</param>
        /// <returns>The label and the canon (empty when none applies).</returns>
        public static (string Label, string Canon) Check(int checkType)
        {
            return checkType switch
            {
                MilestoneLimits.CheckAdmitted => (SeminaryMessages.CheckAdmittedLabel, CanonCandidacy),
                MilestoneLimits.CheckCandidacy => (SeminaryMessages.CheckCandidacyLabel, CanonCandidacy),
                MilestoneLimits.CheckLector => (SeminaryMessages.CheckLectorLabel, CanonMinistries),
                MilestoneLimits.CheckMinistries => (SeminaryMessages.CheckMinistriesLabel, CanonMinistries),
                MilestoneLimits.CheckAcolyteInterval => (SeminaryMessages.CheckAcolyteIntervalLabel, CanonMinistries),
                MilestoneLimits.CheckAge23 => (SeminaryMessages.CheckAge23Label, CanonAge),
                MilestoneLimits.CheckVows => (SeminaryMessages.CheckVowsLabel, CanonCelibacy),
                MilestoneLimits.CheckCelibacy => (SeminaryMessages.CheckCelibacyLabel, CanonCelibacy),
                MilestoneLimits.CheckAge25 => (SeminaryMessages.CheckAge25Label, CanonAge),
                MilestoneLimits.CheckDiaconateInterval => (SeminaryMessages.CheckDiaconateIntervalLabel, CanonAge),
                MilestoneLimits.CheckFreedom => (SeminaryMessages.CheckFreedomLabel, CanonFreedom),
                MilestoneLimits.CheckRetreat => (SeminaryMessages.CheckRetreatLabel, CanonRetreat),
                MilestoneLimits.CheckScrutiny => (SeminaryMessages.CheckScrutinyLabel, CanonScrutiny),
                MilestoneLimits.CheckCertificates => (SeminaryMessages.CheckCertificatesLabel, CanonCertificates),
                _ => (SeminaryMessages.CheckLetterLabel, string.Empty),
            };
        }
    }
}
