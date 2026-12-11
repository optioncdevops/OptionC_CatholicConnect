namespace CatholicConnect.JobPortal.API.Validators.FormTemplate
{
    /// <summary>
    /// FluentValidation validator for FormTemplateDTO (Add Template, Save as Template): a name of 1 to FormLimits.TemplateNameMaxLength characters, the resume and
    /// cover letter modes (1 Required, 2 Optional, 3 Hidden) and the question rules of FormQuestionsDTOValidator. Whether the name is free within the unit is the
    /// procedure's rule (JobPortal.usp_FormTemplate_Manage).
    /// </summary>
    public class FormTemplateDTOValidator: AbstractValidator<FormTemplateDTO>
    {
        /// <summary>
        /// Declares the rules of the template form.
        /// </summary>
        public FormTemplateDTOValidator()
        {
            Include(new FormQuestionsDTOValidator());
            RuleFor(input => input.Name).Must(name => name is not null && name.Length <= FormLimits.TemplateNameMaxLength && ConversionHelper.TrimSqlWhitespace(name)!.Length > 0).WithMessage(JobPortalMessages.TemplateNameRequired);
            RuleFor(input => input.ResumeMode).InclusiveBetween(1, JobLimits.FieldModeMax).WithMessage(JobPortalMessages.FormModeInvalid);
            RuleFor(input => input.CoverLetterMode).InclusiveBetween(1, JobLimits.FieldModeMax).WithMessage(JobPortalMessages.FormModeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for FormTemplateUpdateDTO (Edit Template): the rules of FormTemplateDTOValidator and a template id above 0.
    /// </summary>
    public class FormTemplateUpdateDTOValidator: AbstractValidator<FormTemplateUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public FormTemplateUpdateDTOValidator()
        {
            Include(new FormTemplateDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(JobPortalMessages.TemplateIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for FormTemplateQueryDTO (Form Templates): the shared paging, search and sort rules (PagedQueryDTOValidator) and a sort column of
    /// FormLimits.SortColumns.
    /// </summary>
    public class FormTemplateQueryDTOValidator: AbstractValidator<FormTemplateQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public FormTemplateQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => FormLimits.SortColumns.Contains(sortBy, StringComparer.OrdinalIgnoreCase)).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrWhiteSpace(input.SortBy));
        }
    }
}
