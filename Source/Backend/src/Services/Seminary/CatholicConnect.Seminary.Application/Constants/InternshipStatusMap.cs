namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the outcome of an Internships action (the Result of Seminary.usp_Internship_Manage) to a status code and a user-facing message, so InternshipService stays short.
    /// </summary>
    public static class InternshipStatusMap
    {
        /// <summary>
        /// Describes the outcome of an Internships action: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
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
                SetupLimits.ResultDuplicate => (ErrorCodes.Conflict, SeminaryMessages.SiteNameExists),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                EvaluationLimits.ResultWrongState => (ErrorCodes.UnprocessableEntity, SeminaryMessages.PlacementWrongState),
                AcademicsLimits.ResultAdministrationRequired => (ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired),
                InternshipLimits.ResultNoOpenEvaluation => (ErrorCodes.UnprocessableEntity, SeminaryMessages.NoOpenEvaluation),
                InternshipLimits.ResultSupervisorRequired => (ErrorCodes.UnprocessableEntity, SeminaryMessages.SupervisorRequired),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }
    }
}
