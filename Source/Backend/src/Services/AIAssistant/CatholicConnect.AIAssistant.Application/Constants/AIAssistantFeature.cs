namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The AI Integration pages of the Acutis menu (ParishAcutis.ModuleFeature.Id, seeded by script 013 of Source/Database/AIAssistant). The values are stored and never change.
    /// The group row 18 "AI Integration" has no route and needs no right.
    /// </summary>
    public enum AIAssistantFeature
    {
        /// <summary>The AI Customers page: the dioceses and parishes with the module, their settings and users (menu "AI Customers").</summary>
        Customers = 19,

        /// <summary>The AI Usage page: usage and token balances (menu "AI Usage").</summary>
        Usage = 20,

        /// <summary>The AI Keys page: platform and client keys. Entering a key is its own right (menu "AI Keys").</summary>
        Keys = 21,

        /// <summary>The AI Providers and Models page (menu "AI Providers &amp; Models").</summary>
        Providers = 22
    }

    /// <summary>
    /// The access an Acutis role has to a feature (ParishAcutis.ModuleRight.AccessRight, read by AIAssistant.usp_StaffAccess_Check). The values are stored and never change.
    /// </summary>
    public enum AccessRight
    {
        /// <summary>No access: every action answers Forbidden.</summary>
        Deny = 0,

        /// <summary>Read and change.</summary>
        ReadWrite = 1,

        /// <summary>Read only: actions that change data answer Forbidden.</summary>
        ReadOnly = 2
    }
}
