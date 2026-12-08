namespace CatholicConnect.Institution.Infrastructure.Models.Input.Menu
{
    /// <summary>
    /// What the rights and menu procedure (Institution.usp_ModuleRight_Manage) is asked for: the account's row in its institution, re-read from the database by the service just
    /// before. Built on the server, never bound from a request.
    /// </summary>
    public class MenuQueryDTO
    {
        /// <summary>Gets or sets the institution of the token.</summary>
        public int InstitutionId { get; set; }

        /// <summary>Gets or sets the Institution.InstitutionUser row of the account in that institution.</summary>
        public int InstitutionUserId { get; set; }

        /// <summary>Gets or sets the role of the account in that institution (1 Institution Admin, 2 Staff).</summary>
        public int PortalRole { get; set; }

        /// <summary>Gets or sets the feature whose right is asked (InstitutionFeature); 0 for the menu.</summary>
        public int FeatureId { get; set; }
    }
}
