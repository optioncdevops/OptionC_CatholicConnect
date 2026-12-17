namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed values of the Events feature shared by the Diocese and Parish portals (dbo.ChurchEvent and its tables, script 161). The lengths equal the columns; the
    /// validators, the parameter sizes and the file checks all use them, and the frontend mirrors them. The values Events shares with News (title, short description, description,
    /// links, statuses, sources, file names and signatures, the image size, the date and time formats) are read from NewsLimits.
    /// </summary>
    public static class ChurchEventLimits
    {
        /// <summary>The longest schedule note (nvarchar(200)).</summary>
        public const int ScheduleNoteMaxLength = 200;

        /// <summary>The longest venue name (nvarchar(200)).</summary>
        public const int VenueNameMaxLength = 200;

        /// <summary>The longest address (nvarchar(500)).</summary>
        public const int AddressMaxLength = 500;

        /// <summary>The longest cost text (nvarchar(500)).</summary>
        public const int CostInfoMaxLength = 500;

        /// <summary>The longest contact name (nvarchar(150)).</summary>
        public const int ContactNameMaxLength = 150;

        /// <summary>The longest contact e-mail (nvarchar(256)).</summary>
        public const int ContactEmailMaxLength = 256;

        /// <summary>The longest contact phone (nvarchar(30)).</summary>
        public const int ContactPhoneMaxLength = 30;

        /// <summary>The most days an event lasts: EndDate is at most this many days after StartDate.</summary>
        public const int MaxEventDays = 31;

        /// <summary>The most years RecurrenceUntil is after StartDate.</summary>
        public const int MaxRecurrenceYears = 1;

        /// <summary>The most days between the first and the last day of a calendar request.</summary>
        public const int MaxCalendarDays = 62;

        /// <summary>The date format of the calendar request days (FromDate, ToDate) on the wire.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>The recurrence "none" (a one-off event).</summary>
        public const int RecurrenceNone = 0;

        /// <summary>The largest recurrence (2 monthly; 1 is weekly).</summary>
        public const int RecurrenceMonthly = 2;

        /// <summary>The list filter "all" of the When filter.</summary>
        public const int WhenAll = 0;

        /// <summary>The list filter "past", the largest of the When filter (1 is upcoming).</summary>
        public const int WhenPast = 2;

        /// <summary>The sort key of the start date (the default).</summary>
        public const string SortByStartDate = "startDate";

        /// <summary>The largest flyer, in bytes (10 MB).</summary>
        public const int MaxFlyerBytes = 10 * 1024 * 1024;

        /// <summary>The Events menu feature of the Diocese portal (Diocese.ModuleFeature 60, DioceseFeature.Events; script 161).</summary>
        public const int DioceseEventsFeatureId = 60;

        /// <summary>The Events menu feature of the Parish portal (Parish.ModuleFeature 115, ParishFeature.Events; script 161).</summary>
        public const int ParishEventsFeatureId = 115;
    }

    /// <summary>
    /// The kinds of the files of an event (dbo.ChurchEventFile.Kind). The values are stored and never change.
    /// </summary>
    public enum ChurchEventFileKind
    {
        /// <summary>A gallery image (PNG or JPEG, at most 5 MB, at most 20 per event).</summary>
        Image = 1,

        /// <summary>The flyer (PNG, JPEG or PDF, at most 10 MB, one per event: a new flyer replaces the previous one).</summary>
        Flyer = 2
    }

    /// <summary>
    /// The portal an Events request comes through, fixed by the calling controller (never taken from the token or the request): it selects the right check (the portal's
    /// usp_ModuleRight_GetAccess and Events feature) and the token must belong to it (a Diocese portal token has no parish, a Parish portal token has one).
    /// </summary>
    public enum ChurchEventPortal
    {
        /// <summary>The Diocese portal (Diocese API, ChurchEventController, feature 60).</summary>
        Diocese = 1,

        /// <summary>The Parish portal (Parish API, ChurchEventController, feature 115).</summary>
        Parish = 2
    }
}
