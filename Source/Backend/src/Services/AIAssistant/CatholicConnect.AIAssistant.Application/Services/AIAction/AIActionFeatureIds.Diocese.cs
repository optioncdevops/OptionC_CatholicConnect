namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The menu features of the Diocese portal that the further actions need (see <see cref="AIActionCatalog"/>); the numbers are the feature ids of the portal's own list and a test checks them.
    /// </summary>
    public static partial class AIActionFeatureIds
    {
        /// <summary>The Diocese portal features of the further actions.</summary>
        public static partial class Diocese
        {
            /// <summary>The Mission Parish page.</summary>
            public const int MissionParish = 11;

            /// <summary>The Institutes page (the religious institutes of the diocese).</summary>
            public const int Institutes = 12;

            /// <summary>The Programs page (the programs of the ministries).</summary>
            public const int Programs = 41;

            /// <summary>The Notifications page (the notifications the diocese sends to its parishes).</summary>
            public const int Notifications = 51;

            /// <summary>The Religious Men Congregations page.</summary>
            public const int ReligiousMenCongregations = 71;

            /// <summary>The Religious Women Congregations page.</summary>
            public const int ReligiousWomenCongregations = 72;

            /// <summary>The Institutions page (the register of schools, hospitals and charities).</summary>
            public const int Institutions = 73;

            /// <summary>The News page.</summary>
            public const int News = 59;

            /// <summary>The Events page.</summary>
            public const int Events = 60;

            /// <summary>The Newsletter page.</summary>
            public const int Newsletter = 61;

            /// <summary>The Circulars page.</summary>
            public const int Circulars = 62;
        }
    }
}
