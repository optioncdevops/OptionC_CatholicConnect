namespace CatholicConnect.Congregation.Infrastructure.Models.Input.House
{
    /// <summary>
    /// The query of House/GetHouseOptions: an optional presence (its houses, and the parishes of its diocese for the parish picker) and a parish name prefix.
    /// Without a presence every house in the token's scope is returned and no parish.
    /// </summary>
    public class HouseOptionQueryDTO
    {
        /// <summary>Gets or sets the presence whose houses and parishes are wanted, or null for every house in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the parish name prefix, or null.</summary>
        public string? Search { get; set; }
    }

    /// <summary>
    /// The query of House/GetHouses: paging, search (name prefix), sort and the optional presence and active filters. A filter left out means everything in the token's scope.
    /// </summary>
    public class HouseQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence whose houses are listed, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the active filter, or null for both.</summary>
        public bool? IsActive { get; set; }
    }
}
