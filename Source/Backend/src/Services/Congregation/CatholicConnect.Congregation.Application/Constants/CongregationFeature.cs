namespace CatholicConnect.Congregation.Application.Constants
{
    /// <summary>
    /// The features of the Congregation portal a right is granted on: the ids of Congregation.ModuleFeature (seeded by
    /// Source/Database/2.Script/441_Congregation_ModuleFeature.sql, the ids of the RC6 / RC7 role menu). The values are stored in Congregation.ModuleRight and never
    /// change. A controller names its feature with the FeatureAccess attribute; the section headers 12 Congregation and 13 Administration have no controller.
    /// </summary>
    public enum CongregationFeature
    {
        /// <summary>The dashboard (menu "Dashboard").</summary>
        Dashboard = 1,

        /// <summary>The dioceses where the congregation is present (menu "Dioceses", PresenceController).</summary>
        Dioceses = 2,

        /// <summary>The houses (menu "Houses").</summary>
        Houses = 3,

        /// <summary>The members (menu "Members").</summary>
        Members = 4,

        /// <summary>The formation (menu "Formation").</summary>
        Formation = 5,

        /// <summary>The assignments (menu "Assignments").</summary>
        Assignments = 6,

        /// <summary>The away and abroad records (menu "Away &amp; Abroad", AbsenceController).</summary>
        AwayAndAbroad = 7,

        /// <summary>The institutions the congregation owns through its presences (menu "Institutions", formerly "Works"; the same id, so its rights stay; script 701).</summary>
        Institutions = 8,

        /// <summary>The parish links (menu "Parishes").</summary>
        Parishes = 9,

        /// <summary>The Local Superior accounts (menu "Users").</summary>
        Users = 10,

        /// <summary>The signed-in account's own profile and password (menu "My Profile").</summary>
        MyProfile = 11,

        /// <summary>The portal reports (menu "Reports", inactive until the app has its page; its right is still checked).</summary>
        Reports = 14,

        /// <summary>The congregation's seminaries (menu "Seminaries", script 627): Add Seminary, Edit, Activate / Deactivate; the Provincial only.</summary>
        Seminaries = 15
    }

    /// <summary>
    /// The access a portal role has to a feature (Congregation.ModuleRight.AccessRight). The values are stored and never change.
    /// </summary>
    public enum AccessRight
    {
        /// <summary>No access: the feature is not in the menu and every action answers Forbidden.</summary>
        Deny = 0,

        /// <summary>Read and change.</summary>
        ReadWrite = 1,

        /// <summary>Read only: actions that change data answer Forbidden.</summary>
        ReadOnly = 2
    }

    /// <summary>
    /// What FeatureAccessFilter asks AuthenticationService.CheckFeatureAccessAsync before an action: the feature, whether the action changes data and whether only a
    /// Provincial may run it (the role rules of RC15 on top of the rights).
    /// </summary>
    public sealed class FeatureAccessRequest
    {
        /// <summary>Gets or sets the feature of the action.</summary>
        public CongregationFeature Feature { get; set; }

        /// <summary>Gets or sets a value indicating whether the action changes data (it then needs Read/Write).</summary>
        public bool RequiresWrite { get; set; }

        /// <summary>Gets or sets a value indicating whether only a Provincial may run the action (a Local Superior gets Forbidden).</summary>
        public bool ProvincialOnly { get; set; }
    }
}
