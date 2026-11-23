namespace CatholicConnect.DPCommon.Application.Constants
{
    /// <summary>
    /// Limits of the legacy sync and its background queue (owner decisions O16 to O18). The timing that differs per environment (round pause, batch size,
    /// attempts, sweep pause) is a setting (LegacyDioceseApiSetting); these values are the same everywhere.
    /// </summary>
    public static class LegacySyncLimits
    {
        /// <summary>The length of the random password a legacy diocese login gets when it is created without the administrator's typed password.</summary>
        public const int RandomPasswordLength = 16;

        /// <summary>How long a claim of queue rows lasts, in seconds: longer than a round with every legacy call at its longest wait.</summary>
        public const int QueueLockSeconds = 600;

        /// <summary>The wait before the second attempt of a failed queue row, in minutes.</summary>
        public const int FirstRetryMinutes = 1;

        /// <summary>The wait before the third attempt, in minutes.</summary>
        public const int SecondRetryMinutes = 5;

        /// <summary>The wait before the fourth attempt, in minutes.</summary>
        public const int ThirdRetryMinutes = 30;

        /// <summary>The wait before every later attempt, in minutes.</summary>
        public const int LaterRetryMinutes = 60;

        /// <summary>The most legacy logins of removed accounts one sweep disables (the rest follow on the next sweep).</summary>
        public const int MaxRemovedUsersPerSweep = 200;
    }
}
