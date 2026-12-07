namespace CatholicConnect.AIAssistant.API.Constants
{
    /// <summary>
    /// Swagger text of the AIAssistant microservice. The controller description is used in
    /// <c>[SwaggerTag(AIAssistantSwaggerOperationDocs.AIAssistantControllerDescription)]</c> on the controller; the operation summary and description are used in
    /// <c>[SwaggerOperation(Summary = AIAssistantSwaggerOperationDocs.GetXxxSummary, Description = AIAssistantSwaggerOperationDocs.GetXxxDescription)]</c> on every action.
    /// Operation constants come in pairs per endpoint, named after the action: <c>{Action}Summary</c> (a few words) and <c>{Action}Description</c>
    /// (one sentence). The service has grown beyond one feature, so each further feature has a nested class.
    /// </summary>
    public static class AIAssistantSwaggerOperationDocs
    {
        /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
        public const string AIAssistantControllerDescription = "Endpoints for AIAssistant operations.";

        /// <summary>
        /// Swagger text of AICustomerController.
        /// </summary>
        public static class AICustomer
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The AI Customers page of the Acutis portal: the dioceses and parishes with the AI assistant, their switch, assistant text, key mode and consent record. Acutis staff only.";

            /// <summary>Summary of GetAICustomerList.</summary>
            public const string GetAICustomerListSummary = "List AI customers";

            /// <summary>Description of GetAICustomerList.</summary>
            public const string GetAICustomerListDescription = "Returns one page of the AI customers with their status and token balance, searched, filtered and sorted on the server.";

            /// <summary>Summary of GetAICustomerById.</summary>
            public const string GetAICustomerByIdSummary = "Get an AI customer";

            /// <summary>Description of GetAICustomerById.</summary>
            public const string GetAICustomerByIdDescription = "Returns one AI customer with its latest consent, keys (never the key value), token budgets and the number of allowed users.";

            /// <summary>Summary of SaveAICustomer.</summary>
            public const string SaveAICustomerSummary = "Add an AI customer";

            /// <summary>Description of SaveAICustomer.</summary>
            public const string SaveAICustomerDescription = "Adds the AI assistant for a diocese or a parish; there is one account per diocese or parish.";

            /// <summary>Summary of UpdateAICustomer.</summary>
            public const string UpdateAICustomerSummary = "Update an AI customer";

            /// <summary>Description of UpdateAICustomer.</summary>
            public const string UpdateAICustomerDescription = "Changes the switch, assistant text, key mode and consent record of an AI customer; who the customer is never changes.";
        }

        /// <summary>
        /// Swagger text of AICustomerUserController.
        /// </summary>
        public static class AICustomerUser
        {
            /// <summary>Text shown under the controller name on the Swagger and Scalar pages.</summary>
            public const string ControllerDescription = "The users of an AI customer: the users inside the customer's diocese or parish that Acutis staff allow to use the assistant. Acutis staff only.";

            /// <summary>Summary of GetAICustomerUserList.</summary>
            public const string GetAICustomerUserListSummary = "List users of an AI customer";

            /// <summary>Description of GetAICustomerUserList.</summary>
            public const string GetAICustomerUserListDescription = "Returns one page of the users inside the customer's scope and whether each is allowed, searched, filtered and sorted on the server.";

            /// <summary>Summary of SaveAICustomerUsers.</summary>
            public const string SaveAICustomerUsersSummary = "Save the allowed users";

            /// <summary>Description of SaveAICustomerUsers.</summary>
            public const string SaveAICustomerUsersDescription = "Replaces the set of allowed users of an AI customer; a user left out is stopped and the history is kept.";

            /// <summary>Summary of UpdateAICustomerUser.</summary>
            public const string UpdateAICustomerUserSummary = "Allow or stop a user";

            /// <summary>Description of UpdateAICustomerUser.</summary>
            public const string UpdateAICustomerUserDescription = "Allows or stops one user of an AI customer; a user outside the customer's scope is refused.";
        }
    }
}
