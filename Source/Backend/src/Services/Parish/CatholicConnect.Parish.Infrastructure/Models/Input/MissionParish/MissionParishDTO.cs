namespace CatholicConnect.Parish.Infrastructure.Models.Input.MissionParish
{
    /// <summary>
    /// Input DTO to add a mission parish of the signed-in user's parish: the place fields and, when the diocese does not generate codes, the code. The
    /// main parish is the token's. Bound from the JSON body of MissionParishController.SaveMissionParish.
    /// </summary>
    public class MissionParishDTO: ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the code; required when the diocese does not generate codes, ignored otherwise.
        /// </summary>
        public string? Code { get; set; }
    }

    /// <summary>
    /// Input DTO to update a mission parish: the place fields plus the identifier (the code never changes). Bound from the JSON body of
    /// MissionParishController.UpdateMissionParish.
    /// </summary>
    public class MissionParishUpdateDTO: ParishPlaceBaseDTO
    {
        /// <summary>
        /// Gets or sets the identifier of the mission parish to update.
        /// </summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the mission parish list: the shared paging, search (prefix of the name or code) and sort (code, name, patron, establishedOn, city).
    /// Bound from the query string of MissionParishController.GetMissionParishes.
    /// </summary>
    public class MissionParishQueryDTO: PagedQueryDTO
    {
    }
}
