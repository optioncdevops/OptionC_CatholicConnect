namespace CatholicConnect.Diocese.API.Validators.Cluster
{
    /// <summary>
    /// FluentValidation validator for ClusterBaseDTO: the rules shared by the add and edit forms (name, parishes, main parish).
    /// </summary>
    public class ClusterBaseDTOValidator: AbstractValidator<ClusterBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules: a name, two to fifty distinct parishes, a main parish that is one of them, and a parish priest id that is positive when given.
        /// </summary>
        public ClusterBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.NameRequired).MaximumLength(ClusterLimits.NameMaxLength).WithMessage(DioceseMessages.NameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ParishIds).NotNull().WithMessage(DioceseMessages.ClusterTooFewParishes)
                .Must(ids => ids.Count >= ClusterLimits.MinParishes).WithMessage(DioceseMessages.ClusterTooFewParishes)
                .Must(ids => ids.Count <= ClusterLimits.MaxParishes).WithMessage(DioceseMessages.ClusterTooManyParishes)
                .Must(ids => ids.TrueForAll(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DioceseMessages.ClusterParishesInvalid);
            RuleFor(input => input.MainParishId).GreaterThan(0).WithMessage(DioceseMessages.ClusterMainParishRequired)
                .Must((input, mainParishId) => input.ParishIds is not null && input.ParishIds.Contains(mainParishId)).WithMessage(DioceseMessages.ClusterMainParishNotInCluster);
            RuleFor(input => input.PastorId).GreaterThan(0).WithMessage(DioceseMessages.ClusterPastorInvalid).When(input => input.PastorId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ClusterDTO (add): the shared rules and the Id length.
    /// </summary>
    public class ClusterDTOValidator: AbstractValidator<ClusterDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ClusterDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ClusterBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(ClusterLimits.CodeMaxLength).WithMessage(DioceseMessages.CodeTooLong).MustBeCodeText(DioceseMessages.CodeTextInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ClusterUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class ClusterUpdateDTOValidator: AbstractValidator<ClusterUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ClusterUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ClusterBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ClusterIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ClusterQueryDTO: the shared paging, search and sort rules and a valid parish filter.
    /// </summary>
    public class ClusterQueryDTOValidator: AbstractValidator<ClusterQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ClusterQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ParishId).GreaterThan(0).WithMessage(DioceseMessages.ClusterFilterParishInvalid).When(input => input.ParishId.HasValue);
        }
    }
}
