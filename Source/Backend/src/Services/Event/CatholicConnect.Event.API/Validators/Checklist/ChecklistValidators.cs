namespace CatholicConnect.Event.API.Validators.Checklist
{
    /// <summary>
    /// FluentValidation validator for ChecklistTaskDTO (add and update, decision P7-7): the task name (1 to 200 characters), the due date (yyyy-MM-dd when sent), the
    /// task category and the assigned user (positive identifiers when sent). Whether the date is within the first and the last day of the event, the category is of the parish
    /// and the user is an active user of the parish are business rules of the procedure.
    /// </summary>
    public class ChecklistTaskDTOValidator: AbstractValidator<ChecklistTaskDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public ChecklistTaskDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(EventMessages.TaskTitleRequired).Must(title => title.Trim().Length <= ChecklistLimits.TitleMaxLength).WithMessage(EventMessages.TaskTitleRequired);
            RuleFor(input => input.DueDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.TaskDueDateFormatInvalid).When(input => !string.IsNullOrEmpty(input.DueDate));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(EventMessages.OperationsCategoryInvalid).When(input => input.CategoryId.HasValue);
            RuleFor(input => input.AssignedContactId).GreaterThan(0).WithMessage(EventMessages.TaskContactInvalid).When(input => input.AssignedContactId.HasValue);
            RuleFor(input => input.AssignedUserId).GreaterThan(0).WithMessage(EventMessages.TaskAssigneeInvalid).When(input => input.AssignedUserId.HasValue);
            RuleFor(input => input).Must(input => !(input.AssignedContactId.HasValue && input.AssignedUserId.HasValue)).WithMessage(EventMessages.TaskAssigneeInvalid).OverridePropertyName(nameof(ChecklistTaskDTO.AssignedUserId));
            RuleFor(input => input.TaskStatus).InclusiveBetween(0, ChecklistLimits.TaskStatusMax).WithMessage(EventMessages.TaskStatusInvalid).When(input => input.TaskStatus.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChecklistStatusDTO: the status is 0 Not Started, 1 In Progress or 2 On Hold (Completed is the Done flag, not a status).
    /// </summary>
    public class ChecklistStatusDTOValidator: AbstractValidator<ChecklistStatusDTO>
    {
        /// <summary>
        /// Declares the rule of the status.
        /// </summary>
        public ChecklistStatusDTOValidator()
        {
            RuleFor(input => input.TaskStatus).InclusiveBetween(0, ChecklistLimits.TaskStatusMax).WithMessage(EventMessages.TaskStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ChecklistOrderDTO (decision P7-8): 1 to 500 positive identifiers, each once. Whether they are exactly the pending tasks of the event
    /// is decided by the procedure.
    /// </summary>
    public class ChecklistOrderDTOValidator: AbstractValidator<ChecklistOrderDTO>
    {
        /// <summary>
        /// Declares the rules of the order.
        /// </summary>
        public ChecklistOrderDTOValidator()
        {
            RuleFor(input => input.Ids).Must(ids => ids.Count > 0 && ids.Count <= ChecklistLimits.TasksMax && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(EventMessages.TaskOrderIdsInvalid);
        }
    }
}
