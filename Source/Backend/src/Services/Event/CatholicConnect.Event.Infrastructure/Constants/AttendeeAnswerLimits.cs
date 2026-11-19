namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the answers read for one page of the attendee list (script 134).
    /// </summary>
    public static class AttendeeAnswerLimits
    {
        /// <summary>The longest list of attendee ids the answers are read for: a page of at most 100 attendees, each id at most 10 digits and a comma (Event.usp_AttendeeAnswer_List @AttendeeIds varchar(1200)).</summary>
        public const int IdListMaxLength = 1200;
    }
}
