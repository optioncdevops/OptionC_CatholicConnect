namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The ReasonCode of AIAssistant.usp_Access_Resolve (script 011): why a portal user may or may not use the assistant now; the first failure wins. The values are fixed by the procedure.
    /// </summary>
    public enum AIAssistantReason
    {
        /// <summary>The user may use the assistant.</summary>
        Ok = 0,

        /// <summary>The diocese or parish has no AI account.</summary>
        NoAccount = 1,

        /// <summary>The account is switched off (a parish's own disabled account opts the parish out).</summary>
        Disabled = 2,

        /// <summary>The user is not allowed on the account.</summary>
        UserNotAllowed = 3,

        /// <summary>The account has no key to use.</summary>
        NoKey = 4,

        /// <summary>The key is invalid or expired and there is no fallback.</summary>
        KeyInvalid = 5,

        /// <summary>The token limit of the key is used up (the balance of the key limit is below the reserve): the assistant is available, the chat shows the limit message.</summary>
        LimitReached = 6,

        // 7 was NoBudget: RETIRED (script 054, no account-level token budget exists any more; a key with no limit never blocks). The number is never returned and never reused.

        /// <summary>The key's provider has no usable model.</summary>
        NoModel = 8
    }
}
