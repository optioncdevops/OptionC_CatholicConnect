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

        /// <summary>The CFR data sync screen of the dioceses (menu "CFR Sync - Diocese"): pushes the dioceses and their users to CFR.</summary>
        CfrSyncDiocese = 10,

        /// <summary>The CFR data sync screen of the parishes (menu "CFR Sync - Parish"): pushes the parishes, missions and their users to CFR.</summary>
        CfrSyncParish = 11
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
