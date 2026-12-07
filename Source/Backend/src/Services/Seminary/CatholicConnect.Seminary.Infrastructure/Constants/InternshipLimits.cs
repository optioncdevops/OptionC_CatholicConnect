namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 8 (Internships; scripts 620 and 634). The lengths equal the columns of Seminary.Site, Seminary.Placement and
    /// Seminary.SupervisorEvaluation; the validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class InternshipLimits
    {
        /// <summary>Maximum length of a site name.</summary>
        public const int SiteNameMaxLength = 200;

        /// <summary>Maximum length of an address line.</summary>
        public const int AddressMaxLength = 200;

        /// <summary>Maximum length of a city.</summary>
        public const int CityMaxLength = 100;

        /// <summary>Maximum length of a zip code.</summary>
        public const int ZipCodeMaxLength = 20;

        /// <summary>Maximum length of a person's name (supervisor, who approved, who submitted).</summary>
        public const int PersonNameMaxLength = 150;

        /// <summary>Maximum length of an e-mail.</summary>
        public const int EmailMaxLength = 256;

        /// <summary>Maximum length of a phone.</summary>
        public const int PhoneMaxLength = 30;

        /// <summary>Maximum length of the learning goals, the overall comment of a supervisor evaluation.</summary>
        public const int LongTextMaxLength = 2000;

        /// <summary>Maximum length of the review comment and of an item comment.</summary>
        public const int CommentMaxLength = 1000;

        /// <summary>The most items one supervisor evaluation may carry.</summary>
        public const int ItemsMaxCount = 50;

        /// <summary>The most hours a week.</summary>
        public const double HoursPerWeekMax = 168;

        /// <summary>The first placement status (1 Proposed).</summary>
        public const int StatusFirst = 1;

        /// <summary>The last placement status (5 Reviewed).</summary>
        public const int StatusLast = 5;

        /// <summary>Evaluation method 1 Parish Portal.</summary>
        public const int MethodParishPortal = 1;

        /// <summary>Evaluation method 3 External Evaluation (no supervisor needed on the placement).</summary>
        public const int MethodExternal = 3;

        /// <summary>Supervisor evaluation 1 Mid-Point.</summary>
        public const int EvaluationMidPoint = 1;

        /// <summary>Supervisor evaluation 2 Final.</summary>
        public const int EvaluationFinal = 2;

        /// <summary>The Result of a get that found and may show the placement.</summary>
        public const int ResultFound = 1;

        /// <summary>Procedure outcome: there is no open evaluation of the seminarian to attach the final supervisor evaluation to.</summary>
        public const int ResultNoOpenEvaluation = -40;

        /// <summary>Procedure outcome: no supervisor on the form or on the site, and the evaluation is not external.</summary>
        public const int ResultSupervisorRequired = -41;
    }
}
