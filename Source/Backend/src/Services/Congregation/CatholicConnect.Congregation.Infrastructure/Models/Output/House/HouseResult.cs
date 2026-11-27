namespace CatholicConnect.Congregation.Infrastructure.Models.Output.House
{
    /// <summary>
    /// A house for a select: the identifier and name, plus its presence and diocese (the portal spans several dioceses).
    /// </summary>
    public class HouseOptionResult: LookupOptionResult
    {
        /// <summary>Gets or sets the presence of the house.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the name of the diocese of the presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The answer of House/GetHouseOptions (Congregation.usp_Portal_Manage ActionId 4): the house types, the houses in scope and the parishes of a presence's diocese.
    /// </summary>
    public class HouseOptionsResult
    {
        /// <summary>Gets or sets the active house types.</summary>
        public IReadOnlyList<LookupOptionResult> HouseTypes { get; set; } = [];

        /// <summary>Gets or sets the active houses in scope (of the presence when one was given).</summary>
        public IReadOnlyList<HouseOptionResult> Houses { get; set; } = [];

        /// <summary>Gets or sets at most 20 parishes of the presence's diocese matching the search; empty without a presence.</summary>
        public IReadOnlyList<ParishOptionResult> Parishes { get; set; } = [];
    }

    /// <summary>
    /// A row of House/GetHouses (Congregation.usp_House_Manage ActionId 5): the Diocese house row plus the diocese of the presence (a portal list spans dioceses).
    /// </summary>
    public class HouseListResult: CongregationHouseListResult
    {
        /// <summary>Gets or sets the diocese of the house's presence.</summary>
        public string DioceseName { get; set; } = string.Empty;
    }
}
