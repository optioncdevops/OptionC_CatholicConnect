namespace CatholicConnect.Parish.Infrastructure.Models.Input.Funeral
{
    /// <summary>
    /// Input DTO to add an entry to the bereavement and funerals register of the signed-in user's parish (the inherited place is the place of the funeral). Bound
    /// from the JSON body of FuneralController.SaveFuneral.
    /// </summary>
    public class FuneralDTO: SacramentEntryDTO
    {
        /// <summary>Gets or sets the date of death (required, not in the future).</summary>
        public DateTime? DateOfDeath { get; set; }

        /// <summary>Gets or sets the place of death (required).</summary>
        public string PlaceOfDeath { get; set; } = string.Empty;

        /// <summary>Gets or sets the cause of death, or null.</summary>
        public string? CauseOfDeath { get; set; }

        /// <summary>Gets or sets the spouse's name, or null.</summary>
        public string? SpouseName { get; set; }

        /// <summary>Gets or sets the date of burial (required, not before the death, not in the future).</summary>
        public DateTime? BurialDate { get; set; }

        /// <summary>Gets or sets the burial place (a cemetery), or null.</summary>
        public string? BurialPlace { get; set; }
    }

    /// <summary>
    /// Input DTO to update a funeral entry: the same columns plus the identifier (the code never changes). Bound from the JSON body of FuneralController.UpdateFuneral.
    /// </summary>
    public class FuneralUpdateDTO: FuneralDTO
    {
        /// <summary>Gets or sets the identifier of the entry to update.</summary>
        public int Id { get; set; }
    }
}
