namespace CatholicConnect.Parish.Infrastructure.Models.Output.Funeral
{
    /// <summary>
    /// One row of the bereavement and funerals list (Parish.usp_Funeral_Manage ActionId 5): the shared list columns, the date and place of death and the date of
    /// burial.
    /// </summary>
    public class FuneralListResult: SacramentListResult
    {
        /// <summary>Gets or sets the date of death.</summary>
        public DateTime DateOfDeath { get; set; }

        /// <summary>Gets or sets the place of death.</summary>
        public string PlaceOfDeath { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of burial.</summary>
        public DateTime BurialDate { get; set; }
    }

    /// <summary>
    /// One funeral entry read whole (Parish.usp_Funeral_Manage ActionId 4, and the entry of the certificate, ActionId 7); the inherited place is the place of the
    /// funeral.
    /// </summary>
    public class FuneralResult: SacramentEntryResult
    {
        /// <summary>Gets or sets the date of death.</summary>
        public DateTime DateOfDeath { get; set; }

        /// <summary>Gets or sets the place of death.</summary>
        public string PlaceOfDeath { get; set; } = string.Empty;

        /// <summary>Gets or sets the cause of death, or null.</summary>
        public string? CauseOfDeath { get; set; }

        /// <summary>Gets or sets the spouse's name, or null.</summary>
        public string? SpouseName { get; set; }

        /// <summary>Gets or sets the date of burial.</summary>
        public DateTime BurialDate { get; set; }

        /// <summary>Gets or sets the burial place (a cemetery), or null.</summary>
        public string? BurialPlace { get; set; }
    }
}
