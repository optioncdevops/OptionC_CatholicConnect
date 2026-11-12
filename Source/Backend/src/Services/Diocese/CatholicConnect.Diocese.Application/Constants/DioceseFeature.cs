namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The features of the Diocese portal a right is granted on: the ids of Diocese.ModuleFeature (seeded by
    /// Source/Database/2.Script/008_Diocese_ModuleFeature.sql, the same ids as the legacy Diocese.ModuleFeatures). The values are stored
    /// in Diocese.ModuleRight and never change. A controller names its feature with the FeatureAccess attribute.
    /// </summary>
    public enum DioceseFeature
    {
        /// <summary>The diocese details screen (menu "Diocese").</summary>
        Diocese = 8,

        /// <summary>The vicariate screens (menu "Vicariate").</summary>
        Vicariate = 9,

        /// <summary>The parish screens (menu "Parish").</summary>
        Parish = 10,

        /// <summary>The mission parish screens (menu "Mission Parish").</summary>
        MissionParish = 11,

        /// <summary>The religious men (menu "Religious Men").</summary>
        ReligiousMen = 15,

        /// <summary>The religious women (menu "Religious Women").</summary>
        ReligiousWomen = 16,

        /// <summary>The seminarians (menu "Seminarians").</summary>
        Seminarians = 43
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
