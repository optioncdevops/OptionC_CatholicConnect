namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Pastor Transfer page: the most moves one transfer may hold. The roles a person may be moved to are the clergy roles of PriestLimits
    /// (Pastor, Associate Pastor, Assistant Pastor). The validator and the frontend mirror the limit; the procedure stays authoritative.
    /// </summary>
    public static class PastorTransferLimits
    {
        /// <summary>The most moves (people) one transfer call may hold.</summary>
        public const int MaxMoves = 200;
    }
}
