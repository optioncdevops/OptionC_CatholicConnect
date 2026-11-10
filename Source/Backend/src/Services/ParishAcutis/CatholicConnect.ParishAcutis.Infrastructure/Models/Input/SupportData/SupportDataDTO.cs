namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.SupportData
{
    /// <summary>
    /// The node of the Data Acquisition tree every request names: 1 Diocese Role, 2 Parish Role, 3 Country, 4 State (SupportDataNode). The narrowest
    /// base of the support-data input DTOs.
    /// </summary>
    public class SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the node: 1 Diocese Role, 2 Parish Role, 3 Country, 4 State.
        /// </summary>
        public int SupportDataId { get; set; }
    }

    /// <summary>
    /// The key of one row of a node: the node and the row identifier. Bound from the query string of GetSupportDataById and DeleteSupportData.
    /// </summary>
    public class SupportDataKeyDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the row identifier (dbo.Role.Id, dbo.Country.Id or dbo.State.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to add a row to a node: the name and, for a state, its country. The audit columns are never part of the request.
    /// Bound from the JSON body of SupportDataController.SaveSupportData.
    /// </summary>
    public class SupportDataDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the name of the role, country or state.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the country of a state (dbo.Country.Id); ignored for the other nodes.
        /// </summary>
        public int? CountryId { get; set; }
    }

    /// <summary>
    /// Input DTO to update a row of a node: the values of the add DTO plus the row identifier. Bound from the JSON body of
    /// SupportDataController.UpdateSupportData.
    /// </summary>
    public class SupportDataUpdateDTO: SupportDataDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the row to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of a Data Acquisition list: the node, paging, search (prefix of the name), sort (name or, for states, country) and, for the State node,
    /// an optional country filter. Bound from the query string of SupportDataController.GetSupportData.
    /// </summary>
    public class SupportDataQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the node: 1 Diocese Role, 2 Parish Role, 3 Country, 4 State.
        /// </summary>
        public int SupportDataId { get; set; }

        /// <summary>
        /// Gets or sets the country the states are listed for, or null for all; ignored for the other nodes.
        /// </summary>
        public int? CountryId { get; set; }
    }
}
