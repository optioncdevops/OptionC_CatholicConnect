namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the outcome of an Evaluations action (the Result of Seminary.usp_Evaluation_Manage) to a status code and a user-facing message, so EvaluationService stays short.
    /// </summary>
    public static class EvaluationStatusMap
    {
        /// <summary>
        /// Describes the outcome of an Evaluations action: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
        /// </summary>
        /// <param name="outcome">The value the procedure returned.</param>
        /// <param name="successCode">The status code of a success (Created for a POST that adds rows, otherwise Success).</param>
        /// <param name="successMessage">The message of a success.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Describe(int outcome, int successCode, string successMessage)
        {
            return outcome switch
            {
                > 0 => (successCode, successMessage),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SeminarianLimits.ResultDecisionsRequired => (ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired),
                EvaluationLimits.ResultExcluded => (ErrorCodes.Forbidden, SeminaryMessages.EvaluationExcluded),
                EvaluationLimits.ResultWrongState => (ErrorCodes.UnprocessableEntity, SeminaryMessages.EvaluationWrongState),
                EvaluationLimits.ResultSelfPending => (ErrorCodes.UnprocessableEntity, SeminaryMessages.SelfEvaluationPending),
                EvaluationLimits.ResultAuthorCannotSign => (ErrorCodes.Forbidden, SeminaryMessages.AuthorCannotSign),
                EvaluationLimits.ResultReleaseBlocked => (ErrorCodes.UnprocessableEntity, SeminaryMessages.ReleaseBlocked),
                EvaluationLimits.ResultNotWriter => (ErrorCodes.Forbidden, SeminaryMessages.NotDraftWriter),
                EvaluationLimits.ResultNoSeminarians => (ErrorCodes.UnprocessableEntity, SeminaryMessages.NoSeminariansMatch),
                EvaluationLimits.ResultNotVoter => (ErrorCodes.Forbidden, SeminaryMessages.NotAVoter),
                EvaluationLimits.ResultTemplateInvalid => (ErrorCodes.UnprocessableEntity, SeminaryMessages.TemplateInvalid),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }
    }
}
