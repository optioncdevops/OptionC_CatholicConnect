namespace CatholicConnect.Diocese.Infrastructure.Models.Input.MissionParish
{
    /// <summary>
    /// The columns every mission parish save sends: the place columns shared with a parish plus the parish it belongs to.
    /// </summary>
    public class MissionParishBaseDTO: ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the parish the mission parish belongs to (a parish of the diocese).
        /// </summary>
        public int MainParishId { get; set; }
    }

    /// <summary>
    /// Input DTO to add a mission parish: the base columns plus the code (required only when the diocese does not generate codes).
    /// </summary>
    public class MissionParishDTO: MissionParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the mission parish code (Id on the form); ignored when the diocese generates codes.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a mission parish: the base columns plus the identifier. The code is not changed by an update.
    /// </summary>
    public class MissionParishUpdateDTO: MissionParishBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the mission parish to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the mission parish list: paging, search (prefix of the name or the code), sort (code, name, mainParishName, patron,
    /// establishedOn) and the legacy "Parish" filter.
    /// </summary>
    public class MissionParishQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the parish the list is limited to, or null for every mission parish of the diocese.
        /// </summary>
        public int? MainParishId { get; set; }
    }
}
