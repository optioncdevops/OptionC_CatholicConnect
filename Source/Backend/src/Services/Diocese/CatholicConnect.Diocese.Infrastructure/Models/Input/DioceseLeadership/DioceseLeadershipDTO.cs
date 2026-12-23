namespace CatholicConnect.Diocese.Infrastructure.Models.Input.DioceseLeadership
{
    /// <summary>
    /// The editable columns every leadership history save sends (add and update). The diocese and the audit columns are never part of the body.
    /// </summary>
    public class DioceseLeadershipBaseDTO
    {
        /// <summary>
        /// Gets or sets the name of the holder (a past holder is only a name; the current holder's name is not changed here).
        /// </summary>
        public string PersonName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the date the holder joined (a date), or null when it is not recorded.
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets or sets the date the holder ended (a date); null only for the current holder.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Gets or sets the plain-text notes (up to 500 characters), or null.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO to add a past holder of an office: the office plus the editable columns. Bound from the request body of DioceseLeadershipController.SaveDioceseLeadership.
    /// </summary>
    public class DioceseLeadershipDTO: DioceseLeadershipBaseDTO
    {
        /// <summary>
        /// Gets or sets the office: 1 Bishop, 2 Bishop's Secretary, 3 Vicar General, 4 Administrator (a DioceseLeadershipRole value).
        /// </summary>
        public int RoleKind { get; set; }
    }

    /// <summary>
    /// Input DTO to update a history row: the editable columns plus the identifier (the office of a row never changes).
    /// Bound from the request body of DioceseLeadershipController.UpdateDioceseLeadership.
    /// </summary>
    public class DioceseLeadershipUpdateDTO: DioceseLeadershipBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the history row to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Names one history row: used by the delete. Bound from the query string of DioceseLeadershipController.DeleteDioceseLeadership.
    /// </summary>
    public class DioceseLeadershipKeyDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the history row.
        /// </summary>
        public int Id { get; set; }
    }
}
