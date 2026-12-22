namespace CatholicConnect.Diocese.API.Validators.CustomReport
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a custom report: the name required within the column size, the description within its size, and the columns: 1 to 40 ids, each above
    /// zero and none twice. Whether an id is an active catalogue column of the report type, and a duplicate name, are business rules of the procedure and the service.
    /// </summary>
    public class CustomReportBaseDTOValidator: AbstractValidator<CustomReportBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the report builder.
        /// </summary>
        public CustomReportBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.CustomReportNameRequired).MaximumLength(CustomReportLimits.NameMaxLength).WithMessage(DioceseMessages.CustomReportNameTooLong).Must(value => !ConversionHelper.HasMarkup(value)).WithMessage(DioceseMessages.CustomReportNameHasMarkup);
            RuleFor(input => input.Description).MaximumLength(CustomReportLimits.DescriptionMaxLength).When(input => input.Description is not null).WithMessage(DioceseMessages.CustomReportDescriptionTooLong);
            RuleFor(input => input.ColumnIds).NotNull().WithMessage(DioceseMessages.CustomReportColumnsRequired).Must(ids => ids.Count > 0).WithMessage(DioceseMessages.CustomReportColumnsRequired)
                .Must(ids => ids.Count <= CustomReportLimits.MaxColumns).WithMessage(DioceseMessages.CustomReportColumnsTooMany)
                .Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DioceseMessages.CustomReportColumnsDuplicate);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportDTO (add): the shared rules and a report type that is one of the four the diocese offers.
    /// </summary>
    public class CustomReportDTOValidator: AbstractValidator<CustomReportDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public CustomReportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CustomReportBaseDTOValidator());
            RuleFor(input => input.TypeId).Must(typeId => Enum.IsDefined((CustomReportType)typeId)).WithMessage(DioceseMessages.CustomReportTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportUpdateDTO (update): the shared rules plus the identifier.
    /// </summary>
    public class CustomReportUpdateDTOValidator: AbstractValidator<CustomReportUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public CustomReportUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CustomReportBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.CustomReportIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class CustomReportQueryDTOValidator: AbstractValidator<CustomReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CustomReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportColumnsQueryDTO: the report type is one of the four the diocese offers.
    /// </summary>
    public class CustomReportColumnsQueryDTOValidator: AbstractValidator<CustomReportColumnsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the catalogue query.
        /// </summary>
        public CustomReportColumnsQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.TypeId).Must(typeId => Enum.IsDefined((CustomReportType)typeId)).WithMessage(DioceseMessages.CustomReportTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportRunQueryDTO: the shared paging, search and sort rules, and exactly one of a saved report (an identifier above zero, no type, no columns) or the
    /// builder preview (a report type of the four, and 1 to 40 column ids above zero, none twice).
    /// </summary>
    public class CustomReportRunQueryDTOValidator: AbstractValidator<CustomReportRunQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the run query.
        /// </summary>
        public CustomReportRunQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            When(input => input.ReportId is not null, () =>
            {
                RuleFor(input => input.ReportId).GreaterThan(0).WithMessage(DioceseMessages.CustomReportIdRequired);
                RuleFor(input => input.TypeId).Must(typeId => typeId is null).WithMessage(DioceseMessages.CustomReportRunSelection);
                RuleFor(input => input.ColumnIds).Must(ids => ids.Count == 0).WithMessage(DioceseMessages.CustomReportRunSelection);
            });
            When(input => input.ReportId is null, () =>
            {
                RuleFor(input => input.TypeId).Must(typeId => typeId is not null && Enum.IsDefined((CustomReportType)typeId.Value)).WithMessage(DioceseMessages.CustomReportTypeInvalid);
                RuleFor(input => input.ColumnIds).Must(ids => ids.Count > 0).WithMessage(DioceseMessages.CustomReportColumnsRequired).Must(ids => ids.Count <= CustomReportLimits.MaxColumns)
                    .WithMessage(DioceseMessages.CustomReportColumnsTooMany).Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DioceseMessages.CustomReportColumnsDuplicate);
            });
        }
    }
}
