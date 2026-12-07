namespace CatholicConnect.Seminary.Application.Constants
{
    /// <summary>
    /// The menu features of the Seminary Portal a right is granted on: the ids of Seminary.ModuleFeature (seeded by Source/Database/2.Script/623_Seminary_Authentication.sql,
    /// the ids of the prototype menu). The values are stored in Seminary.ModuleRight and never change. A controller names its feature with the FeatureAccess attribute.
    /// </summary>
    public enum SeminaryFeature
    {
        /// <summary>The dashboard (menu "Dashboard").</summary>
        Dashboard = 1,

        /// <summary>The applications (menu "Admissions").</summary>
        Admissions = 2,

        /// <summary>The seminarian list and profiles (menu "Seminarians").</summary>
        Seminarians = 3,

        /// <summary>The formation grid (menu "Formation").</summary>
        Formation = 4,

        /// <summary>The evaluations (menu "Evaluations").</summary>
        Evaluations = 5,

        /// <summary>The courses and grades (menu "Academics").</summary>
        Academics = 6,

        /// <summary>The placements (menu "Internships").</summary>
        Internships = 7,

        /// <summary>The petitions (menu "Milestones").</summary>
        Milestones = 8,

        /// <summary>The reports (menu "Reports").</summary>
        Reports = 9,

        /// <summary>The Administration group header (its pages need the Administration permission group).</summary>
        Administration = 10,

        /// <summary>The seminary profile (Administration > "Seminary Profile").</summary>
        SeminaryProfile = 11,

        /// <summary>The staff, roles and user rights (Administration > "Staff And Rights").</summary>
        StaffAndRights = 12,

        /// <summary>The master lists and form templates (Administration > "Settings").</summary>
        Settings = 13,

        /// <summary>The history of changes (Administration > "Audit Log").</summary>
        AuditLog = 14,

        /// <summary>The seminarian's home (menu "My Home").</summary>
        MyHome = 20,

        /// <summary>The seminarian's stage, internship log and petitions (menu "My Formation").</summary>
        MyFormation = 21,

        /// <summary>The seminarian's self-evaluation and released evaluations (menu "My Evaluations").</summary>
        MyEvaluations = 22,

        /// <summary>The seminarian's grades and transcript (menu "My Academics").</summary>
        MyAcademics = 23
    }

    /// <summary>
    /// The access a membership has to a feature (Seminary.ModuleRight.AccessRight, the values of the other portals). The values are stored and never change.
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
    /// The role of a person in the entered seminary, as the token carries it (SessionField.PortalRole). The values are fixed.
    /// </summary>
    public enum SeminaryPortalRole
    {
        /// <summary>No seminary entered yet.</summary>
        None = 0,

        /// <summary>A staff member (Admin, Formator or Faculty; Seminary.Staff).</summary>
        Staff = 1,

        /// <summary>A seminarian (Seminary.Seminarian).</summary>
        Seminarian = 2
    }

    /// <summary>
    /// The two permission groups of the Admin role (URD 3.3.1). An action that belongs to one of them names it in its FeatureAccess attribute. The values are fixed and are
    /// also written in Seminary.AuditLog.PermissionGroup.
    /// </summary>
    public enum PermissionGroup
    {
        /// <summary>The action needs no permission group.</summary>
        None = 0,

        /// <summary>Seminary profile, staff and rights, settings, courses, enrollment, lock semester, placements, reports, audit log.</summary>
        Administration = 1,

        /// <summary>Applications, Formator assignment, stage approval, evaluation cycles, signing and release, milestone recommendations, leave and departure.</summary>
        FormationDecisions = 2
    }

    /// <summary>
    /// What FeatureAccessFilter asks AuthenticationService.CheckFeatureAccessAsync before an action: the feature, whether the action changes data and the permission group it needs.
    /// </summary>
    public sealed class FeatureAccessRequest
    {
        /// <summary>Gets or sets the feature of the action.</summary>
        public SeminaryFeature Feature { get; set; }

        /// <summary>Gets or sets a value indicating whether the action changes data (it then needs Read/Write).</summary>
        public bool RequiresWrite { get; set; }

        /// <summary>Gets or sets the Admin permission group the action needs, or None.</summary>
        public PermissionGroup Group { get; set; }
    }
}
