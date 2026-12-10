namespace CatholicConnect.Parish.Infrastructure.Models.Output.StoreUnit
{
    /// <summary>
    /// A unit of the Virtual Store as the Master Unit tab shows it: the system units and the units of the parish.
    /// </summary>
    public class StoreUnitResult
    {
        /// <summary>Gets or sets the unit identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the unit name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the unit can be chosen on the item form.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets whether the unit is a system unit (shared by every parish and read only).</summary>
        public bool IsSystem { get; set; }

        /// <summary>Gets or sets the number of items of the parish that use the unit.</summary>
        public int ItemCount { get; set; }
    }
}
