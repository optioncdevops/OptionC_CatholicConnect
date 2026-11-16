namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Maps the outcome of an activity write (the Result of Diocese.usp_Activity_Manage) to a status code and a user-facing message, so ActivityService stays short.
    /// </summary>
    public static class ActivityStatusMap
    {
        /// <summary>
        /// Describes the outcome of an add: a positive result is the new id (Created), anything else is a refusal.
        /// </summary>
        /// <param name="saved">The value the procedure returned.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeAdd(int saved)
        {
            return saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : Refusal((ActivitySaveStatus)saved);
        }

        /// <summary>
        /// Describes the outcome of an update: Done is success, anything else is a refusal.
        /// </summary>
        /// <param name="status">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeUpdate(ActivitySaveStatus status)
        {
            return status == ActivitySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : Refusal(status);
        }

        /// <summary>
        /// Describes the outcome of a delete: Done is success, anything else is a refusal.
        /// </summary>
        /// <param name="status">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeDelete(ActivitySaveStatus status)
        {
            return status == ActivitySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : Refusal(status);
        }

        /// <summary>
        /// Describes a refused add, update or delete.
        /// </summary>
        /// <param name="status">The refusal code of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Refusal(ActivitySaveStatus status)
        {
            return status switch
            {
                ActivitySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                ActivitySaveStatus.TitleExists => (ErrorCodes.Conflict, DioceseMessages.ActivityTitleExists),
                ActivitySaveStatus.OwnerInactive => (ErrorCodes.UnprocessableEntity, DioceseMessages.ActivityOwnerInactive),
                ActivitySaveStatus.StartedBeforeEstablished => (ErrorCodes.UnprocessableEntity, DioceseMessages.ActivityStartBeforeEstablished),
                ActivitySaveStatus.NoOrganizer => (ErrorCodes.UnprocessableEntity, DioceseMessages.ActivityNoOrganizer),
                ActivitySaveStatus.OrganizerInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.ActivityOrganizerInvalid),
                ActivitySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }
    }
}
