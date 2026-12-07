namespace CatholicConnect.Seminary.Infrastructure.Constants
{
    /// <summary>
    /// Field limits, fixed values and procedure outcomes of module 9 (Milestones; scripts 621 and 635). The lengths equal the columns of Seminary.Petition and Seminary.PetitionVote; the
    /// validators (API) and the parameter sizes of the repository both use them; the frontend validators mirror them.
    /// </summary>
    public static class MilestoneLimits
    {
        /// <summary>Maximum length of the petition letter.</summary>
        public const int LetterMaxLength = 8000;

        /// <summary>Maximum length of a place (retreat, ceremony).</summary>
        public const int PlaceMaxLength = 200;

        /// <summary>Maximum length of a person's name (authority, bishop, see, who issued the dimissorial).</summary>
        public const int NameMaxLength = 150;

        /// <summary>Maximum length of a note (recommendation, decision).</summary>
        public const int NoteMaxLength = 1000;

        /// <summary>Maximum length of a vote comment.</summary>
        public const int CommentMaxLength = 2000;

        /// <summary>The first milestone (1 Candidacy).</summary>
        public const int MilestoneFirst = 1;

        /// <summary>The last milestone (5 Priesthood).</summary>
        public const int MilestoneLast = 5;

        /// <summary>Milestone 4 Diaconate.</summary>
        public const int MilestoneDiaconate = 4;

        /// <summary>The first petition status (1 Petitioned).</summary>
        public const int StatusFirst = 1;

        /// <summary>The last petition status (7 Received).</summary>
        public const int StatusLast = 7;

        /// <summary>Decision 4 Called.</summary>
        public const int DecisionCalled = 4;

        /// <summary>Decision 6 Not Called.</summary>
        public const int DecisionNotCalled = 6;

        /// <summary>The first vote (1 Recommend).</summary>
        public const int VoteFirst = 1;

        /// <summary>The last vote (3 Abstain).</summary>
        public const int VoteLast = 3;

        /// <summary>The first recommendation (1 Recommend).</summary>
        public const int RecommendationFirst = 1;

        /// <summary>The last recommendation (2 Do Not Recommend).</summary>
        public const int RecommendationLast = 2;

        /// <summary>The first office (1 Diocesan Bishop).</summary>
        public const int OfficeFirst = 1;

        /// <summary>The last office (2 Provincial).</summary>
        public const int OfficeLast = 2;

        /// <summary>Check state 1: passed.</summary>
        public const int CheckPassed = 1;

        /// <summary>CheckType 1: admitted to the seminary (Candidacy).</summary>
        public const int CheckAdmitted = 1;

        /// <summary>CheckType 2: Candidacy received.</summary>
        public const int CheckCandidacy = 2;

        /// <summary>CheckType 3: Lector received.</summary>
        public const int CheckLector = 3;

        /// <summary>CheckType 4: Lector and Acolyte received.</summary>
        public const int CheckMinistries = 4;

        /// <summary>CheckType 5: six months after Acolyte.</summary>
        public const int CheckAcolyteInterval = 5;

        /// <summary>CheckType 6: at least 23 years old.</summary>
        public const int CheckAge23 = 6;

        /// <summary>CheckType 7: perpetual vows recorded (religious).</summary>
        public const int CheckVows = 7;

        /// <summary>CheckType 8: promise of celibacy (diocesan).</summary>
        public const int CheckCelibacy = 8;

        /// <summary>CheckType 9: at least 25 years old.</summary>
        public const int CheckAge25 = 9;

        /// <summary>CheckType 10: six months after the Diaconate.</summary>
        public const int CheckDiaconateInterval = 10;

        /// <summary>CheckType 11: the petition letter.</summary>
        public const int CheckLetter = 11;

        /// <summary>CheckType 12: the declaration of freedom.</summary>
        public const int CheckFreedom = 12;

        /// <summary>CheckType 13: the retreat.</summary>
        public const int CheckRetreat = 13;

        /// <summary>CheckType 14: the scrutiny.</summary>
        public const int CheckScrutiny = 14;

        /// <summary>CheckType 15: the baptism and confirmation certificates.</summary>
        public const int CheckCertificates = 15;

        /// <summary>The Result of a get that found and may show the petition.</summary>
        public const int ResultFound = 1;

        /// <summary>Procedure outcome: a canonical check fails, so the petition cannot be sent to the sponsor.</summary>
        public const int ResultChecksFailed = -42;

        /// <summary>Procedure outcome: the ordination needs a dimissorial letter.</summary>
        public const int ResultDimissorialRequired = -43;

        /// <summary>Procedure outcome: the ordination needs the ordaining bishop.</summary>
        public const int ResultBishopRequired = -44;
    }
}
