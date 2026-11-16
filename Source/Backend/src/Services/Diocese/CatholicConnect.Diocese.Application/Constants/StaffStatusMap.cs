namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Maps the result codes of Diocese.usp_Staff_Manage (StaffSaveStatus) to the HTTP status and the catalog message of the answer, so the add, update and delete of a staff member say the
    /// same thing for the same code.
    /// </summary>
    public static class StaffStatusMap
    {
        /// <summary>
        /// Describes one result code of a save or delete.
        /// </summary>
        /// <param name="status">The result code of the procedure.</param>
        /// <param name="doneMessage">The message of a successful outcome ("Updated Successfully." or "Deleted Successfully.").</param>
        /// <returns>The status code and the status message of the answer.</returns>
        public static (int StatusCode, string StatusMessage) Describe(StaffSaveStatus status, string doneMessage)
        {
            return status switch
            {
                StaffSaveStatus.Done => (ErrorCodes.Success, doneMessage),
                StaffSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                StaffSaveStatus.LoginEmailExists => (ErrorCodes.Conflict, DioceseMessages.StaffLoginEmailExists),
                StaffSaveStatus.CodeExists => (ErrorCodes.Conflict, DioceseMessages.StaffCodeExists),
                StaffSaveStatus.ContactEmailExists => (ErrorCodes.Conflict, DioceseMessages.StaffContactEmailExists),
                StaffSaveStatus.OwnAccount => (ErrorCodes.Conflict, DioceseMessages.StaffOwnAccount),
                StaffSaveStatus.PasswordNeeded => (ErrorCodes.UnprocessableEntity, DioceseMessages.StaffPasswordNeeded),
                StaffSaveStatus.LoginMissing => (ErrorCodes.UnprocessableEntity, DioceseMessages.StaffLoginMissing),
                StaffSaveStatus.StateCountryMismatch => (ErrorCodes.UnprocessableEntity, DioceseMessages.StaffStateCountryMismatch),
                StaffSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.StaffRoleInvalid),
                StaffSaveStatus.ParishInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.StaffParishInvalid),
                StaffSaveStatus.CodeRequired => (ErrorCodes.UnprocessableEntity, DioceseMessages.StaffCodeRequired),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }
    }
}
