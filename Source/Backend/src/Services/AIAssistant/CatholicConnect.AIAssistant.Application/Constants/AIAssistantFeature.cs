namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The AI Integration pages of the Acutis menu (ParishAcutis.ModuleFeature.Id, seeded by scripts 013 and 027 of Source/Database/AIAssistant; the FAQ page, 26, by a later script). The values are stored and never change.
    /// The group row 19 "AI Integration" has no route and needs no right.
    /// </summary>
    public enum AIAssistantFeature
    {
        /// <summary>The AI Customers page: the dioceses and parishes with the module, their settings and users (menu "AI Customers").</summary>
        Customers = 20,

        /// <summary>The AI Usage page: usage and token balances (menu "AI Usage").</summary>
        Usage = 21,

        /// <summary>The AI Keys page: platform and client keys. Entering a key is its own right (menu "AI Keys").</summary>
        Keys = 22,

        /// <summary>The AI Providers and Models page (menu "AI Providers &amp; Models").</summary>
        Providers = 28,

        /// <summary>The AI Knowledge page: review, edit and publish the knowledge catalog of each portal (menu "AI Knowledge", script 027).</summary>
        Knowledge = 24,

        /// <summary>The AI Rules page: the guardrail rules, the locked baseline and the staff rules (menu "AI Rules", script 027).</summary>
        Rules = 25,

        /// <summary>The AI FAQ page: the FAQ answer store and the top questions (menu "AI FAQ", script 025).</summary>
        Faq = 26,

        /// <summary>The AI Settings page: the tuning values of the AI chat kept in the database (menu "AI Settings", script 073).</summary>
        Settings = 27,

        /// <summary>The AI Security page: the messages the assistant refused as not allowed and recorded, for staff to review (menu "AI Security", script 030).</summary>
        Security = 29,

        /// <summary>The AI Customer Report page: every AI customer with its switch, users, tokens, key limit and last use in a date range (menu "AI Customer Report", script 033).</summary>
        CustomerReport = 30,

        /// <summary>The AI Feedback page: the thumbs the chat answers received, and the questions they taught the FAQ (menu "AI Feedback", script 033).</summary>
        Feedback = 31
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
