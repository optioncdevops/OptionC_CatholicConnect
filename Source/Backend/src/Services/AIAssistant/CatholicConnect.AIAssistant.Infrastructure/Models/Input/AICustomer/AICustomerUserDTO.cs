namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomer
{
    /// <summary>
    /// The account every AI Customer user input names. Bound from the query string or the JSON body of AICustomerUserController.
    /// </summary>
    public class AICustomerUserBaseDTO
    {
        /// <summary>
        /// Gets or sets the AI Customer account (AIAssistant.TenantAiAccount.Id).
        /// </summary>
        public int AccountId { get; set; }
    }

    /// <summary>
    /// Input DTO to allow or stop one user of an AI Customer. Bound from the JSON body of AICustomerUserController.UpdateAICustomerUser.
    /// The user who grants or revokes is the signed-in user, never a value of the request.
    /// </summary>
    public class AICustomerUserDTO: AICustomerUserBaseDTO
    {
        /// <summary>
        /// Gets or sets the user (dbo.UserDetails.Id); it must be inside the customer's scope.
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user may use the assistant.
        /// </summary>
        public bool IsAllowed { get; set; }

        /// <summary>
        /// Gets or sets the language the user chats in (en or es); null uses the account default.
        /// </summary>
        public string? Language { get; set; }
    }

    /// <summary>
    /// Input DTO to replace the whole set of allowed users of an AI Customer (the Add page sends the users picked on it).
    /// Bound from the JSON body of AICustomerUserController.SaveAICustomerUsers.
    /// </summary>
    public class AICustomerUserSetDTO: AICustomerUserBaseDTO
    {
        /// <summary>
        /// Gets or sets the users that are allowed afterwards; a user not in the list is stopped; a user outside the customer's scope is ignored.
        /// </summary>
        public List<int> UserIds { get; set; } = [];
    }

    /// <summary>
    /// Query of the candidate users of an AI Customer: paging, search (the start of the name or email), sort (FullName, Email, RoleName) and filters.
    /// Bound from the query string of AICustomerUserController.GetAICustomerUserList.
    /// </summary>
    public class AICustomerUserQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the AI Customer account whose candidates are listed.
        /// </summary>
        public int AccountId { get; set; }

        /// <summary>
        /// Gets or sets the parish filter; null for every parish of the scope.
        /// </summary>
        public int? ParishId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the allowed users are listed.
        /// </summary>
        public bool? OnlyAllowed { get; set; }
    }
}
