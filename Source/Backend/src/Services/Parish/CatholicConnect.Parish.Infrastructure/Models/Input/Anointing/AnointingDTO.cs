namespace CatholicConnect.Parish.Infrastructure.Models.Input.Anointing
{
    /// <summary>
    /// Input DTO to add an entry to the anointing of the sick register of the signed-in user's parish. Bound from the JSON body of AnointingController.SaveAnointing.
    /// </summary>
    public class AnointingDTO: SacramentEntryDTO
    {
        /// <summary>Gets or sets the date of the anointing (required, not in the future).</summary>
        public DateTime? AnointingDate { get; set; }

        /// <summary>Gets or sets the parish or the hospital of the anointing, or null (the legacy form field that was never saved).</summary>
        public string? Location { get; set; }

        /// <summary>Gets or sets the date of the Mass, or null (not in the future).</summary>
        public DateTime? MassDate { get; set; }
    }

    /// <summary>
    /// Input DTO to update an anointing of the sick entry: the same columns plus the identifier (the code never changes). Bound from the JSON body of
    /// AnointingController.UpdateAnointing.
    /// </summary>
    public class AnointingUpdateDTO: AnointingDTO
    {
        /// <summary>Gets or sets the identifier of the entry to update.</summary>
        public int Id { get; set; }
    }
}
