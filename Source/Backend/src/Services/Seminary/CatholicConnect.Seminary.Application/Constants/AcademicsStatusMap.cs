namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// Maps the outcome of an Academics action (the Result of Seminary.usp_Academics_Manage) to a status code and a user-facing message, so AcademicsService stays short. The duplicate
    /// outcome (-1) means a different thing per action, so its message is passed in.
    /// </summary>
    public static class AcademicsStatusMap
    {
        /// <summary>
        /// Describes the outcome of an Academics action: a positive result is the success given, a known negative code is its refusal, anything else is a failed save.
        /// </summary>
        /// <param name="outcome">The value the procedure returned.</param>
        /// <param name="success">The status code and message of a success.</param>
        /// <param name="duplicateMessage">The message of a duplicate (-1), or null when the action has none.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Describe(int outcome, (int StatusCode, string StatusMessage) success, string? duplicateMessage)
        {
            return outcome switch
            {
                > 0 => success,
                SetupLimits.ResultDuplicate when duplicateMessage is not null => (ErrorCodes.Conflict, duplicateMessage),
                AdmissionLimits.ResultNotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                FormationLimits.ResultAdminRequired => (ErrorCodes.Forbidden, SeminaryMessages.AdminRequired),
                AcademicsLimits.ResultAdministrationRequired => (ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired),
                AcademicsLimits.ResultLocked => (ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked),
                AcademicsLimits.ResultGradesMissing => (ErrorCodes.UnprocessableEntity, SeminaryMessages.GradesMissing),
                AcademicsLimits.ResultGradeInvalid => (ErrorCodes.UnprocessableEntity, SeminaryMessages.GradeInvalid),
                AcademicsLimits.ResultConsentRequired => (ErrorCodes.UnprocessableEntity, SeminaryMessages.TranscriptConsentRequired),
                AcademicsLimits.ResultNotYourCourse => (ErrorCodes.Forbidden, SeminaryMessages.NotYourCourse),
                AcademicsLimits.ResultAlreadyEnrolled => (ErrorCodes.Conflict, SeminaryMessages.AlreadyEnrolled),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
            };
        }
    }
}
