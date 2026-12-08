namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 4 (Seminarians; scripts 616, 617 and 630). The lengths equal the columns of Seminary.StatusChange and Seminary.MinorTransition;
    /// the validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class SeminarianLimits
    {
        /// <summary>Maximum length of the summary of a change and of a transition recommendation.</summary>
        public const int SummaryMaxLength = 1000;

        /// <summary>Maximum length of the name of a seminary outside the portal.</summary>
        public const int SeminaryNameMaxLength = 200;

        /// <summary>Maximum length of the reason a minor seminarian does not continue.</summary>
        public const int NotContinuedReasonMaxLength = 500;

        /// <summary>The first seminarian status (1 Active).</summary>
        public const int StatusFirst = 1;

        /// <summary>The last seminarian status (7 Closed).</summary>
        public const int StatusLast = 7;

        /// <summary>Change type 1 Leave Of Absence.</summary>
        public const int ChangeLeave = 1;

        /// <summary>Change type 2 Return From Leave.</summary>
        public const int ChangeReturn = 2;

        /// <summary>Change type 3 Withdrawal.</summary>
        public const int ChangeWithdrawal = 3;

        /// <summary>Change type 4 Dismissal.</summary>
        public const int ChangeDismissal = 4;

        /// <summary>Change type 5 Readmission.</summary>
        public const int ChangeReadmission = 5;

        /// <summary>Change type 6 Minor Seminary Transition.</summary>
        public const int ChangeTransition = 6;

        /// <summary>New path 2 College.</summary>
        public const int PathCollege = 2;

        /// <summary>New path 3 Pre-Theology.</summary>
        public const int PathPreTheology = 3;

        /// <summary>Access 0: the caller may not see the seminarian.</summary>
        public const int AccessNone = 0;

        /// <summary>Sort column of the list: name (the default).</summary>
        public const string SortByName = "Name";

        /// <summary>Sort column of the list: stage.</summary>
        public const string SortByStage = "Stage";

        /// <summary>Sort column of the list: status.</summary>
        public const string SortByStatus = "Status";

        /// <summary>Sort column of the list: entry date.</summary>
        public const string SortByEntryDate = "EntryDate";

        /// <summary>Procedure outcome: the change is not possible for the current status or stage.</summary>
        public const int ResultChangeNotPossible = -12;

        /// <summary>Procedure outcome: the date is before the start of the leave or stage, or the expected return is before the start of the leave.</summary>
        public const int ResultDateInvalid = -13;

        /// <summary>Procedure outcome: the reason is not offered for this change.</summary>
        public const int ResultReasonInvalid = -14;

        /// <summary>Procedure outcome: the caller is not an Admin with Formation Decisions.</summary>
        public const int ResultDecisionsRequired = -15;
    }
}
