namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Maps the result codes of Diocese.usp_Person_Manage (PriestSaveStatus) to the HTTP status and the catalog message of the answer, so the add, update and delete of a
    /// pastor say the same thing for the same code.
    /// </summary>
    public static class PriestStatusMap
    {
        /// <summary>
        /// Describes one result code of a save or delete.
        /// </summary>
        /// <param name="status">The result code of the procedure.</param>
        /// <param name="doneMessage">The message of a successful outcome ("Updated Successfully." or "Deleted Successfully.").</param>
        /// <returns>The status code and the status message of the answer.</returns>
        public static (int StatusCode, string StatusMessage) Describe(PriestSaveStatus status, string doneMessage)
        {
            return status switch
            {
                PriestSaveStatus.Done => (ErrorCodes.Success, doneMessage),
                PriestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                PriestSaveStatus.LoginEmailExists => (ErrorCodes.Conflict, DioceseMessages.PriestLoginEmailExists),
                PriestSaveStatus.ContactEmailExists => (ErrorCodes.Conflict, DioceseMessages.PriestContactEmailExists),
                PriestSaveStatus.BishopExists => (ErrorCodes.Conflict, DioceseMessages.PriestBishopExists),
                PriestSaveStatus.Referred => (ErrorCodes.Conflict, DioceseMessages.PriestReferred),
                PriestSaveStatus.PasswordNeeded => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestPasswordNeeded),
                PriestSaveStatus.EmailMissing => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestEmailMissing),
                PriestSaveStatus.FormationInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestFormationInvalid),
                PriestSaveStatus.EducationInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestEducationInvalid),
                PriestSaveStatus.StateCountryMismatch => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestStateCountryMismatch),
                PriestSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestParishInvalid),
                PriestSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.PriestRoleInvalid),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }
    }
}
