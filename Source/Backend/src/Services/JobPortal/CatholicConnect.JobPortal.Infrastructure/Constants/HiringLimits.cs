namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the hiring side (phase JP5, PHASE.md D5-16; scripts 719 to 722 and 724), shared by the validators, the controllers and the parameters the
    /// repositories pass to the procedures (the JP0b pattern), so SQL and the API check the same value.
    /// </summary>
    public static class HiringLimits
    {
        /// <summary>The longest note of the posting unit (plain text, after trimming).</summary>
        public const int NoteMaxLength = 1000;

        /// <summary>The most notes of one application.</summary>
        public const int NotesMax = 200;

        /// <summary>The longest message (plain text, after trimming).</summary>
        public const int MessageMaxLength = 2000;

        /// <summary>The largest JSON body of a note, message, status change or interview action, in bytes ([RequestSizeLimit], D5-8).</summary>
        public const int RequestMaxBytes = 16_384;

        /// <summary>The most messages of one sender on one application in the rate window.</summary>
        public const int MessagesPerApplicationMax = 10;

        /// <summary>The most messages of one sender account on all applications in the rate window.</summary>
        public const int MessagesPerAccountMax = 100;

        /// <summary>The rate window of the messages, in minutes.</summary>
        public const int MessageWindowMinutes = 60;

        /// <summary>The most messages a seeker may send in a row without a reply from the employer.</summary>
        public const int UnansweredMax = 3;

        /// <summary>How far ahead an interview must start at least, in minutes.</summary>
        public const int InterviewMinLeadMinutes = 60;

        /// <summary>How far ahead an interview may start at most, in days.</summary>
        public const int InterviewMaxAheadDays = 180;

        /// <summary>The shortest interview, in minutes.</summary>
        public const int DurationMin = 15;

        /// <summary>The longest interview, in minutes.</summary>
        public const int DurationMax = 480;

        /// <summary>The longest IANA time zone id.</summary>
        public const int TimeZoneMaxLength = 64;

        /// <summary>The longest place of an in-person or phone interview.</summary>
        public const int LocationMaxLength = 300;

        /// <summary>The longest meeting link of an online interview.</summary>
        public const int LinkMaxLength = 500;

        /// <summary>The longest note of an interview proposal or cancellation.</summary>
        public const int InterviewNoteMaxLength = 1000;

        /// <summary>The longest "times that suit me" note of the seeker.</summary>
        public const int AnswerNoteMaxLength = 500;

        /// <summary>The most interviews of one application.</summary>
        public const int InterviewsMax = 20;

        /// <summary>The most rows of one page of the hiring lists.</summary>
        public const int PageSizeMax = 50;

        /// <summary>The longest search text of the applicants list.</summary>
        public const int SearchMaxLength = 100;

        /// <summary>The applicants sort: applied newest first (the default).</summary>
        public const string SortNewest = "1";

        /// <summary>The applicants sort: applied oldest first.</summary>
        public const string SortOldest = "2";

        /// <summary>The applicants sort: name A to Z.</summary>
        public const string SortName = "3";

        /// <summary>The applicants sort: status, then newest.</summary>
        public const string SortStatus = "4";

        /// <summary>The sort values the applicants list accepts (the procedure's statements).</summary>
        public static readonly IReadOnlyCollection<string> SortValues = [SortNewest, SortOldest, SortName, SortStatus];

        /// <summary>The lowest status a poster may set (ApplicationStatus.Shortlisted).</summary>
        public const int NewStatusMin = (int)ApplicationStatus.Shortlisted;

        /// <summary>The highest status a poster may set (ApplicationStatus.NotSelected).</summary>
        public const int NewStatusMax = (int)ApplicationStatus.NotSelected;

        /// <summary>The meeting link scheme (https only).</summary>
        public const string HttpsPrefix = "https://";
    }
}
