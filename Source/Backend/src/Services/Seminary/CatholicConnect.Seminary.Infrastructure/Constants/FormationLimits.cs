namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 5 (Formation; scripts 617 and 631). The lengths equal the columns of Seminary.StageRecord, Seminary.SpiritualDirector and
    /// Seminary.StatusChange; the validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class FormationLimits
    {
        /// <summary>Maximum length of the note of a proposal (StageRecord.Notes).</summary>
        public const int NoteMaxLength = 1000;

        /// <summary>Maximum length of a reason: a rejected proposal, an out-of-order stage change (StageRecord.Reason).</summary>
        public const int ReasonMaxLength = 500;

        /// <summary>Maximum length of a name: the spiritual director, who gave the sponsor's approval.</summary>
        public const int NameMaxLength = 150;

        /// <summary>The most seminarians one Formator assignment or one year level save may change.</summary>
        public const int BatchMaxCount = 100;

        /// <summary>ProposeBlock 0: the caller can propose the next stage.</summary>
        public const int BlockNone = 0;

        /// <summary>ProposeBlock 1: only his Formator or an Admin proposes.</summary>
        public const int BlockNotHisFormator = 1;

        /// <summary>ProposeBlock 2: he is on leave.</summary>
        public const int BlockOnLeave = 2;

        /// <summary>ProposeBlock 3: Vocational Synthesis (priestly ordination closes it).</summary>
        public const int BlockLastStage = 3;

        /// <summary>ProposeBlock 4: the Minor Seminary Pathway (it ends with a transition) or no stage.</summary>
        public const int BlockMinorPathway = 4;

        /// <summary>ProposeBlock 5: a proposal is pending.</summary>
        public const int BlockPending = 5;

        /// <summary>ProposeBlock 6: no released evaluation recommends Advance.</summary>
        public const int BlockNoEvaluation = 6;

        /// <summary>CheckType 1: a released evaluation recommends Advance.</summary>
        public const int CheckEvaluation = 1;

        /// <summary>CheckType 2: the philosophy credit hours.</summary>
        public const int CheckPhilosophy = 2;

        /// <summary>CheckType 3: the undergraduate theology credit hours.</summary>
        public const int CheckTheology = 3;

        /// <summary>CheckType 4: the Diaconate ordination is recorded.</summary>
        public const int CheckDiaconate = 4;

        /// <summary>Sort column of the grid: name (the default).</summary>
        public const string SortByName = "Name";

        /// <summary>Sort column of the grid: stage.</summary>
        public const string SortByStage = "Stage";

        /// <summary>Sort column of the grid: year level.</summary>
        public const string SortByYearLevel = "YearLevel";

        /// <summary>Sort column of the grid: Formator.</summary>
        public const string SortByFormator = "Formator";

        /// <summary>Sort column of the grid: time in stage.</summary>
        public const string SortByTimeInStage = "TimeInStage";

        /// <summary>Sort column of the proposals: the day proposed (the default).</summary>
        public const string SortByProposedAt = "ProposedAt";

        /// <summary>Sort column of the proposals: the effective date.</summary>
        public const string SortByEffectiveDate = "EffectiveDate";

        /// <summary>Procedure outcome: the seminarian is not his Formator's or an Admin's to propose for.</summary>
        public const int ResultNotHisFormator = -16;

        /// <summary>Procedure outcome: a proposal or stage change is not possible now (not Active, no next stage, not the next stage, one is pending, the same stage).</summary>
        public const int ResultMoveNotPossible = -17;

        /// <summary>Procedure outcome: a check of the move is not met.</summary>
        public const int ResultCheckNotMet = -18;

        /// <summary>Procedure outcome: a year level is not of the stage.</summary>
        public const int ResultYearLevelInvalid = -19;

        /// <summary>Procedure outcome: the staff member is not an active Formator.</summary>
        public const int ResultNotAFormator = -20;

        /// <summary>Procedure outcome: the caller is not an Admin.</summary>
        public const int ResultAdminRequired = -21;

        /// <summary>Procedure outcome: the same staff member would be both the Formator and the spiritual director of a seminarian.</summary>
        public const int ResultDirectorConflict = -22;
    }
}
