namespace CatholicConnect.Diocese.Infrastructure.Models.Input.UserRight
{
    /// <summary>
    /// The role whose rights are read: the narrowest base of the User Rights input DTOs. The diocese is never part of the request (it is the signed-in user's diocese,
    /// UserContextData.DioceseId). Bound from the query string of UserRightController.GetRights.
    /// </summary>
    public class UserRightScopeDTO
    {
        /// <summary>
        /// Gets or sets the role whose rights are read or saved (dbo.Role.Id: a global role or a role of the signed-in user's diocese).
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// The access of a role to one feature: the feature (Diocese.ModuleFeature.Id, a page with a route) and the access right (0 Deny, 1 Read/Write, 2 Read Only).
    /// One entry of the body of UserRightController.SaveRights.
    /// </summary>
    public class UserRightItemDTO
    {
        /// <summary>
        /// Gets or sets the feature.
        /// </summary>
        public int FeatureId { get; set; }

        /// <summary>
        /// Gets or sets the access right: 0 Deny, 1 Read/Write, 2 Read Only.
        /// </summary>
        public int AccessRight { get; set; }
    }

    /// <summary>
    /// Input DTO to save the rights of one role in the signed-in user's diocese: the role plus the rights. The creator and updater are never part of the request
    /// (they are the signed-in user). Bound from the JSON body of UserRightController.SaveRights.
    /// </summary>
    public class UserRightDTO: UserRightScopeDTO
    {
        /// <summary>
        /// Gets or sets the rights to save, at most UserRightLimits.MaxRights, one entry per feature. A feature that is not listed keeps its current right.
        /// </summary>
        public List<UserRightItemDTO> Rights { get; set; } = [];
    }
}
