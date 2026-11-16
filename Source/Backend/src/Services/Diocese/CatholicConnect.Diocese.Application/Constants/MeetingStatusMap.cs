namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// Maps the outcome of a meeting write (the Result of Diocese.usp_Meeting_Manage) to a status code and a user-facing message, so MeetingService stays short.
    /// </summary>
    public static class MeetingStatusMap
    {
        /// <summary>
        /// Describes the outcome of an add: a positive result is the new id (Created), anything else is a refusal.
        /// </summary>
        /// <param name="saved">The value the procedure returned.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeAdd(int saved)
        {
            return saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : Refusal((MeetingSaveStatus)saved);
        }

        /// <summary>
        /// Describes the outcome of an update: Done is success, anything else is a refusal.
        /// </summary>
        /// <param name="status">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeUpdate(MeetingSaveStatus status)
        {
            return status == MeetingSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : Refusal(status);
        }

        /// <summary>
        /// Describes the outcome of a delete: Done is success, anything else is a refusal.
        /// </summary>
        /// <param name="status">The outcome of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) DescribeDelete(MeetingSaveStatus status)
        {
            return status == MeetingSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : Refusal(status);
        }

        /// <summary>
        /// Describes a refused write (also the refusal of an attachment add or removal).
        /// </summary>
        /// <param name="status">The refusal code of the procedure.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) Refusal(MeetingSaveStatus status)
        {
            return status switch
            {
                MeetingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                MeetingSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.MeetingNameExists),
                MeetingSaveStatus.MinistryInactive => (ErrorCodes.UnprocessableEntity, DioceseMessages.MeetingMinistryInactive),
                MeetingSaveStatus.StartedBeforeEstablished => (ErrorCodes.UnprocessableEntity, DioceseMessages.MeetingStartBeforeEstablished),
                MeetingSaveStatus.EndNotAfterStart => (ErrorCodes.UnprocessableEntity, DioceseMessages.MeetingEndNotAfterStart),
                MeetingSaveStatus.ResponsibleInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.MeetingResponsibleInvalid),
                MeetingSaveStatus.DeadlineBeforeMeeting => (ErrorCodes.UnprocessableEntity, DioceseMessages.MeetingDeadlineBeforeMeeting),
                MeetingSaveStatus.AttachmentLimit => (ErrorCodes.UnprocessableEntity, DioceseMessages.MeetingAttachmentLimit),
                MeetingSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }
    }
}
