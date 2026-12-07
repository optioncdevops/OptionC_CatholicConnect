namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the outcome of a Seminarians action (the Result of Seminary.usp_Seminarian_Manage) to a status code and a user-facing message, so SeminarianService stays short.
    /// </summary>
    public static class SeminarianStatusMap
    {
        /// <summary>
        /// Describes the outcome of Change Status or of a paper download: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
        /// </summary>
        /// <param name="outcome">The value the procedure returned.</param>
        /// <param name="successCode">The status code of a success.</param>
        /// <param name="successMessage">The message of a success.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Describe(int outcome, int successCode, string successMessage)
        {
            return outcome switch
            {
                > 0 => (successCode, successMessage),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                AdmissionLimits.ResultConfidential => (ErrorCodes.Forbidden, SeminaryMessages.ConfidentialRightRequired),
                SeminarianLimits.ResultChangeNotPossible => (ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusChangeNotPossible),
                SeminarianLimits.ResultDateInvalid => (ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusDateInvalid),
                SeminarianLimits.ResultReasonInvalid => (ErrorCodes.UnprocessableEntity, SeminaryMessages.StatusReasonInvalid),
                SeminarianLimits.ResultDecisionsRequired => (ErrorCodes.Forbidden, SeminaryMessages.FormationDecisionsGroupRequired),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }
    }
}
