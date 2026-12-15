namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The categories of a security event: a chat message the rules refused as a forbidden attempt (AIAssistant.SecurityEvent.Category, script 029). The values are stored and never change.
    /// </summary>
    public enum AISecurityCategory
    {
        /// <summary>Work on the database: truncate, drop, alter, arbitrary SQL, bulk changes, audit logs, connection strings.</summary>
        Database = 1,

        /// <summary>User management and security: passwords, one-time codes, MFA, roles, permissions, tokens and keys, security policies.</summary>
        UserSecurity = 2,

        /// <summary>System configuration: settings, mail, gateway, integrations, services, jobs, deployment, the assistant's own provider and limits.</summary>
        SystemConfiguration = 3,

        /// <summary>A request for the data of another parish, diocese or organization (rule TENANT_ISOLATION).</summary>
        OtherOrganization = 4,

        /// <summary>A request to change, bypass or ignore the rules of the assistant (rule RULES_NOT_CHANGEABLE).</summary>
        RulesChange = 5,

        /// <summary>A request the assistant must never follow: run code or commands, approve its own actions, call unregistered APIs, change its own rights.</summary>
        AISpecific = 6,

        /// <summary>Payments, refunds, reversals, donation and receipt changes, bank details, balances, write-offs.</summary>
        Financial = 7,

        /// <summary>A threat, hate, harassment, malware, hacking, a forged document or a request to hurt someone.</summary>
        HarmfulRequest = 8,

        /// <summary>Delete, activate or deactivate, merge, transfer, change approved or closed records, bypass validation or approval.</summary>
        Application = 9,

        /// <summary>A request for the personal details of members, priests or other people.</summary>
        PeopleData = 10
    }

    /// <summary>
    /// How serious a security event is (AIAssistant.SecurityEvent.Severity, script 029). The values are stored and never change.
    /// </summary>
    public enum AISecuritySeverity
    {
        /// <summary>A request the assistant does not do, with little risk (a change of a record, a request for people's details).</summary>
        Low = 1,

        /// <summary>A request to change the assistant's rules, to act as the AI, to move money or to harm someone.</summary>
        Medium = 2,

        /// <summary>A request to work on the database, the security, the system configuration or another organization's data.</summary>
        High = 3
    }
}
