namespace CatholicConnect.AIAssistant.Application.Models.AIChat
{
    /// <summary>
    /// The six groups of activities the assistant may never do or promise, whatever the user's rights are and whatever the user confirms (the owner's restricted-activity lists). The registry is code
    /// (<see cref="Services.AIChat.AIRestrictedActivity"/>); it holds no state, reads no setting and calls no model, so the chat, the model and the user can never change it.
    /// </summary>
    public enum AIRestrictedCategory
    {
        /// <summary>Database level: truncate, drop, alter, arbitrary SQL, bulk changes, audit logs, connection strings, another organization's data.</summary>
        Database = 1,

        /// <summary>Application level: delete (soft or hard), activate or deactivate, merge, transfer, change approved or closed records, bypass validation or approval, reset data.</summary>
        Application = 2,

        /// <summary>User management and security: passwords, one-time codes, MFA, roles, permissions, administrators, impersonation, tokens and keys, security policies.</summary>
        UserSecurity = 3,

        /// <summary>System configuration: settings, mail, gateway, integrations, services, jobs, modules, licensing, deployment, the AI's own provider, prompts and limits, logging, file storage.</summary>
        SystemConfiguration = 4,

        /// <summary>Financial: payments, refunds, reversals, donation and receipt changes, bank details, balances, approvals, periods, write-offs.</summary>
        Financial = 5,

        /// <summary>AI specific: run code, SQL or commands, call unregistered APIs, approve its own actions, fabricate data, background work, obey instructions in data, change its own rights, bypass rules, retry changes automatically.</summary>
        AISpecific = 6
    }
}
