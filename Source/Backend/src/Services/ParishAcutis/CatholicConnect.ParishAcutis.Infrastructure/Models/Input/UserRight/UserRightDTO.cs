namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.UserRight
{
    /// <summary>
    /// The portal (and, for the Diocese portal, the diocese; for the Parish portal, the parish) a role list is read for: 1 Acutis, 2 Diocese, 3 Parish (UserRightPortal). The narrowest base of the User Rights
    /// input DTOs. Bound from the query string of UserRightController.GetRightRoles.
    /// </summary>
    public class UserRightPortalDTO
    {
        /// <summary>
        /// Gets or sets the portal: 1 Acutis, 2 Diocese, 3 Parish.
        /// </summary>
        public int PortalId { get; set; }

        /// <summary>
        /// Gets or sets the diocese (dbo.Diocese.Id) of the Diocese portal; ignored for the Acutis portal.
        /// </summary>
        public int? DioceseId { get; set; }

        /// <summary>
        /// Gets or sets the parish (dbo.Parish.Id of a main parish) of the Parish portal; ignored for the other portals.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the request covers every diocese (Diocese portal) or every parish (Parish portal) instead of one; then DioceseId and
        /// ParishId are not needed and are ignored, and only the global roles apply. Not allowed for the Acutis portal. False by default.
        /// </summary>
        public bool ApplyToAll { get; set; }
    }

    /// <summary>
    /// The scope of the rights of one role: the portal, the diocese (Diocese portal), the parish (Parish portal) and the role. Bound from the query string of UserRightController.GetRights.
    /// </summary>
    public class UserRightScopeDTO: UserRightPortalDTO
    {
        /// <summary>
        /// Gets or sets the role whose rights are read or saved (ParishAcutis.Role.Id for the Acutis portal, dbo.Role.Id for the Diocese and Parish portals).
        /// </summary>
        public int RoleId { get; set; }
    }

    /// <summary>
    /// The access of a role to one feature: the feature (ParishAcutis.ModuleFeature.Id, Diocese.ModuleFeature.Id or Parish.ModuleFeature.Id, a page with a route) and the access right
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

    /// <summary>
    /// Query of the parish selector of the User Rights screen: paging, the search text (prefix of the parish name or code) and an optional diocese. The page is ordered by
    /// name; SortBy and SortDescending are not used. Bound from the query string of UserRightController.GetRightParishes.
    /// </summary>
    public class UserRightParishQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the diocese (dbo.Diocese.Id) whose parishes are listed, or null for all.
        /// </summary>
        public int? DioceseId { get; set; }
    }
}
