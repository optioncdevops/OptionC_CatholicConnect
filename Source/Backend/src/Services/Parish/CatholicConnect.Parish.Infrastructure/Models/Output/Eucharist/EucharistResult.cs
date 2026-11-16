namespace CatholicConnect.Parish.Infrastructure.Models.Output.Eucharist
{
    /// <summary>
    /// One row of the holy eucharist list (Parish.usp_Eucharist_Manage ActionId 5): the shared list columns and the two dates.
    /// </summary>
    public class EucharistListResult: SacramentListResult
    {
        /// <summary>Gets or sets the date of the first holy eucharist.</summary>
        public DateTime EucharistDate { get; set; }

        /// <summary>Gets or sets the date of the first reconciliation, or null.</summary>
        public DateTime? ReconciliationDate { get; set; }
    }

    /// <summary>
    /// One holy eucharist entry read whole (Parish.usp_Eucharist_Manage ActionId 4, and the entry of the certificate, ActionId 7).
    /// </summary>
    public class EucharistResult: SacramentParentsResult
    {
        /// <summary>Gets or sets the date of the first holy eucharist.</summary>
        public DateTime EucharistDate { get; set; }

        /// <summary>Gets or sets the date of the first reconciliation, or null.</summary>
        public DateTime? ReconciliationDate { get; set; }
    }
}
