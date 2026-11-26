namespace CatholicConnect.Parish.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for ReportRangeQueryDTO (the birthday, registered member and member notes reports): the shared paging rules, both days required,
    /// the last not before the first.
    /// </summary>
    public class ReportRangeQueryDTOValidator: AbstractValidator<ReportRangeQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a report range query.
        /// </summary>
        public ReportRangeQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.FromDate).NotNull().WithMessage(ParishMessages.ReportFromDateRequired);
            RuleFor(input => input.ToDate).NotNull().WithMessage(ParishMessages.ReportToDateRequired)
                .Must((input, to) => to.GetValueOrDefault().Date >= input.FromDate.GetValueOrDefault().Date).WithMessage(ParishMessages.DateToBeforeDateFrom).When(input => input.FromDate is not null, ApplyConditionTo.CurrentValidator);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishMemberReportQueryDTO: the shared paging rules; each range optional, its last day not before its first; the gender 0 or
    /// 1 and the marital status 1 or 2 when given.
    /// </summary>
    public class ParishMemberReportQueryDTOValidator: AbstractValidator<ParishMemberReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the parish member report query.
        /// </summary>
        public ParishMemberReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ToDate).Must((input, to) => to.GetValueOrDefault().Date >= input.FromDate.GetValueOrDefault().Date).WithMessage(ParishMessages.DateToBeforeDateFrom).When(input => input.FromDate is not null && input.ToDate is not null);
            RuleFor(input => input.BirthToDate).Must((input, to) => to.GetValueOrDefault().Date >= input.BirthFromDate.GetValueOrDefault().Date).WithMessage(ParishMessages.ReportBirthToBeforeBirthFrom).When(input => input.BirthFromDate is not null && input.BirthToDate is not null);
            RuleFor(input => input.Gender).LessThanOrEqualTo(ReportLimits.GenderMax).WithMessage(ParishMessages.ReportGenderInvalid).When(input => input.Gender is not null);
            RuleFor(input => input.MaritalStatus).InclusiveBetween(ReportLimits.MaritalStatusMin, ReportLimits.MaritalStatusMax).WithMessage(ParishMessages.ReportMaritalStatusInvalid).When(input => input.MaritalStatus is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for DirectoryQueryDTO: the shared paging rules and a known directory type.
    /// </summary>
    public class DirectoryQueryDTOValidator: AbstractValidator<DirectoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the member directory query.
        /// </summary>
        public DirectoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Type).IsInEnum().WithMessage(ParishMessages.DirectoryTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportDTO: a known type, the name required up to CustomReportLimits.NameMaxLength, the description up to
    /// CustomReportLimits.DescriptionMaxLength, one to CustomReportLimits.ColumnsMax columns, each an identifier and chosen once (whether a column is of the type
    /// is checked by Parish.usp_CustomReport_Manage).
    /// </summary>
    public class CustomReportDTOValidator: AbstractValidator<CustomReportDTO>
    {
        /// <summary>
        /// Declares the rules of the custom report add form.
        /// </summary>
        public CustomReportDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ReportType).IsInEnum().WithMessage(ParishMessages.CustomReportTypeInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.CustomReportNameRequired)
                .MaximumLength(CustomReportLimits.NameMaxLength).WithMessage(ParishMessages.CustomReportNameTooLong)
                .Must(name => name == name.Trim()).WithMessage(ParishMessages.CustomReportNameSpaces);
            RuleFor(input => input.Description).MaximumLength(CustomReportLimits.DescriptionMaxLength).WithMessage(ParishMessages.CustomReportDescriptionTooLong);
            RuleFor(input => input.ColumnIds).NotEmpty().WithMessage(ParishMessages.CustomReportColumnsRequired)
                .Must(ids => ids.Count <= CustomReportLimits.ColumnsMax).WithMessage(ParishMessages.CustomReportColumnsTooMany)
                .Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(ParishMessages.CustomReportColumnRepeated);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportUpdateDTO: the identifier and the rules of the add form (the type stays).
    /// </summary>
    public class CustomReportUpdateDTOValidator: AbstractValidator<CustomReportUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the custom report edit form.
        /// </summary>
        public CustomReportUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CustomReportInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.CustomReportNameRequired)
                .MaximumLength(CustomReportLimits.NameMaxLength).WithMessage(ParishMessages.CustomReportNameTooLong)
                .Must(name => name == name.Trim()).WithMessage(ParishMessages.CustomReportNameSpaces);
            RuleFor(input => input.Description).MaximumLength(CustomReportLimits.DescriptionMaxLength).WithMessage(ParishMessages.CustomReportDescriptionTooLong);
            RuleFor(input => input.ColumnIds).NotEmpty().WithMessage(ParishMessages.CustomReportColumnsRequired)
                .Must(ids => ids.Count <= CustomReportLimits.ColumnsMax).WithMessage(ParishMessages.CustomReportColumnsTooMany)
                .Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(ParishMessages.CustomReportColumnRepeated);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportPreviewQueryDTO: the shared paging rules, a known type and the columns as for a save.
    /// </summary>
    public class CustomReportPreviewQueryDTOValidator: AbstractValidator<CustomReportPreviewQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the custom report preview.
        /// </summary>
        public CustomReportPreviewQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ReportType).IsInEnum().WithMessage(ParishMessages.CustomReportTypeInvalid);
            RuleFor(input => input.ColumnIds).NotEmpty().WithMessage(ParishMessages.CustomReportColumnsRequired)
                .Must(ids => ids.Count <= CustomReportLimits.ColumnsMax).WithMessage(ParishMessages.CustomReportColumnsTooMany)
                .Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(ParishMessages.CustomReportColumnRepeated);
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportListQueryDTO: the shared paging rules.
    /// </summary>
    public class CustomReportListQueryDTOValidator: AbstractValidator<CustomReportListQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the custom report list query.
        /// </summary>
        public CustomReportListQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CustomReportRunQueryDTO: the shared paging rules and the report an identifier.
    /// </summary>
    public class CustomReportRunQueryDTOValidator: AbstractValidator<CustomReportRunQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the custom report run.
        /// </summary>
        public CustomReportRunQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CustomReportInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MailingLabelQueryDTO: a known target and format; a family format (1, 4, 5: one label per family) only for the families and
    /// the members.
    /// </summary>
    public class MailingLabelQueryDTOValidator: AbstractValidator<MailingLabelQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the mailing label query.
        /// </summary>
        public MailingLabelQueryDTOValidator()
        {
            RuleFor(input => input.Target).IsInEnum().WithMessage(ParishMessages.MailingLabelTargetInvalid);
            RuleFor(input => input.Format).IsInEnum().WithMessage(ParishMessages.MailingLabelFormatInvalid)
                .Must((input, format) => input.Target is MailingLabelTarget.Families or MailingLabelTarget.Members || format is MailingLabelFormat.NameWithAddress or MailingLabelFormat.NameOnly)
                .WithMessage(ParishMessages.MailingLabelFormatNotForTarget);
        }
    }

    /// <summary>
    /// FluentValidation validator for FamilyStatisticsQueryDTO: the year from ReportLimits.YearMin to ReportLimits.YearMax and the church an identifier when given
    /// (whether it is of the parish is checked by Parish.usp_Report_FamilyStatistics).
    /// </summary>
    public class FamilyStatisticsQueryDTOValidator: AbstractValidator<FamilyStatisticsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the family statistics query.
        /// </summary>
        public FamilyStatisticsQueryDTOValidator()
        {
            RuleFor(input => input.Year).InclusiveBetween(ReportLimits.YearMin, ReportLimits.YearMax).WithMessage(ParishMessages.ReportYearInvalid);
            RuleFor(input => input.ChurchId).GreaterThan(0).WithMessage(ParishMessages.ReportChurchInvalid).When(input => input.ChurchId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryMemberReportQueryDTO: the shared paging rules, a known ministry kind and the ministry an identifier when given.
    /// </summary>
    public class MinistryMemberReportQueryDTOValidator: AbstractValidator<MinistryMemberReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the ministry members report query.
        /// </summary>
        public MinistryMemberReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).IsInEnum().WithMessage(ParishMessages.ReportMinistryKindInvalid);
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.ReportMinistryInvalid).When(input => input.MinistryId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryReportQueryDTO: the shared paging rules and a known ministry kind when given.
    /// </summary>
    public class MinistryReportQueryDTOValidator: AbstractValidator<MinistryReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the parish ministries report query.
        /// </summary>
        public MinistryReportQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).IsInEnum().WithMessage(ParishMessages.ReportMinistryKindInvalid).When(input => input.Kind is not null);
        }
    }
}
