namespace CatholicConnect.Event.Infrastructure.Models.Output.Operations
{
    /// <summary>
    /// The result codes of the procedures of phase 7 (scripts 098 to 101: budgets, checklist, contacts, live streams); the numbers are those of the earlier phases
    /// where the meaning is the same. A write answers a ContentSaveResult whose Result is a new id, 1, or one of these codes.
    /// </summary>
    public enum OperationsSaveStatus
    {
        /// <summary>The value must be unique: a budget name or a task name in the event, a contact e-mail in the parish.</summary>
        Exists = -1,

        /// <summary>A reference is not valid: the category is not of the parish or of its node, or the task order does not list the pending tasks of the event.</summary>
        LookupInvalid = -2,

        /// <summary>The assigned user is not an active user of the parish.</summary>
        UserInvalid = -3,

        /// <summary>A date rule: a paid expense in the future, a due date outside today to the event's end, or a live stream outside the event or ending before it starts.</summary>
        DateInvalid = -5,

        /// <summary>The event is Completed and locked.</summary>
        Completed = -6,

        /// <summary>The event already has the most tasks (500) or live streams (50).</summary>
        Limit = -8,

        /// <summary>The module of the feature (Budget or Checklist) is switched off in the event settings.</summary>
        ModuleDisabled = -9,

        /// <summary>The fund allotted would be below the expenses of the budget.</summary>
        AllottedBelowExpenses = -25,

        /// <summary>The expense would be more than the balance of the budget.</summary>
        OverBalance = -26,

        /// <summary>The event is not an online event (live streams only for online events).</summary>
        NotOnline = -27,

        /// <summary>The event, or the row, does not exist in the parish.</summary>
        NotFound = 0,

        /// <summary>The change was made.</summary>
        Done = 1
    }
}
