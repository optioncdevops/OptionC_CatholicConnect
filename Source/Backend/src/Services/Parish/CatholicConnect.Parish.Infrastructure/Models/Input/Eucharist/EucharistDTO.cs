namespace CatholicConnect.Parish.Infrastructure.Models.Input.Eucharist
{
    /// <summary>
    /// Input DTO to add an entry to the holy eucharist register of the signed-in user's parish. Bound from the JSON body of EucharistController.SaveEucharist.
    /// </summary>
    public class EucharistDTO: SacramentParentsDTO
    {
        /// <summary>Gets or sets the date of the first holy eucharist (required, not in the future).</summary>
        public DateTime? EucharistDate { get; set; }

        /// <summary>Gets or sets the date of the first reconciliation, or null (not after the eucharist).</summary>
        public DateTime? ReconciliationDate { get; set; }
    }

    /// <summary>
    /// Input DTO to update a holy eucharist entry: the same columns plus the identifier (the code never changes). Bound from the JSON body of
    /// EucharistController.UpdateEucharist.
    /// </summary>
    public class EucharistUpdateDTO: EucharistDTO
    {
        /// <summary>Gets or sets the identifier of the entry to update.</summary>
        public int Id { get; set; }
    }
}
