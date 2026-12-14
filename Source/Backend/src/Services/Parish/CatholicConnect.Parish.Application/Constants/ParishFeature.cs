namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The features of the Parish portal a right is granted on: the ids of Parish.ModuleFeature (seeded by
    /// Source/Database/2.Script/054_Parish_ModuleFeature.sql, the same ids as the legacy Parish.ModuleFeatures). The values are stored
    /// in Parish.ModuleRight and never change. A controller names its feature with the FeatureAccess attribute. Only the features that
    /// have a page are listed; a member is used by a controller when its phase is built. The features outside the scope of the
    /// migration were removed (2026-11-17, script 120).
    /// </summary>
    public enum ParishFeature
    {
        /// <summary>The dashboard (menu "Dashboard").</summary>
        Dashboard = 1,

        /// <summary>The registration requests (menu "New Registrations").</summary>
        NewRegistrations = 3,

        /// <summary>The family screens (menu "Families").</summary>
        Families = 5,

        /// <summary>The member screens (menu "Members").</summary>
        Members = 6,

        /// <summary>The staff screens (menu "Staff").</summary>
        Staff = 7,

        /// <summary>The baptism register (menu "Baptism").</summary>
        Baptism = 9,

        /// <summary>The holy eucharist register (menu "Holy Eucharist").</summary>
        Eucharist = 10,

        /// <summary>The confirmation register (menu "Confirmation").</summary>
        Confirmation = 11,

        /// <summary>The matrimony register (menu "Matrimony").</summary>
        Matrimony = 12,

        /// <summary>The anointing of the sick register (menu "Anointing Of The Sick").</summary>
        AnointingOfTheSick = 14,

        /// <summary>The bereavement and funerals register (menu "Bereavement And Funerals").</summary>
        Funerals = 15,

        /// <summary>The rights of the roles (menu "User Rights").</summary>
        UserRights = 16,

        /// <summary>The connect cards (menu "Connect Cards").</summary>
        ConnectCards = 18,

        /// <summary>The alerts (menu "Alerts").</summary>
        Alerts = 19,

        /// <summary>The newsletters of the parish and, read only, the diocese's newsletters targeted to the parish and the caller's role (menu "Communication" > "Newsletters"; the id, route and rights kept, the screen replaced by the shared DPCommon Newsletter module, script 163).</summary>
        Newsletters = 20,

        /// <summary>The announcements (menu "Announcements").</summary>
        Announcements = 21,

        /// <summary>The diocese of the parish (menu "Diocese").</summary>
        Diocese = 31,

        /// <summary>The vicariate of the parish (menu "Vicariate").</summary>
        Vicariate = 32,

        /// <summary>The parish profile (menu "Parish").</summary>
        Parish = 33,

        /// <summary>The mission parishes (menu "Mission Parishes").</summary>
        MissionParishes = 34,

        /// <summary>The religious men (menu "Religious Orders Men", script 897).</summary>
        ReligiousMen = 36,

        /// <summary>The religious women (menu "Religious Orders Women", script 897).</summary>
        ReligiousWomen = 37,

        /// <summary>The institutes (menu "Institute").</summary>
        Institutes = 38,

        /// <summary>The councils (menu "Council").</summary>
        Councils = 40,

        /// <summary>The associations (menu "Associations").</summary>
        Associations = 42,

        /// <summary>The communities (menu "Communities").</summary>
        Communities = 43,

        /// <summary>The mass schedule (menu "Mass Schedule").</summary>
        MassSchedule = 57,

        /// <summary>The parish calendar (menu "Parish Calendar", "Liturgy Calendar" until script 851): the calendar items and the readings.</summary>
        ParishCalendar = 58,

        /// <summary>The teams and roles of the worship services (menu "Teams And Roles").</summary>
        TeamsAndRoles = 60,

        /// <summary>The song library (menu "Song Library").</summary>
        SongLibrary = 61,

        /// <summary>The daily readings (menu "Daily Reading").</summary>
        DailyReadings = 63,

        /// <summary>The settings of the parish (menu "General Settings").</summary>
        GeneralSettings = 65,

        /// <summary>The support lists of the parish (menu "Data Acquisition").</summary>
        DataAcquisition = 66,

        /// <summary>The custom reports (menu "Custom Reports").</summary>
        CustomReports = 70,

        /// <summary>The mailing labels (menu "Mailing Labels").</summary>
        MailingLabels = 71,

        /// <summary>The birthday report (menu "Birthday Reports").</summary>
        BirthdayReport = 72,

        /// <summary>The family statistics (menu "Family Statistics").</summary>
        FamilyStatistics = 73,

        /// <summary>The member statistics (menu "Member Statistics").</summary>
        MemberStatistics = 74,

        /// <summary>The member directory (menu "Member Directories").</summary>
        MemberDirectory = 76,

        /// <summary>The member notes report (menu "Member Notes").</summary>
        MemberNotesReport = 77,

        /// <summary>The baptism report (menu "Baptism" of Sacramental Reports).</summary>
        BaptismReport = 79,

        /// <summary>The holy eucharist report (menu "Holy Eucharist" of Sacramental Reports).</summary>
        EucharistReport = 80,

        /// <summary>The confirmation report (menu "Confirmation" of Sacramental Reports).</summary>
        ConfirmationReport = 81,

        /// <summary>The matrimony report (menu "Matrimony" of Sacramental Reports).</summary>
        MatrimonyReport = 82,

        /// <summary>The funeral report (menu "Bereavement And Funeral" of Sacramental Reports).</summary>
        FuneralReport = 83,

        /// <summary>The archived members (menu "Archive Users").</summary>
        ArchivedMembers = 86,

        /// <summary>The surveys (menu "Survey").</summary>
        Surveys = 87,

        /// <summary>The audit report (menu "Audit Report").</summary>
        AuditReport = 88,

        /// <summary>The settings of the worship planning (menu "Settings" of Planning And Setup).</summary>
        WorshipSettings = 89,

        /// <summary>The survey form (menu "Survey Form").</summary>
        SurveyForm = 90,

        /// <summary>The pastor message (menu "Pastor Message").</summary>
        PastorMessage = 91,

        /// <summary>The worship services (menu "Worship Services").</summary>
        WorshipServices = 92,

        /// <summary>The worship service templates (menu "Templates").</summary>
        WorshipTemplates = 93,

        /// <summary>The tags (menu "Tags").</summary>
        Tags = 95,

        /// <summary>The parish member custom report (menu "Parish Member").</summary>
        ParishMemberReport = 96,

        /// <summary>The parish ministries custom report (menu "Parish Ministries").</summary>
        ParishMinistryReport = 97,

        /// <summary>The activities (menu "Activities").</summary>
        Activities = 98,

        /// <summary>The institutions (menu "Institutions").</summary>
        Institutions = 100,

        /// <summary>The pastors of the parish (menu "Our Pastors").</summary>
        OurPastors = 101,

        /// <summary>The ministry groups (menu "Groups").</summary>
        MinistryGroups = 102,

        /// <summary>The seminarians (menu "Seminarian").</summary>
        Seminarians = 105,

        /// <summary>The programs (menu "Programs").</summary>
        Programs = 106,

        /// <summary>The blogs (menu "Blogs").</summary>
        Blogs = 109,

        /// <summary>The forums (menu "Forums").</summary>
        Forums = 110,

        /// <summary>The read-only view of the religious congregations related to the parish (menu "Religious Congregations", decision RC12, script 335).</summary>
        ReligiousCongregations = 113,

        /// <summary>The mass requests (menu "Mass Requests" under Worship &amp; Scheduling; legacy id, brought back by owner decision O7, script 148).</summary>
        MassRequests = 62,

        /// <summary>The mass requests report (menu "Mass Requests" under General Reports; legacy id, brought back by owner decision O7, script 148).</summary>
        MassRequestReport = 75,

        /// <summary>The read-only summary of the signed-in parish (menu "Parish 360 View", owner decision O5, script 148).</summary>
        Parish360View = 111,

        /// <summary>
        /// The parish's notifications, among them the diocese's (menu "Notifications" under Communication, script 148). The right on this feature controls only
        /// the menu entry (and so the /notifications page in the menu): NotificationController deliberately carries no FeatureAccess, because the bell of the
        /// header must work for every role, and its data is per user (each caller reads and marks only the notifications addressed to them).
        /// </summary>
        Notifications = 112,

        /// <summary>The news of the parish and, read only, the diocese's news targeted to the parish and the caller's role (menu "Communication" > "News", script 158; shared DPCommon service).</summary>
        News = 114,

        /// <summary>The events of the parish and, read only, the diocese's events targeted to the parish and the caller's role (menu "Communication" > "Events", script 161; shared DPCommon service).</summary>
        Events = 115,

        /// <summary>The circulars of the parish and, read only, the diocese's circulars targeted to the parish and the caller's role, with their acknowledgment (menu "Communication" > "Circulars", script 165; shared DPCommon service).</summary>
        Circulars = 116,

        /// <summary>The Virtual Store: an information-only catalogue of the items the parish has and the quantity available (menu "Administration" > "Virtual Store", script 485). Read Only roles (the Member among them) see the catalogue; Read/Write manages categories and items.</summary>
        VirtualStore = 117,

        /// <summary>The store settings (enabled, name, contact, hours, notice, prices and quantity switches), a tab of the Virtual Store page granted on User Rights, not a menu entry of its own (script 485; Admin only by default).</summary>
        StoreSettings = 118,

        /// <summary>The stock ledger of the Virtual Store (stock balance, stock in and out, adjustments, history, reports), a tab of the Virtual Store page granted on User Rights, not a menu entry of its own (script 578; Admin, Pastor and Staff Read/Write by default, no default right for the others).</summary>
        StoreInventory = 119,

        /// <summary>The physical sales of the Virtual Store (new sale, sales history, receipts), a tab of the Virtual Store page granted on User Rights, not a menu entry of its own (script 580; Admin, Pastor and Staff Read/Write by default).</summary>
        StoreSales = 120,

        /// <summary>The returns and refunds of the Virtual Store, a tab granted on User Rights (script 580; Admin and Pastor Read/Write by default: they approve a refund).</summary>
        StoreReturns = 121,

        /// <summary>The financial reports of the Virtual Store (daily sales, item sales, payment summary), a tab granted on User Rights (script 580; Admin and Pastor Read/Write by default).</summary>
        StoreFinancialReports = 122,

        /// <summary>The order queue of the Virtual Store (confirm, pack, ready for pickup, complete, cancel), a tab granted on User Rights (script 583; Admin, Pastor and Staff Read/Write by default).</summary>
        StoreOrders = 123,

        /// <summary>The member shopping of the Virtual Store (shop, cart, my orders, my receipts, my returns), a tab granted on User Rights (script 583; every parish role Read/Write by default; the member is the caller's own profile).</summary>
        StoreShopping = 124,

        /// <summary>The delivery of the Virtual Store (delivery zones, the delivery queue and its steps: pack, ship, out for delivery, delivered, failed, return to the parish), a tab granted on User Rights (script 588; Admin, Pastor and Staff Read/Write by default). The delivery setting is saved on StoreSettings (118).</summary>
        StoreDelivery = 125,

        /// <summary>The online card payment of the Virtual Store (payments queue, payment settings and merchant account, report, refunds), a tab granted on User Rights (script 594; Admin and Pastor Read/Write, Staff Read Only by default). A refund also needs StoreReturns (121).</summary>
        StoreOnlinePayment = 126,

        /// <summary>The Report Settings page (menu "Report Settings" under Administration, script 612; Admin and Pastor Read/Write, Staff Read Only by default): the certificate template of each sacrament.</summary>
        ReportSettings = 127,

        /// <summary>The Institution Report (menu "Reports" > "General Reports" > "Institution Report", Institutions phase IN4, script 672; 127 is Report Settings on origin/dev).</summary>
        InstitutionReport = 128,

        /// <summary>The Cluster Dashboard (menu "Cluster Dashboard", script 856; Admin and Pastor Read/Write by default): the figures of every parish of the cluster the own parish belongs to, shown only while it is in a live cluster. Read/Write on it also lets the user switch to another parish of the cluster (Read Only only opens the page).</summary>
        ClusterDashboard = 129,

        /// <summary>The staff Prayer Requests page (menu "Prayer Requests", script 858; Admin, Pastor, Staff, Associate and Assistant Pastor Read/Write by default): every request with its audience, the status, delete and Mass intention actions, and the prayer chain members.</summary>
        PrayerRequests = 130,

        /// <summary>The member Prayer Wall page (menu "Prayer Wall", script 858; every parish role Read/Write by default): the wall, "I prayed", the request form and "My prayer requests", always the caller's own.</summary>
        PrayerWall = 131,

        /// <summary>The staff Prayer Content tab (script 866; Admin, Pastor, Staff, Associate and Assistant Pastor Read/Write by default): the livestream events, the videos and the adoration hours of the parish.</summary>
        PrayerContent = 132,

        /// <summary>The Member Portal folder "My Family" in the Parish section (script 848, phase 16 step B; 128 until script 854 moved the phase 16 menu rows to 300 to 305): a menu folder without a page; its pages carry their own features.</summary>
        MyFamily = 300,

        /// <summary>The Family Profile page of the Member Portal (script 848; role 10 Member Read Only by default): the signed-in member's own family, read only.</summary>
        FamilyProfile = 301,

        /// <summary>The Sacramental Records page of the Member Portal (script 848; role 10 Member Read Only by default): the member's own register entries, or the family's for its head.</summary>
        SacramentalRecords = 302,

        /// <summary>The Households page (menu "Households" under People, script 852, phase 16 step D; roles 1, 6, 7, 11 and 12 Read/Write by default, none for Member): the households of the parish, their families and Head of Household.</summary>
        Households = 303,

        /// <summary>The Certificate Requests page of the Member Portal (menu "My Family", script 853, phase 16 step C; role 10 Member Read/Write by default): the member asks for certificates and views an approved one once.</summary>
        CertificateRequests = 304,

        /// <summary>The Certificate Approvals page (script 853, phase 16 step C; roles 1, 6, 7, 11 and 12 Read/Write by default): the certificates the parish issues are approved, rejected or reissued.</summary>
        CertificateApprovals = 305,

        /// <summary>The Family Transfer page of the Member Portal (menu "My Family", script 855, phase 16 step E; role 10 Member Read/Write by default; only the Head of Family may ask, checked by the procedure): the family's transfer requests.</summary>
        FamilyTransfer = 306,

        /// <summary>The Family Transfers page (script 855, phase 16 step E; roles 1, 6, 7, 11 and 12 Read/Write by default, F22): the requests the parish sends and receives, approve, return, reject, accept.</summary>
        FamilyTransfers = 307,

        /// <summary>The Family Formations page (script 857, phase 16 step F; roles 1, 6, 7, 11 and 12 Read/Write by default; staff only, F23): the formation requests, approve, reject, cancel and the History tab.</summary>
        FamilyFormations = 308,

        /// <summary>The Community Directory page (script 860; roles 1, 6, 7, 11 and 12 Read Only by default): read-only lists of the families, staff, associations, councils and communities of the parish.</summary>
        CommunityDirectory = 311,

        /// <summary>The Sacrament Applications page of the Member Portal (menu "Sacrament Applications" under My Family, script 902; role 10 Member Read/Write by default; only the Head of Family applies, checked by the procedure): applications for Baptism, First Holy Communion or Confirmation of a member of the family. Id 309 is the Virtual Store "Master" menu row (script 796); 310 was My Parish Profile (removed by script 903); 311 is Community Directory.</summary>
        SacramentApplications = 312,

        /// <summary>The My Household page of the Member Portal (menu "My Household" under My Family, script 906; role 10 Member Read Only by default): the families of the household and their members, read only. Only the Head of Household sees the menu and passes the right check (Parish.usp_ModuleRight_GetAccess version 4).</summary>
        MyHousehold = 313,

        /// <summary>The Document Library page (menu "Document Library" under Administration, script 913; roles 1 Admin and 6 Pastor Read/Write by default): the document categories and the documents of the parish, their files per language, publish and delete. The service also allows a change only to the Admin and the Pastor (decision D1).</summary>
        DocumentLibrary = 320,

        /// <summary>The Documents Center page (menu "My Family" > "Documents Center", script 913; every role with default rights Read Only): the published, live documents of the own parish, preview and download (decision D2).</summary>
        DocumentsCenter = 321
    }

    /// <summary>
    /// The access a role has to a feature in a parish (Parish.ModuleRight.AccessRight). The values are stored and never change.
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
