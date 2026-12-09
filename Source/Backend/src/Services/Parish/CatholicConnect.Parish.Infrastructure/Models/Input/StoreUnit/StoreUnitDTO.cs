namespace CatholicConnect.Parish.Infrastructure.Models.Input.StoreUnit
{
    /// <summary>
    /// The columns of a Virtual Store unit that the add and the update share (Parish.StoreUnit of the parish).
    /// </summary>
    public class StoreUnitBaseDTO
    {
        /// <summary>Gets or sets the unit name (at most StoreLimits.UnitNameMaxLength characters, unique among the system units and the units of the parish).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the unit can be chosen on the item form (a unit that items use cannot be switched off).</summary>
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// The add form of a unit.
    /// </summary>
    public class StoreUnitDTO: StoreUnitBaseDTO
    {
    }

    /// <summary>
    /// The edit form of a unit of the parish.
    /// </summary>
    public class StoreUnitUpdateDTO: StoreUnitBaseDTO
    {
        /// <summary>Gets or sets the unit identifier.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// The paging, search and sort values of the unit list (sort by name, items or status).
    /// </summary>
    public class StoreUnitQueryDTO: PagedQueryDTO
    {
    }
}
