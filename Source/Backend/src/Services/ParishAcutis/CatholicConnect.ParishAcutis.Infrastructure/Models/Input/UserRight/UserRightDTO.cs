namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.UserRight
{
    /// <summary>
    /// The portal (and, for the Diocese portal, the diocese) a role list is read for: 1 Acutis, 2 Diocese (UserRightPortal). The narrowest base of the User Rights
    /// input DTOs. Bound from the query string of UserRightController.GetRightRoles.
    /// </summary>
    public class UserRightPortalDTO
    {
        /// <summary>
        /// Gets or sets the portal: 1 Acutis, 2 Diocese.
        /// </summary>
        public int PortalId { get; set; }

        /// <summary>
        /// Gets or sets the diocese (dbo.Diocese.Id) of the Diocese portal; ignored for the Acutis portal.
        /// </summary>
        public int? DioceseId { get; set; }
    }

    /// <summary>
    /// The scope of the rights of one role: the portal, the diocese (Diocese portal) and the role. Bound from the query string of UserRightController.GetRights.
    /// </summary>
    public class UserRightScopeDTO: UserRightPortalDTO
    {
        /// <summary>
        /// Gets or sets the role whose rights are read or saved (ParishAcutis.Role.Id for the Acutis portal, dbo.Role.Id for the Diocese portal).
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// The access of a role to one feature: the feature (ParishAcutis.ModuleFeature.Id or Diocese.ModuleFeature.Id, a page with a route) and the access right
    /// (0 Deny, 1 Read/Write, 2 Read Only). One entry of the body of UserRightController.SaveRights.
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
    /// Input DTO to save the rights of one role: the scope plus the rights. The creator and updater are never part of the request (they are the signed-in user).
    /// Bound from the JSON body of UserRightController.SaveRights.
    /// </summary>
    public class UserRightDTO: UserRightScopeDTO
    {
        /// <summary>
        /// Gets or sets the rights to save, at most UserRightLimits.MaxRights, one entry per feature. A feature that is not listed keeps its current right.
        /// </summary>
        public List<UserRightItemDTO> Rights { get; set; } = [];
    }

    /// <summary>
    /// Query of the diocese selector of the User Rights screen: paging and the search text (prefix of the diocese name). The page is ordered by name; SortBy and
    /// SortDescending are not used. Bound from the query string of UserRightController.GetRightDioceses.
    /// </summary>
    public class UserRightDioceseQueryDTO: PagedQueryDTO
    {
    }
}
