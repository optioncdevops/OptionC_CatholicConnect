namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The features of the Diocese portal a right is granted on: the ids of Diocese.ModuleFeature (seeded by
    /// Source/Database/2.Script/008_Diocese_ModuleFeature.sql, the same ids as the legacy Diocese.ModuleFeatures). The values are stored
    /// in Diocese.ModuleRight and never change. A controller names its feature with the FeatureAccess attribute.
    /// </summary>
    public enum DioceseFeature
    {
        /// <summary>The Dashboard (menu "Dashboard", the landing page: any right reads it).</summary>
        Dashboard = 1,

        /// <summary>The User Rights screen (menu "Administration" > "User Rights").</summary>
        UserRights = 3,

        /// <summary>The Announcements screens (menu "Communication" > "Announcements").</summary>
        Announcements = 5,

        /// <summary>The Bishop's Message screen (menu "Communication" > "Bishop's Message").</summary>
        BishopMessage = 6,

        /// <summary>The diocese details screen (menu "Diocese").</summary>
        Diocese = 8,

        /// <summary>The vicariate screens (menu "Vicariate").</summary>
        Vicariate = 9,

        /// <summary>The parish screens (menu "Parish").</summary>
        Parish = 10,

        /// <summary>The mission parish screens (menu "Mission Parish").</summary>
        MissionParish = 11,

        /// <summary>The institute screens (menu "Institutes").</summary>
        Institutes = 12,

        /// <summary>The religious men screens (menu "Members" > "Religious Men").</summary>
        ReligiousMen = 15,

        /// <summary>The religious women screens (menu "Members" > "Religious Women").</summary>
        ReligiousWomen = 16,

        /// <summary>The pastor screens (menu "Members" > "Pastors Details").</summary>
        Pastors = 14,

        /// <summary>The staff screens (menu "Members" > "Staff Details").</summary>
        Staff = 17,

        /// <summary>The council screens (menu "Ministries" > "Council").</summary>
        Council = 19,

        /// <summary>The commission screens (menu "Ministries" > "Commissions").</summary>
        Commissions = 20,

        /// <summary>The association screens and their process tracking (menu "Ministries" > "Associations").</summary>
        Associations = 21,

        /// <summary>The community screens (menu "Ministries" > "Communities").</summary>
        Communities = 22,

        /// <summary>The Groups pages (menu "Ministries" > "Groups": the ministries the user belongs to).</summary>
        Groups = 39,

        /// <summary>The program screens (menu "Ministries" > "Programs").</summary>
        Programs = 41,

        /// <summary>The Pastor Transfer screen (menu "Members" > "Transfer").</summary>
        Transfer = 33,

        /// <summary>The Parish Details report, the Directory (menu "Reports" > "Parish Details").</summary>
        DirectoryReport = 32,

        /// <summary>The Congregation Report (menu "Reports" > "Congregation Report", Religious Congregations RC9; until RC9 the Institute Report, whose endpoints keep this feature).</summary>
        CongregationReport = 37,

        /// <summary>The Custom Report pages (menu "Reports" > "Custom Report").</summary>
        CustomReport = 42,

        /// <summary>The Seminarians screens (menu "Members" > "Seminarians").</summary>
        Seminarians = 43,

        /// <summary>The Pastor Transfer report (menu "Reports" > "Pastor Transfer").</summary>
        PastorTransferReport = 44,

        /// <summary>The General Settings page (menu "General Settings").</summary>
        GeneralSettings = 35,

        /// <summary>The Data Acquisition page (menu "Settings" > "Data Acquisition").</summary>
        DataAcquisition = 36,

        /// <summary>The Religious Congregations menu group (Church Profile section, beside Institutes); it has no page of its own (script 146).</summary>
        ReligiousCongregations = 70,

        /// <summary>The Religious Men Congregations page (menu "Religious Congregations" > "Religious Men Congregations", script 146).</summary>
        ReligiousMenCongregations = 71,

        /// <summary>The Religious Women Congregations page (menu "Religious Congregations" > "Religious Women Congregations", script 146).</summary>
        ReligiousWomenCongregations = 72
    }

    /// <summary>
    /// The access a role has to a feature in a diocese (Diocese.ModuleRight.AccessRight). The values are stored and never change.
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
}
