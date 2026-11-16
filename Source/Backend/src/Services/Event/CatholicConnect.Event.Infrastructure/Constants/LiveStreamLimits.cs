namespace CatholicConnect.Event.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the live streams (decision P7-10), shared by the validators and the repository; they equal the column sizes of script 101.
    /// </summary>
    public static class LiveStreamLimits
    {
        /// <summary>The longest title.</summary>
        public const int TitleMaxLength = 100;

        /// <summary>The longest description.</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The longest join link.</summary>
        public const int JoinUrlMaxLength = 500;

        /// <summary>The longest meeting id.</summary>
        public const int MeetingIdMaxLength = 50;

        /// <summary>The longest meeting passcode.</summary>
        public const int PasscodeMaxLength = 50;
    }
}
