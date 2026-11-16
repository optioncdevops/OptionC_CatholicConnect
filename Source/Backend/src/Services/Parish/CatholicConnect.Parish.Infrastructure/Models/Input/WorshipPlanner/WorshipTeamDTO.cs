namespace CatholicConnect.Parish.Infrastructure.Models.Input.WorshipPlanner
{
    /// <summary>
    /// One member of a worship team: an active user of the parish with a worship role of the parish, active in the team or not.
    /// </summary>
    public class WorshipTeamMemberDTO
    {
        /// <summary>Gets or sets the user (dbo.UserDetails of the parish; each user once per team).</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the worship role (Parish.WorshipRole of the parish).</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets a value indicating whether the member is active in the team.</summary>
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// The columns every team save sends (add and update): the name, the description, the members and the service the request names. The scope of the team is
    /// the controller's: the parish-level teams ignore ServiceId, the teams of a service use it.
    /// </summary>
    public class WorshipTeamBaseDTO
    {
        /// <summary>Gets or sets the name (required, at most 100 characters, unique in the scope).</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the description, or null (at most 500 characters).</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the members (at most 100, each user once; replaced as a set on every save).</summary>
        public List<WorshipTeamMemberDTO> Members { get; set; } = [];

        /// <summary>Gets or sets the worship service of a service team, or null for a parish-level team.</summary>
        public int? ServiceId { get; set; }
    }

    /// <summary>
    /// Input DTO to add a team. Bound from the JSON body of WorshipTeamController.SaveWorshipTeam and WorshipServiceTeamController.SaveWorshipTeam.
    /// </summary>
    public class WorshipTeamDTO: WorshipTeamBaseDTO
    {
    }

    /// <summary>
    /// Input DTO to update a team. Bound from the JSON body of WorshipTeamController.UpdateWorshipTeam and WorshipServiceTeamController.UpdateWorshipTeam.
    /// </summary>
    public class WorshipTeamUpdateDTO: WorshipTeamBaseDTO
    {
        /// <summary>Gets or sets the identifier of the team to update.</summary>
        public int Id { get; set; }
    }
}
