namespace CatholicConnect.Event.Infrastructure.Models.Input.SupportData
{
    /// <summary>
    /// A request that names one of the eight support data lists. The access filter reads the node of the action's argument through this interface to
    /// find the menu feature (right) the node belongs to.
    /// </summary>
    public interface ISupportDataNode
    {
        /// <summary>
        /// Gets the node: 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type.
        /// </summary>
        int NodeId { get; }
    }

    /// <summary>
    /// The node every list request names (SupportDataNode). The narrowest base of the support data input DTOs. The parish is never part of the
    /// request (it is the signed-in user's parish).
    /// </summary>
    public class SupportDataNodeDTO: ISupportDataNode
    {
        /// <summary>
        /// Gets or sets the node: 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type.
        /// </summary>
        public int NodeId { get; set; }
    }

    /// <summary>
    /// The key of one row of a node: the node and the row identifier. Bound from the query string of GetSupportDataById and DeleteSupportData.
    /// </summary>
    public class SupportDataKeyDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the row identifier (Event.SupportData.Id).
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to add a row to a node or to rename one: the node and the name. The audit columns are never part of the request. Bound from the JSON
    /// body of SupportDataController.SaveSupportData and UpdateSupportData.
    /// </summary>
    public class SupportDataDTO: SupportDataNodeDTO
    {
        /// <summary>
        /// Gets or sets the name of the row (1 to 50 characters, trimmed by the procedure).
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// Query of a support data list: the node, paging, search (prefix of the name) and sort (name, ascending or descending). Bound from the query
    /// string of SupportDataController.GetSupportData.
    /// </summary>
    public class SupportDataQueryDTO: PagedQueryDTO, ISupportDataNode
    {
        /// <summary>
        /// Gets or sets the node: 1 Location, 2 Category, 3 Event Type, 4 Status, 5 Offer Type, 6 Payment Type, 7 Task Category, 8 Ticket Type.
        /// </summary>
        public int NodeId { get; set; }
    }

    /// <summary>
    /// Query of the country list: the shared paging, search (prefix of the name) and sort values. Bound from the query string of
    /// SupportDataController.GetCountries.
    /// </summary>
    public class CountryQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Query of the state list: the shared paging, search and sort values plus an optional country filter. Bound from the query string of
    /// SupportDataController.GetStates.
    /// </summary>
    public class StateQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the country the states are listed for, or null for all.
        /// </summary>
        public int? CountryId { get; set; }
    }
}
