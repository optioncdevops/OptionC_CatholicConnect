namespace CatholicConnect.Event.Infrastructure.Models.Input.RoleRight
{
    /// <summary>
    /// Input DTO that names a role: the narrowest base of the role right inputs. Bound from the query string of RoleRightController.GetRoleRights.
    /// </summary>
    public class RoleRightQueryDTO
    {
        /// <summary>
        /// Gets or sets the role whose page rights are read or saved.
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// One page right of a role: the page (Event.ModuleFeature.Id) and the access the role gets on it.
    /// </summary>
    public class RoleRightItemDTO
    {
        /// <summary>
        /// Gets or sets the page identifier (Event.ModuleFeature.Id of a page, never a section header).
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the access: 0 None, 1 Read/Write, 2 Read Only.
        /// </summary>
        public int AccessRight { get; set; }
    }

    /// <summary>
    /// Input DTO of the Save button of the Role Rights page: the role and the access to each listed page. The organisation is the signed-in user's, never part of the body.
    /// Bound from the JSON body of RoleRightController.UpdateRoleRights.
    /// </summary>
    public class RoleRightDTO: RoleRightQueryDTO
    {
        /// <summary>
        /// Gets or sets the page rights to save.
        /// </summary>
        public List<RoleRightItemDTO> Rights { get; set; } = [];
    }
}
