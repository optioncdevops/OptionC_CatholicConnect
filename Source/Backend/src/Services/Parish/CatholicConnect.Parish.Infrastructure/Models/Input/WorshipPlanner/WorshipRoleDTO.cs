namespace CatholicConnect.Parish.Infrastructure.Models.Input.WorshipPlanner
{
    /// <summary>
    /// Input DTO to add (Id 0) or rename a worship role of the signed-in user's parish. Bound from the JSON body of WorshipRoleController.SaveWorshipRole.
    /// </summary>
    public class WorshipRoleDTO
    {
        /// <summary>Gets or sets the identifier (0 for an add).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the role name (required, at most 50 characters, unique in the parish).</summary>
        public string Name { get; set; } = string.Empty;
    }
}
