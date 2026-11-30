namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the background push of single users to CFR (script 606): a user added in the Diocese or Parish portal, or whose e-mail changed, is pushed within one round.
    /// </summary>
    public static class CfrSyncUserLimits
    {
        /// <summary>The most users one round pushes for one kind of page (a round runs every <see cref="IntervalSeconds"/> seconds).</summary>
        public const int RowsPerRound = 25;

        /// <summary>The seconds between two rounds.</summary>
        public const int IntervalSeconds = 60;

        /// <summary>The failed pushes of one user (with the same e-mail) after which the worker stops trying until the e-mail changes.</summary>
        public const int MaxAttempts = 6;
    }
}
