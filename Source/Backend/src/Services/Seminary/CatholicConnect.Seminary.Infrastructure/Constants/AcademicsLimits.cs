namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 7 (Academics; scripts 619 and 633). The lengths equal the columns of Seminary.Course, Seminary.CourseEnrollment and
    /// Seminary.TranscriptRelease; the validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class AcademicsLimits
    {
        /// <summary>Maximum length of a course code.</summary>
        public const int CourseCodeMaxLength = 20;

        /// <summary>Maximum length of a course title.</summary>
        public const int CourseTitleMaxLength = 200;

        /// <summary>The most credit hours a course may carry (decimal(4,1)).</summary>
        public const double CreditHoursMax = 99.9;

        /// <summary>Maximum length of a grade comment.</summary>
        public const int GradeCommentMaxLength = 500;

        /// <summary>Maximum length of the note of a transcript release.</summary>
        public const int ReleaseNoteMaxLength = 500;

        /// <summary>The most seminarians one enrollment or one grade save may carry.</summary>
        public const int BatchMaxCount = 500;

        /// <summary>The first term (1 Fall).</summary>
        public const int TermFirst = 1;

        /// <summary>The last term (4 Summer).</summary>
        public const int TermLast = 4;

        /// <summary>Grading mode 1 Grade Scale.</summary>
        public const int GradingScale = 1;

        /// <summary>Grading mode 2 Pass/Fail.</summary>
        public const int GradingPassFail = 2;

        /// <summary>The first Pass/Fail value (1 Pass).</summary>
        public const int PassFailFirst = 1;

        /// <summary>The last Pass/Fail value (2 Fail).</summary>
        public const int PassFailLast = 2;

        /// <summary>The first special grade (1 Incomplete).</summary>
        public const int SpecialGradeFirst = 1;

        /// <summary>The last special grade (2 Withdrawn).</summary>
        public const int SpecialGradeLast = 2;

        /// <summary>The Result of a get that found and may show the record.</summary>
        public const int ResultFound = 1;

        /// <summary>Procedure outcome: the caller is not an Admin with the Administration group.</summary>
        public const int ResultAdministrationRequired = -32;

        /// <summary>Procedure outcome: the semester is locked.</summary>
        public const int ResultLocked = -33;

        /// <summary>Procedure outcome: grades are missing (a submit, or a lock without marking them Incomplete).</summary>
        public const int ResultGradesMissing = -35;

        /// <summary>Procedure outcome: a grade does not fit the course's grading mode or the seminary's scale.</summary>
        public const int ResultGradeInvalid = -36;

        /// <summary>Procedure outcome: the consent form is not signed, so the transcript cannot be released.</summary>
        public const int ResultConsentRequired = -37;

        /// <summary>Procedure outcome: the course is not the caller's (Faculty see and grade only their own).</summary>
        public const int ResultNotYourCourse = -38;

        /// <summary>Procedure outcome: everyone chosen is already enrolled.</summary>
        public const int ResultAlreadyEnrolled = -39;
    }
}
