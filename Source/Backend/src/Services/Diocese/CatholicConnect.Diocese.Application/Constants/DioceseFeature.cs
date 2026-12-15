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

        /// <summary>The cluster screens (menu "Cluster": groups of parishes around a main parish).</summary>
        Cluster = 11,

        /// <summary>The institute screens (menu "Institutes").</summary>
        Institutes = 12,

        /// <summary>The religious men screens (menu "Members" > "Religious Orders Men", script 898).</summary>
        ReligiousMen = 15,

        /// <summary>The religious women screens (menu "Members" > "Religious Orders Women", script 898).</summary>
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

        /// <summary>The Religious Congregations menu group (Church Profile section, beside Institutes); it has no page of its own (script 464).</summary>
        ReligiousCongregations = 70,

        /// <summary>The Religious Men Congregations page (menu "Religious Congregations" > "Religious Men Congregations", script 464).</summary>
        ReligiousMenCongregations = 71,

        /// <summary>The Religious Women Congregations page (menu "Religious Congregations" > "Religious Women Congregations", script 464).</summary>
        ReligiousWomenCongregations = 72,

        /// <summary>The Institutions page (menu "Institutions", the institution register of phase IN0, script 626).</summary>
        Institutions = 73,
        /// <summary>The diocese's seminaries (menu "Seminaries", script 626): Add Seminary, Edit, Activate / Deactivate, and the seminaries standing in the diocese (read only).</summary>
        Seminaries = 74,

        /// <summary>The Institutions report (menu "Reports" > "General Reports" > "Institutions", Institutions phase IN4, script 832).</summary>
        InstitutionReport = 75,

        /// <summary>The Report Settings page (menu "Report Settings", script 910): the diocese's certificate templates and the ones set for all its parishes.</summary>
        ReportSettings = 76,

        /// <summary>The U.S. Diocese Directory of the legacy school system (menu "Diocese" > "Diocese Directory").</summary>
        DioceseDirectory = 45,

        /// <summary>The Catholic school list and details of the legacy school system (menu "Catholic Schools" > "Catholic Schools").</summary>
        CatholicSchools = 47,

        /// <summary>The staff, student, parent and alumni contacts of a Catholic school (menu "Catholic Schools" > "Catholic School Directory").</summary>
        CatholicSchoolDirectory = 48,

        /// <summary>The student search across the schools that share data (menu "Catholic Schools" > "Student Search").</summary>
        StudentSearch = 49,

        /// <summary>The list of every ministry body of the diocese, all kinds (menu "Ministries" > "Ministries").</summary>
        Ministries = 50,

        /// <summary>The notifications sent to schools and parishes (menu "Communication" > "Notification").</summary>
        Notification = 51,

        /// <summary>The data requests sent to the schools and their submissions (menu "Communication" > "Data Request").</summary>
        DataRequest = 52,

        /// <summary>The school groups (menu "Administration" > "School Group List").</summary>
        SchoolGroups = 53,

        /// <summary>The files shared with the schools (menu "Administration" > "File Library").</summary>
        FileLibrary = 54,

        /// <summary>The training events and the PD certification periods (menu "Administration" > "Training").</summary>
        Training = 55,

        /// <summary>The scholarship program: students, donors, files and uploads (menu "Administration" > "Scholarships").</summary>
        Scholarships = 56,

        /// <summary>The school reports, the school days approval and the ad hoc reports (menu "Reports" > "School Reports").</summary>
        SchoolReports = 58,

        /// <summary>The news of the diocese, targeted to its parishes and roles (menu "Communication" > "News", script 158; shared DPCommon service).</summary>
        News = 59,

        /// <summary>The Diocese Calendar page (menu "Diocese Calendar", the Month view of the diocese events): a read right on it also reads the event calendar, an event and its files.</summary>
        DioceseCalendar = 40,

        /// <summary>The events of the diocese, targeted to its parishes and roles (menu "Communication" > "Events", script 161; shared DPCommon service).</summary>
        Events = 60,

        /// <summary>The newsletters of the diocese, targeted to its parishes and roles (menu "Communication" > "Newsletter", script 163; shared DPCommon service).</summary>
        Newsletter = 61,

        /// <summary>The circulars of the diocese, targeted to its parishes and roles, with the acknowledgment report (menu "Communication" > "Circulars", script 165; shared DPCommon service).</summary>
        Circulars = 62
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
