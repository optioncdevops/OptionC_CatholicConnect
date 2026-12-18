namespace CatholicConnect.ParishAcutis.API.Validators.CfrSync
{
    /// <summary>
    /// FluentValidation validator for CfrSyncQueryDTO (the CFR sync list): the paging, search and sort rules of PagedQueryDTOValidator and, when given, a known entity type and status.
    /// </summary>
    public class CfrSyncQueryDTOValidator: AbstractValidator<CfrSyncQueryDTO>
    {
        /// <summary>
        /// Includes the paging rules and declares the filter rules.
        /// </summary>
        public CfrSyncQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.EntityType).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncEntityTypeInvalid).When(input => input.EntityType is not null);
            RuleFor(input => input.Status).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncStatusInvalid).When(input => input.Status is not null);
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(ParishAcutisMessages.CfrSyncEntityIdInvalid).When(input => input.OrganizationId is not null);
            RuleFor(input => input).Must(input => !(input.OrganizationsOnly && input.UsersOnly)).WithMessage(ParishAcutisMessages.CfrSyncEntityTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncHistoryQueryDTO (the CFR sync history): the paging, search and sort rules of PagedQueryDTOValidator and, when given, a known entity type,
    /// a status that a push can have (Synced, Failed or Skipped: a never-pushed entity has no history row) and a run id that is not empty.
    /// </summary>
    public class CfrSyncHistoryQueryDTOValidator: AbstractValidator<CfrSyncHistoryQueryDTO>
    {
        /// <summary>
        /// Includes the paging rules and declares the filter rules.
        /// </summary>
        public CfrSyncHistoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.EntityType).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncEntityTypeInvalid).When(input => input.EntityType is not null);
            RuleFor(input => input.Status).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncStatusInvalid).NotEqual(CfrSyncStatus.NotSynced).WithMessage(ParishAcutisMessages.CfrSyncStatusInvalid).When(input => input.Status is not null);
            RuleFor(input => input.RunId).NotEqual(Guid.Empty).WithMessage(ParishAcutisMessages.CfrSyncRunIdInvalid).When(input => input.RunId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncEntityDTO (an entity type and id): the type is Diocese, Parish, Mission or User and the id is a positive whole number.
    /// Whether the entity exists is a business rule of the service.
    /// </summary>
    public class CfrSyncEntityDTOValidator: AbstractValidator<CfrSyncEntityDTO>
    {
        /// <summary>
        /// Declares the rules of an entity.
        /// </summary>
        public CfrSyncEntityDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EntityType).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncEntityTypeInvalid);
            RuleFor(input => input.EntityId).GreaterThan(0).WithMessage(ParishAcutisMessages.CfrSyncEntityIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncAuditQueryDTO (the audit history of an entity): the entity rules.
    /// </summary>
    public class CfrSyncAuditQueryDTOValidator: AbstractValidator<CfrSyncAuditQueryDTO>
    {
        /// <summary>
        /// Includes the entity rules.
        /// </summary>
        public CfrSyncAuditQueryDTOValidator()
        {
            Include(new CfrSyncEntityDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncRetryDTO (the retry of one row): the entity rules.
    /// </summary>
    public class CfrSyncRetryDTOValidator: AbstractValidator<CfrSyncRetryDTO>
    {
        /// <summary>
        /// Includes the entity rules.
        /// </summary>
        public CfrSyncRetryDTOValidator()
        {
            Include(new CfrSyncEntityDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CfrSyncRunDTO (one batch of the sync): the scope is All, One or FailedOnly, the scope One names a positive entity id,
    /// the run id (when given) is not empty and the cursor (when given) has the shape of a cursor the previous answer returned. Whether the diocese or parish exists is not checked:
    /// an unknown one simply has no rows.
    /// </summary>
    public class CfrSyncRunDTOValidator: AbstractValidator<CfrSyncRunDTO>
    {
        /// <summary>
        /// Declares the rules of a run.
        /// </summary>
        public CfrSyncRunDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Scope).IsInEnum().WithMessage(ParishAcutisMessages.CfrSyncScopeInvalid).NotEqual(CfrSyncScope.Row).WithMessage(ParishAcutisMessages.CfrSyncScopeInvalid);
            RuleFor(input => input.EntityId).NotNull().WithMessage(ParishAcutisMessages.CfrSyncEntityRequired).When(input => input.Scope == CfrSyncScope.One);
            RuleFor(input => input.EntityId).GreaterThan(0).WithMessage(ParishAcutisMessages.CfrSyncEntityIdInvalid).When(input => input.EntityId is not null);
            RuleFor(input => input.RunId).NotEqual(Guid.Empty).WithMessage(ParishAcutisMessages.CfrSyncRunIdInvalid).When(input => input.RunId is not null);
            RuleFor(input => input.Cursor).MaximumLength(CfrSyncLimits.CursorMaxLength).WithMessage(ParishAcutisMessages.CfrSyncCursorInvalid).Matches(CfrSyncLimits.CursorPattern).WithMessage(ParishAcutisMessages.CfrSyncCursorInvalid).When(input => input.Cursor is not null);
        }
    }
}
