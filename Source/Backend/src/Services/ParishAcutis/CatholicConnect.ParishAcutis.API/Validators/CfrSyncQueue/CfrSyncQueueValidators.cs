namespace CatholicConnect.ParishAcutis.API.Validators.CfrSyncQueue
{
    /// <summary>
    /// FluentValidation validator for CfrSyncQueueQueryDTO (the queue list): the paging, search and sort rules of PagedQueryDTOValidator and, when given, a known status.
    /// </summary>
    public class CfrSyncQueueQueryDTOValidator: AbstractValidator<CfrSyncQueueQueryDTO>
    {
        /// <summary>
        /// Includes the paging rules and declares the status rule.
        /// </summary>
        public CfrSyncQueueQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncQueueStatusInvalid).When(input => input.Status is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncQueueParishDTO (queue one parish): the id is a positive whole number. Whether the parish exists is a business rule of the service.
    /// </summary>
    public class CfrSyncQueueParishDTOValidator: AbstractValidator<CfrSyncQueueParishDTO>
    {
        /// <summary>
        /// Declares the rule of the parish id.
        /// </summary>
        public CfrSyncQueueParishDTOValidator()
        {
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(ParishAcutisMessages.CfrSyncQueueParishIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncQueueRetryDTO (queue a given-up row again): the id is a positive whole number. Whether the row can be queued again is a business rule of the service.
    /// </summary>
    public class CfrSyncQueueRetryDTOValidator: AbstractValidator<CfrSyncQueueRetryDTO>
    {
        /// <summary>
        /// Declares the rule of the queue row id.
        /// </summary>
        public CfrSyncQueueRetryDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.CfrSyncQueueIdInvalid);
        }
    }
}
