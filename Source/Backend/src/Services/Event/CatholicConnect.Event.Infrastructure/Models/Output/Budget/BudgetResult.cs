namespace CatholicConnect.Event.Infrastructure.Models.Output.Budget
{
    /// <summary>
    /// One budget as the Budgets list shows it; the totals, the balance and the status are computed by the procedure.
    /// </summary>
    public class BudgetResult
    {
        /// <summary>
        /// Gets or sets the budget identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the budget name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the category identifier.
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Gets or sets the category name.
        /// </summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the estimated cost.
        /// </summary>
        public decimal EstimatedAmount { get; set; }

        /// <summary>
        /// Gets or sets the fund allotted.
        /// </summary>
        public decimal FundAllotted { get; set; }

        /// <summary>
        /// Gets or sets the total of every expense (pending and paid).
        /// </summary>
        public decimal ExpenseTotal { get; set; }

        /// <summary>
        /// Gets or sets the total of the paid expenses.
        /// </summary>
        public decimal PaidTotal { get; set; }

        /// <summary>
        /// Gets or sets the balance: the fund allotted minus every expense.
        /// </summary>
        public decimal BalanceAmount { get; set; }

        /// <summary>
        /// Gets or sets the number of expenses.
        /// </summary>
        public int ExpenseCount { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 In Progress, 2 Completed (the paid expenses reach the estimated cost).
        /// </summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One budget with its notes (the edit form).
    /// </summary>
    public class BudgetDetailResult: BudgetResult
    {
        /// <summary>
        /// Gets or sets the notes, or null.
        /// </summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// One page of the budgets of an event with the event header and the four totals of the summary cards.
    /// </summary>
    public class BudgetPage: PagedResult<BudgetResult>
    {
        /// <summary>
        /// Gets or sets the name of the event.
        /// </summary>
        public string EventName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the event is Completed (every write is refused).
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Budget module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the currency of the event (ISO 4217).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the total estimated cost of the event's budgets.
        /// </summary>
        public decimal TotalEstimated { get; set; }

        /// <summary>
        /// Gets or sets the total fund allotted.
        /// </summary>
        public decimal TotalAllotted { get; set; }

        /// <summary>
        /// Gets or sets the money the event has raised: its donations plus the amounts of its sponsors (the legacy "Fund Raised" tile).
        /// </summary>
        public decimal FundRaised { get; set; }

        /// <summary>
        /// Gets or sets the fund raising target of the event, or null when it is not a fund raising event.
        /// </summary>
        public decimal? TargetAmount { get; set; }

        /// <summary>
        /// Gets or sets the total of every expense.
        /// </summary>
        public decimal TotalExpenses { get; set; }

        /// <summary>
        /// Gets or sets the total of the paid expenses.
        /// </summary>
        public decimal TotalPaid { get; set; }
    }

    /// <summary>
    /// The budget form: the event header, the budget (null for the blank add form) and the categories of the parish.
    /// </summary>
    public class BudgetFormResult: EventHeaderResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the Budget module of the event is switched on.
        /// </summary>
        public bool IsModuleEnabled { get; set; }

        /// <summary>
        /// Gets or sets the currency of the event (ISO 4217).
        /// </summary>
        public string CurrencyCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the budget, or null for the blank add form.
        /// </summary>
        public BudgetDetailResult? Budget { get; set; }

        /// <summary>
        /// Gets or sets the categories (support data node 2) of the parish.
        /// </summary>
        public List<EventLookupResult> Categories { get; set; } = [];
    }

    /// <summary>
    /// One expense of a budget.
    /// </summary>
    public class ExpenseResult
    {
        /// <summary>
        /// Gets or sets the expense identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the budget identifier.
        /// </summary>
        public int BudgetId { get; set; }

        /// <summary>
        /// Gets or sets what the expense is for.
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
        /// Gets or sets the payment date of a paid expense, or null.
        /// </summary>
        public DateTime? PaymentDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the expense has an attachment.
        /// </summary>
        public bool HasAttachment { get; set; }

        /// <summary>
        /// Gets or sets the original name of the attachment, or null.
        /// </summary>
        public string? AttachmentName { get; set; }

        /// <summary>
        /// Gets or sets when the expense was recorded (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// The outcome of the delete of budgets: the result code and the attachment files of the deleted expenses (the service removes them).
    /// </summary>
    public class BudgetDeleteResult
    {
        /// <summary>
        /// Gets or sets the result: 1 done, 0 none of the budgets is of the event, or an OperationsSaveStatus.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the stored attachment files to remove.
        /// </summary>
        public List<string> Files { get; set; } = [];
    }

    /// <summary>
    /// The attachment of an expense for the download.
    /// </summary>
    public class ExpenseAttachmentResult
    {
        /// <summary>
        /// Gets or sets the result: 1 when the expense has an attachment, otherwise 0.
        /// </summary>
        public int Result { get; set; }

        /// <summary>
        /// Gets or sets the stored file name, or null.
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// Gets or sets the original file name, or null.
        /// </summary>
        public string? AttachmentName { get; set; }
    }
}
