namespace CatholicConnect.Institution.Application.Constants
{
    /// <summary>
    /// The features of the Institution portal a right is granted on: the ids of Institution.ModuleFeature (seeded by Source/Database/2.Script/656_Institution_ModuleFeature.sql).
    /// The values are stored in Institution.ModuleRight and Institution.UserModuleAccess and never change. A controller names its feature with the FeatureAccess attribute; the
    /// section headers 9 Institution and 10 My Account have no controller.
    /// </summary>
    public enum InstitutionFeature
    {
        /// <summary>The dashboard (menu "Dashboard", phase IN3).</summary>
        Dashboard = 1,

        /// <summary>The institution's own fields (menu "Institution Profile", phase IN3).</summary>
        InstitutionProfile = 2,

        /// <summary>The staff and Can Sign In (menu "Staff", phase IN3).</summary>
        Staff = 3,

        /// <summary>The documents (menu "Documents", phase IN3).</summary>
        Documents = 4,

        /// <summary>The institution's job roles (menu "Job Roles", IN32, phase IN3).</summary>
        JobRoles = 5,

        /// <summary>The compliance renewals (menu "Compliance Renewals", IN29, phase IN5).</summary>
        ComplianceRenewals = 6,

        /// <summary>The signed-in account's own profile (menu "My Profile").</summary>
        MyProfile = 7,

        /// <summary>The signed-in account's password change (menu "Change Password").</summary>
        ChangePassword = 8,

        /// <summary>The Safe Environment tab of Staff Details (grantable, no sidebar entry; script 685, phase IN5).</summary>
        SafeEnvironment = 11,

        /// <summary>The Licences And Certifications and Catechist Certification tabs of Staff Details (grantable, no sidebar entry; script 685, phase IN5).</summary>
        Credentials = 12
    }

    /// <summary>
    /// The access an account has to a feature (Institution.ModuleRight.AccessRight and the effective right of Institution.usp_ModuleRight_Manage). The values are stored and never change.
    /// </summary>
    public enum AccessRight
    {
        /// <summary>No access: the feature is not in the menu and every action answers Forbidden.</summary>
        Deny = 0,

        /// <summary>Read and change (Manage).</summary>
        ReadWrite = 1,

        /// <summary>Read only (View): actions that change data answer Forbidden.</summary>
        ReadOnly = 2
    }

    /// <summary>
    /// What FeatureAccessFilter asks AuthenticationService.CheckFeatureAccessAsync before an action: the feature and whether the action changes data.
    /// </summary>
    public sealed class FeatureAccessRequest
    {
        /// <summary>Gets or sets the feature of the action.</summary>
        public InstitutionFeature Feature { get; set; }

        /// <summary>Gets or sets a value indicating whether the action changes data (it then needs Read/Write).</summary>
        public bool RequiresWrite { get; set; }
    }
}
