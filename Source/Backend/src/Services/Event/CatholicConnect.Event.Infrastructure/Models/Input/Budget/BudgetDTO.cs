namespace CatholicConnect.Event.Infrastructure.Models.Input.Budget
{
    /// <summary>
    /// Input DTO of a budget (add and edit). The totals, the balance and the status are computed by the server and never sent.
    /// </summary>
    public class BudgetDTO
    {
        /// <summary>
        /// Gets or sets the budget name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category (a Category, support data node 2, of the parish).
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the estimated cost.
        /// </summary>
        public decimal EstimatedAmount { get; set; }

        /// <summary>
        /// Gets or sets the fund allotted.
        /// </summary>
        public decimal FundAllotted { get; set; }

        /// <summary>
        /// Gets or sets the notes, or null.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the multi delete of the Budgets page: the budgets of the event to delete.
    /// </summary>
    public class BudgetIdsDTO
    {
        /// <summary>
        /// Gets or sets the budget identifiers (1 to 100, each once).
        /// </summary>
        public List<int> Ids { get; set; } = [];
    }

    /// <summary>
    /// Input DTO of an expense (add and edit) of a budget.
    /// </summary>
    public class ExpenseDTO
    {
        /// <summary>
        /// Gets or sets what the expense is for (the "Payment For" field).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the amount.
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Pending, 2 Paid.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets the payment date (yyyy-MM-dd) of a paid expense, or null for a pending one.
        /// </summary>
        public string? PaymentDate { get; set; }
    }

    /// <summary>
    /// The query of the expense list of a budget: the event, the budget and the paging values.
    /// </summary>
    public class ExpenseQueryDTO: EventContentQueryDTO
    {
        /// <summary>
        /// Gets or sets the budget the expenses are listed for.
        /// </summary>
        public int BudgetId { get; set; }
    }

    /// <summary>
    /// Input DTO of the expense attachment upload (multipart part "file").
    /// </summary>
    public class ExpenseAttachmentDTO
    {
        /// <summary>
        /// Gets or sets the uploaded file (PDF, PNG or JPEG, at most 2 MB).
        /// </summary>
        public IFormFile? File { get; set; }
    }
}
