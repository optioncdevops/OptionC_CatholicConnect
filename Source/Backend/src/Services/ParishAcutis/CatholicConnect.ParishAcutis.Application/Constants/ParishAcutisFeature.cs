namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// The features of the Acutis portal a right is granted on: the ids of ParishAcutis.ModuleFeature (seeded by
    /// Source/Database/2.Script/020_ParishAcutis_ModuleFeature.sql). The values are stored in ParishAcutis.ModuleRight and never change.
    /// A controller names its feature with the FeatureAccess attribute.
    /// </summary>
    public enum ParishAcutisFeature
    {
        /// <summary>The diocese screens (menu "Diocese").</summary>
        Diocese = 3,

        /// <summary>The parish screens (menu "Parish").</summary>
        Parish = 4,

        /// <summary>The Acutis user screens (menu "User Details").</summary>
        UserDetails = 5,

        /// <summary>The user rights screen (menu "User Rights").</summary>
        UserRights = 7,

        /// <summary>The data acquisition screens (menu "Data Acquisition").</summary>
        DataAcquisition = 8,

        /// <summary>The liturgy calendar screens (menu "Liturgy Calendar").</summary>
        LiturgyCalendar = 9,

        /// <summary>The CFR data sync screen (menu "CFR Sync", script 603): one page with a Diocese and a Parish switch; both controllers use this one right. Id 11 (the former "CFR Sync - Parish") is retired and never reused.</summary>
        CfrSync = 10,

        /// <summary>The congregation master screens (menu "Congregations", script 482; ids 10 and 11 of script 463 now belong to CFR Sync).</summary>
        Congregations = 12,

        /// <summary>The review of the dioceses' congregation requests (menu "Congregation Requests", script 482).</summary>
        CongregationRequests = 13,

        /// <summary>The Donor and Event organisations, moved from the Donor SuperAdmin (menu "Organizations", script 578; data in optionccom_ed).</summary>
        Organizations = 14,

        /// <summary>The Donor and Event access of each organisation, moved from the Donor SuperAdmin (menu "Organization Access Rights", script 579).</summary>
        OrganizationAccessRights = 15,

        /// <summary>The queue of the automatic CFR sync of the parishes (menu "CFR Sync Queue", script 601): shows what waits or failed and lets a user queue a parish again.</summary>
        CfrSyncQueue = 16,

        /// <summary>The Role Details page of the Acutis portal (script 636): add, rename and delete the roles that the User Details and User Rights pages use.</summary>
        Roles = 17,

        /// <summary>The seminaries of every diocese and congregation (menu "Seminaries", script 637): list, add with the first Administrator, edit, activate or deactivate and transfer ownership.</summary>
        Seminaries = 18,
        /// <summary>The platform admin's read-only list of the institutions of every diocese (menu "Institutions", script 836; on dev 17 is Role Details, 18 Seminaries (and the AI Integration group), 19 to 22 the AI pages; Institutions phase IN4).</summary>
        Institutions = 23
    }

    /// <summary>
    /// The access a role has to a feature (ParishAcutis.ModuleRight.AccessRight). The values are stored and never change.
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
