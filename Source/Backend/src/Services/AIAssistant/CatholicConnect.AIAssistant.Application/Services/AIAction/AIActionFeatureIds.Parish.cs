namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The menu features of the Parish portal that the further actions need (see <see cref="AIActionCatalog"/>); the numbers are the feature ids of the portal's own list and a test checks them.
    /// </summary>
    public static partial class AIActionFeatureIds
    {
        /// <summary>The Parish portal features of the further actions.</summary>
        public static partial class Parish
        {
            /// <summary>The Mission Parishes page.</summary>
            public const int MissionParishes = 34;

            /// <summary>The Base Community page.</summary>
            public const int BaseCommunities = 44;

            /// <summary>The Teams And Roles page (the worship teams).</summary>
            public const int TeamsAndRoles = 60;

            /// <summary>The Mass Requests page.</summary>
            public const int MassRequests = 62;

            /// <summary>The Daily Reading page.</summary>
            public const int DailyReadings = 63;

            /// <summary>The Survey page.</summary>
            public const int Surveys = 87;

            /// <summary>The Pastor Message page.</summary>
            public const int PastorMessage = 91;

            /// <summary>The Worship Services page.</summary>
            public const int WorshipServices = 92;

            /// <summary>The Programs page.</summary>
            public const int Programs = 106;

            /// <summary>The Newsletters page.</summary>
            public const int Newsletters = 20;

            /// <summary>The News page.</summary>
            public const int News = 114;

            /// <summary>The Events page.</summary>
            public const int Events = 115;

            /// <summary>The Circulars page.</summary>
            public const int Circulars = 116;
        }
    }
}
